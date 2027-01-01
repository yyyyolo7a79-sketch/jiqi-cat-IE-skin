using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

static class Audit {
    public static string Registration(string value) {
        if(value==null) return "未登记";
        var m=Regex.Match(value, "^\"([A-Za-z]:\\\\[^\"\\r\\n]+\\\\StarCat(?:09)?\\.exe)\"( --login)?\\z",RegexOptions.IgnoreCase);
        if(!m.Success) return "已有其他格式的登记，未检查路径";
        string path=m.Groups[1].Value;
        string status="已登记 / "+(m.Groups[2].Success?"带 --login":"无 --login");
        if(value.Length>260) return status+" / 命令超过 260 字符";
        try {
            if(path.Contains("..") || path.Contains("/") || new DriveInfo(path.Substring(0,3)).DriveType!=DriveType.Fixed)
                return status+" / 未检查文件";
            return status+(File.Exists(path)?" / 文件存在":" / 文件不存在或无法访问");
        } catch { return status+" / 未检查文件"; }
    }
    public static string Startup() {
        string reg="不可读", running="未知";
        try {
            using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                reg=Registration(k==null?null:k.GetValue("JiqiStarCatPinyin",null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string);
        } catch {}
        try {
            int n=0;
            using(var me=Process.GetCurrentProcess())
            foreach(string name in new[]{"StarCat","StarCat09"})
                foreach(var p in Process.GetProcessesByName(name)) using(p) if(p.SessionId==me.SessionId)n++;
            running=n.ToString();
        } catch {}
        return "微软版 Run 项  "+reg+"\r\n本会话同名进程数  "+running+"（不能证明是否由登录启动）";
    }
}

class Probe {
    [StructLayout(LayoutKind.Sequential)] struct R {public int l,t,r,b;}
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder buf,int n);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out R r);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int v,int size);
    [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")] static extern int Frame(IntPtr h,int attr,out R frame,int size);
    static readonly string[] hosts={"explorer","ctfmon","TextInputHost","ChsIME","InputApp","ApplicationFrameHost","ShellExperienceHost","MicrosoftWindows.Client.CBS","TabTip","WindowsInternal.ComposableShell.Experiences.TextInput.InputApp"};
    readonly Dictionary<int,string> names=new Dictionary<int,string>();
    readonly Dictionary<IntPtr,string> before=new Dictionary<IntPtr,string>();
    readonly HashSet<string> rows=new HashSet<string>();
    readonly int self=Process.GetCurrentProcess().Id;
    public int samples, skipped;
    public bool capped;
    string Name(int pid){
        if(pid==self)return "本测试窗口进程";
        string name;
        if(names.TryGetValue(pid,out name))return name;
        name="其他";
        try{using(var p=Process.GetProcessById(pid)){
            string actual=p.ProcessName;
            foreach(string allowed in hosts)if(string.Equals(allowed,actual,StringComparison.OrdinalIgnoreCase))name=allowed;
        }}catch{name="未知";}
        names[pid]=name;
        return name;
    }
    public static string Rule(string cls,bool shell,bool visible,int cloak,int style,Rectangle r,int dpi,bool onscreen){
        var fail=new List<string>();
        if(cls!="ApplicationFrameWindow")fail.Add("类名");
        if(!shell)fail.Add("外壳进程");
        if(!visible)fail.Add("隐藏");
        if(cloak!=0)fail.Add(cloak<0?"DWM 查询失败":"DWM 隐藏");
        if((style&0x08000008)!=0x08000008)fail.Add("扩展样式");
        if(r.Height<48*dpi/96.0||r.Height>96*dpi/96.0)fail.Add("高度");
        if(r.Width<3*r.Height)fail.Add("宽高比");
        if(!onscreen)fail.Add("屏幕范围");
        return fail.Count==0?"通过 0.12 几何与窗口条件":"未通过 "+string.Join("、",fail);
    }
    public void Scan(Rectangle input,bool baseline){
        int shell;
        GetWindowThreadProcessId(GetShellWindow(),out shell);
        var seen=new HashSet<IntPtr>();
        IntPtr h=IntPtr.Zero;
        var region=Rectangle.Inflate(input,input.Width,Math.Max(280,input.Height*9));
        var cls=new StringBuilder(256);
        for(int i=0;i<4096;i++){
            h=FindWindowEx(IntPtr.Zero,h,null,null);
            if(h==IntPtr.Zero)break;
            if(!seen.Add(h)||i==4095){capped=true;break;}
            int pid; R b;
            if(GetWindowThreadProcessId(h,out pid)==0||!GetWindowRect(h,out b)){skipped++;continue;}
            var r=Rectangle.FromLTRB(b.l,b.t,b.r,b.b);
            if(r.Width<=0||r.Height<=0||!region.IntersectsWith(r))continue;
            bool visible=IsWindowVisible(h);
            if(!visible && pid!=shell && pid!=self)continue;
            cls.Clear();
            if(GetClassName(h,cls,cls.Capacity)==0)continue;
            string c=cls.ToString();
            bool frame=c=="ApplicationFrameWindow";
            if(pid==self&&!Regex.IsMatch(c,"(?i)ime|candidate|input|cicero|mscand"))continue;
            if(!frame && (r.Width<40||r.Height<12||r.Height>input.Height*15))continue;
            int cloak;
            if(DwmGetWindowAttribute(h,14,out cloak,4)!=0)cloak=-1;
            int style=GetWindowLong(h,-20);
            string key=r.ToString()+visible+"/"+cloak+"/"+style;
            if(baseline){before[h]=key;continue;}
            string prior;
            bool changed=!before.TryGetValue(h,out prior)||prior!=key;
            if(!changed&&!frame)continue;
            if(!visible&&!frame)continue;
            string name=Name(pid);
            R bounds;
            string extent=Frame(h,9,out bounds,16)==0 && bounds.r>bounds.l && bounds.b>bounds.t?
                (bounds.r-bounds.l)+"×"+(bounds.b-bounds.t):"未知";
            bool known=name!="其他"&&name!="未知";
            string label=(known||frame)&&Regex.IsMatch(c,@"\A[a-zA-Z_#][a-zA-Z0-9_.:# -]{0,79}\z")?c:"已省略";
            int dpi=Environment.OSVersion.Version.Build>=14393?(int)GetDpiForWindow(h):0;
            int effective=dpi==0?96:dpi;
            var fit=Host.Fit(r,effective,style,0);
            bool screen=fit.IsEmpty||Screen.FromRectangle(fit).Bounds.IntersectsWith(fit);
            string row=(changed?"变化":"基线已有")+" | "+name+" | "+label+" | "+r.Width+"×"+r.Height+
                " | DWM "+extent+" | DPI "+(dpi==0?"未知，按 96":dpi.ToString())+" | 0x"+style.ToString("X8")+
                " | "+Rule(c,pid==shell,visible,cloak,style,r,effective,screen);
            if(rows.Count<24)rows.Add(row);
            else if(!rows.Contains(row))capped=true;
        }
        if(!baseline)samples++;
    }
    public string Summary(){
        var list=new List<string>(rows);
        list.Sort(StringComparer.Ordinal);
        return "采样 "+samples+" 次，句柄或边界查询失败 "+skipped+" 次"+(capped?"，结果有截断":"")+
         "\r\n"+(list.Count==0?"未发现相关窗口变化。请确认显示过候选栏。":string.Join("\r\n",list));
    }
}

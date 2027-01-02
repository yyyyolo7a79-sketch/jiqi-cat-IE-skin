using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Windows.Forms;

class Host {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string name);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
 [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int v,int size);
 [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
 [DllImport("ntdll.dll")] static extern int RtlGetVersion(ref OsVersionInfo info);

 delegate void WinEventProc(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint thread,uint time);
 [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min,uint max,IntPtr module,WinEventProc fn,uint pid,uint thread,uint flags);
 [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);

 [StructLayout(LayoutKind.Sequential)] struct Rect {public int l,t,r,b;}
 [StructLayout(LayoutKind.Sequential)] struct OsVersionInfo {
  public int size,major,minor,build,platform;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string csd;
 }

 static readonly int osBuild=DetectBuild();
 public static bool IsWin11 {get{return osBuild>=22000;}}
 public static int OsBuild {get{return osBuild;}}

 static int DetectBuild(){
  try{
   var v=new OsVersionInfo{size=Marshal.SizeOf(typeof(OsVersionInfo))};
   if(RtlGetVersion(ref v)==0 && v.build>0)return v.build;
  }catch{}
  return Environment.OSVersion.Version.Build;
 }

 // 兼容 Win10 1703 以前缺少 SetProcessDpiAwarenessContext 的环境
 public static void EnableDpiAwareness(){
  try{SetProcessDpiAwarenessContext(new IntPtr(-4));}
  catch{try{SetProcessDPIAware();}catch{}}
 }

 static int WindowDpi(IntPtr h){
  try{
   int dpi=(int)GetDpiForWindow(h);
   if(dpi>0)return dpi;
  }catch{}
  return 96;
 }

 public static IntPtr ForegroundWindow(){return GetForegroundWindow();}

 static bool IsWin10ImeHost(int pid){
  try{
   using(var p=Process.GetProcessById(pid)){
    string n=p.ProcessName;
    return string.Equals(n,"TextInputHost",StringComparison.OrdinalIgnoreCase)
     ||string.Equals(n,"InputApp",StringComparison.OrdinalIgnoreCase)
     ||string.Equals(n,"ChsIME",StringComparison.OrdinalIgnoreCase)
     ||string.Equals(n,"WindowsInternal.ComposableShell.Experiences.TextInput.InputApp",StringComparison.OrdinalIgnoreCase);
   }
  }catch{return false;}
 }

 // 事件钩子：监听 Show/Hide、移动缩放与 Win11 DWM Cloak/Uncloak，毫秒级同步显示/移动/收起
 WinEventProc callback;
 IntPtr hookVis,hookMove,hookCloak;
 int watchedPid;
 IntPtr cachedModern,cachedClassic;
 public Action Changed {get;set;}
 public Action Hidden {get;set;}
 public bool Watching {get{return hookVis!=IntPtr.Zero && hookMove!=IntPtr.Zero;}}

 public void Stop(){
  watchedPid=0;
  if(hookVis!=IntPtr.Zero)UnhookWinEvent(hookVis);
  if(hookMove!=IntPtr.Zero)UnhookWinEvent(hookMove);
  if(hookCloak!=IntPtr.Zero)UnhookWinEvent(hookCloak);
  hookVis=hookMove=hookCloak=IntPtr.Zero;
 }

 public void Watch(IntPtr targetHwnd,int pid,bool classic){
  if(classic)cachedClassic=targetHwnd;
  else cachedModern=targetHwnd;
  if(Changed==null||pid<=0||(watchedPid==pid&&Watching))return;
  Stop();
  watchedPid=pid;
  if(callback==null)callback=delegate(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint thread,uint time){
   if(obj!=0||child!=0)return;
   bool isKnown=(hwnd!=IntPtr.Zero)&&(hwnd==cachedModern||hwnd==cachedClassic);
   if(isKnown && (evt==0x8017||evt==0x8003||evt==0x8001)){
    if(Hidden!=null){try{Hidden();}catch(System.ComponentModel.Win32Exception){}}
    return;
   }
   if(Changed!=null && (isKnown||(cachedModern==IntPtr.Zero&&(evt==0x8018||evt==0x8002)))){
    try{Changed();}catch(System.ComponentModel.Win32Exception){}
   }
  };
  hookVis=SetWinEventHook(0x8001,0x8003,IntPtr.Zero,callback,(uint)pid,0,0);
  hookMove=SetWinEventHook(0x800B,0x800B,IntPtr.Zero,callback,(uint)pid,0,0);
  // Cloak/Uncloak 事件频率极低且可能由 DWM/TextInputHost 触发，监听全局并按句柄精确过滤，确保 0 毫秒收起无残影
  hookCloak=SetWinEventHook(0x8017,0x8018,IntPtr.Zero,callback,0,0,0);
 }

 public string status="等待系统候选窗",details="仅检查窗口边界和显示状态";
 public int count;

 // 保留原 Win11 规则签名以兼容 diagnostic/PinyinProbe 对照测试
 public static Rectangle Fit(Rectangle box,int dpi,int style,int cloak){
  double d=dpi/96.0;
  if(cloak!=0 || (style&0x08000008)!=0x08000008 || box.Height<48*d || box.Height>96*d || box.Width<box.Height*3)return Rectangle.Empty;
  int x=(int)Math.Round(11*d), y=(int)Math.Round(19*d);
  return new Rectangle(box.Left+x,box.Top+y+1,box.Width-2*x,box.Height-2*y-2);
 }

 // Win10 2004-22H2 新版微软拼音 ApplicationFrameWindow：无 Win11 大阴影边距（如 19045 144 DPI 实测 870x69 / 1059x69）
 public static Rectangle FitWin10Modern(Rectangle box,int dpi,int style,int cloak){
  double d=dpi/96.0;
  if(cloak!=0 || (style&0x08000008)!=0x08000008 || box.Height<30*d || box.Height>76*d || box.Width<box.Height*2.5)return Rectangle.Empty;
  return box;
 }

 // Win10 1809-1909 及 Win10/Win11 兼容模式传统候选窗：Microsoft.IME.UIManager.CandidateWindow.Host
 public static Rectangle FitClassic(Rectangle box,int dpi,int style,int cloak){
  double d=dpi/96.0;
  if(cloak!=0 || (style&0x08000008)!=0x08000008 || box.Height<26*d || box.Height>96*d || box.Width<box.Height*2.2)return Rectangle.Empty;
  return box;
 }

 public static Rectangle FitModern(Rectangle box,int dpi,int style,int cloak,bool win11){
  return win11?Fit(box,dpi,style,cloak):FitWin10Modern(box,dpi,style,cloak);
 }

 // 快速测量已知窗口句柄（供 WinEventHook 实时路径与单元测试复用）
 public Rectangle MeasureModern(IntPtr h,bool win11){
  if(h==IntPtr.Zero||!IsWindow(h)||!IsWindowVisible(h))return Rectangle.Empty;
  Rect r;int cloak;
  if(!GetWindowRect(h,out r)||DwmGetWindowAttribute(h,14,out cloak,4)!=0)return Rectangle.Empty;
  var raw=Rectangle.FromLTRB(r.l,r.t,r.r,r.b);
  int dpi=WindowDpi(h);
  var a=FitModern(raw,dpi,GetWindowLong(h,-20),0,win11);
  if(a.IsEmpty)return Rectangle.Empty;
  string tag=win11?"Win11 现代候选窗":"Win10 紧凑候选窗";
  status=tag+" "+raw.Width+" × "+raw.Height+"（DPI "+dpi+"）"+(cloak==0?" 显示":" 已收起");
  if(cloak!=0)return Rectangle.Empty;
  return Screen.FromRectangle(a).Bounds.IntersectsWith(a)?a:Rectangle.Empty;
 }

 public Rectangle MeasureClassic(IntPtr h){
  if(h==IntPtr.Zero||!IsWindow(h)||!IsWindowVisible(h))return Rectangle.Empty;
  Rect r;
  if(!GetWindowRect(h,out r))return Rectangle.Empty;
  int cloak=0;
  if(DwmGetWindowAttribute(h,14,out cloak,4)!=0)cloak=0;
  var raw=Rectangle.FromLTRB(r.l,r.t,r.r,r.b);
  int dpi=WindowDpi(h);
  var a=FitClassic(raw,dpi,GetWindowLong(h,-20),0);
  if(a.IsEmpty)return Rectangle.Empty;
  status="传统候选窗 "+raw.Width+" × "+raw.Height+"（DPI "+dpi+"）"+(cloak==0?" 显示":" 已收起");
  if(cloak!=0)return Rectangle.Empty;
  return Screen.FromRectangle(a).Bounds.IntersectsWith(a)?a:Rectangle.Empty;
 }

 public Rectangle Find(bool probe){
  bool win11=IsWin11;

  // 0. O(1) 快速路径：若已缓存现代/传统候选窗句柄，直接测量，毫秒级响应
  if(cachedModern!=IntPtr.Zero){
   if(!IsWindow(cachedModern)){cachedModern=IntPtr.Zero;}
   else{
    var fast=MeasureModern(cachedModern,win11);
    if(!fast.IsEmpty){count++;return fast;}
   }
  }
  if(cachedClassic!=IntPtr.Zero){
   if(!IsWindow(cachedClassic)){cachedClassic=IntPtr.Zero;}
   else{
    var fast=MeasureClassic(cachedClassic);
    if(!fast.IsEmpty){count++;return fast;}
   }
  }

  // 1. 扫描现代微软拼音宿主窗口（Win11 / Win10 2004+ 新版），即使已收起也提前挂钩等待 Uncloak
  int shell;GetWindowThreadProcessId(GetShellWindow(),out shell);
  if(!probe && !Watching && shell>0)Watch(cachedModern,shell,false);

  IntPtr h=IntPtr.Zero;
  for(int j=0;j<128;j++){
   h=FindWindowEx(IntPtr.Zero,h,"ApplicationFrameWindow",null);
   if(h==IntPtr.Zero)break;
   int pid;GetWindowThreadProcessId(h,out pid);
   if(!IsWindowVisible(h))continue;
   if(pid!=shell && (win11 || !IsWin10ImeHost(pid)))continue;
   Rect r;int cloak;
   if(!GetWindowRect(h,out r)||DwmGetWindowAttribute(h,14,out cloak,4)!=0)continue;
   var raw=Rectangle.FromLTRB(r.l,r.t,r.r,r.b);
   int dpi=WindowDpi(h);
   var a=FitModern(raw,dpi,GetWindowLong(h,-20),0,win11);
   if(a.IsEmpty)continue;
   if(!probe)Watch(h,pid,false);
   string tag=win11?"Win11 现代候选窗":"Win10 紧凑候选窗";
   status=tag+" "+raw.Width+" × "+raw.Height+"（DPI "+dpi+"）"+(cloak==0?" 显示":" 已收起");
   if(cloak!=0)continue;
   if(Screen.FromRectangle(a).Bounds.IntersectsWith(a)){count++;return a;}
  }

  // 2. 回退扫描传统 TSF UIManager 候选窗（Win10 1809-1909 及 Win10/Win11 兼容模式）
  int fgPid=0;
  IntPtr fg=GetForegroundWindow();
  if(fg!=IntPtr.Zero)GetWindowThreadProcessId(fg,out fgPid);
  IntPtr fallbackHwnd=IntPtr.Zero;
  int fallbackPid=0;
  Rectangle fallback=Rectangle.Empty;
  string fallbackStatus=null;
  h=IntPtr.Zero;
  for(int j=0;j<128;j++){
   h=FindWindowEx(IntPtr.Zero,h,"Microsoft.IME.UIManager.CandidateWindow.Host",null);
   if(h==IntPtr.Zero)break;
   if(!IsWindowVisible(h))continue;
   Rect r;
   if(!GetWindowRect(h,out r))continue;
   int cloak=0;
   if(DwmGetWindowAttribute(h,14,out cloak,4)!=0)cloak=0;
   var raw=Rectangle.FromLTRB(r.l,r.t,r.r,r.b);
   int dpi=WindowDpi(h);
   var a=FitClassic(raw,dpi,GetWindowLong(h,-20),0);
   if(a.IsEmpty)continue;
   string st="传统候选窗 "+raw.Width+" × "+raw.Height+"（DPI "+dpi+"）"+(cloak==0?" 显示":" 已收起");
   if(cloak!=0){status=st;continue;}
   if(!Screen.FromRectangle(a).Bounds.IntersectsWith(a))continue;
   int pid;GetWindowThreadProcessId(h,out pid);
   if(fgPid!=0 && pid==fgPid){
    status=st;
    if(!probe)Watch(h,pid,true);
    count++;return a;
   }
   if(fallback.IsEmpty){fallback=a;fallbackHwnd=h;fallbackPid=pid;fallbackStatus=st;}
  }
  if(!fallback.IsEmpty){
   status=fallbackStatus;
   if(!probe)Watch(fallbackHwnd,fallbackPid,true);
   count++;return fallback;
  }
  return Rectangle.Empty;
 }
}

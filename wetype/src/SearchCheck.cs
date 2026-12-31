using System;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;

class SearchCheck {

 [DllImport("user32.dll")] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RECT r);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int v,int size);
 [StructLayout(LayoutKind.Sequential)] struct RECT {public int l,t,r,b;}
 readonly HashSet<int> ids=new HashSet<int>();
 long next,refresh;
 public string panelStatus="尚未检测到搜索面板";
 public SearchCheck(){}
 public SearchCheck(int testPid){ids.Add(testPid);refresh=long.MaxValue;}
 public string result="暂无重叠记录";
 public Rectangle blocked,source;
 public void Sample(long ms,Rectangle a,Sprite left,Sprite right,Sprite belly){
  if(ms<next&&a==source)return;
  if(a!=source)blocked=Rectangle.Empty;
  source=a;
  next=ms+(a.IsEmpty?300:180);
  if(ms>=refresh){
   refresh=ms+5000;ids.Clear();
   foreach(string name in new[]{"SearchHost","StartMenuExperienceHost"})
    foreach(var p in Process.GetProcessesByName(name))using(p)ids.Add(p.Id);
  }
  bool above=false,seen=false;
  int covered=0,total=0;
  IntPtr h=IntPtr.Zero;
  for(int i=0;i<512;i++){
   h=FindWindowEx(IntPtr.Zero,h,a.IsEmpty&&refresh!=long.MaxValue?"Windows.UI.Core.CoreWindow":null,null);
   if(h==IntPtr.Zero)break;
   if(!IsWindowVisible(h))continue;
   bool our=false;
   foreach(var layer in new[]{left,right,belly}){
    if(layer.IsHandleCreated&&h==layer.Handle){seen=true;our=true;break;}
   }
   if(our)continue;
   int pid;GetWindowThreadProcessId(h,out pid);
   if(!ids.Contains(pid))continue;
   RECT r;int cloak;
   if(!GetWindowRect(h,out r)||r.r-r.l<300||r.b-r.t<150||DwmGetWindowAttribute(h,14,out cloak,4)!=0||cloak!=0)continue;
   Rectangle panel=Rectangle.FromLTRB(r.l,r.t,r.r,r.b);
   if(!a.IsEmpty&&!panel.IntersectsWith(a))continue;
   panelStatus=DateTime.Now.ToString("HH:mm:ss")+"  "+(a.IsEmpty?"搜索面板可见，未定位候选栏":"搜索面板可见，已定位候选栏");
   if(a.IsEmpty)return;
   if(blocked==panel)return;
   blocked=Rectangle.Empty;
   above=!seen;
   foreach(var layer in new[]{left,right,belly})if(layer.Visible){
    total++;if(panel.Contains(layer.Bounds))covered++;
   }
   if(above&&total>0&&covered==total)blocked=panel;
   result=DateTime.Now.ToString("HH:mm:ss")+"  "+(a.IsEmpty?"搜索面板可见，尚未定位微信候选栏":
    "已定位 "+a.Width+" × "+a.Height+"，装饰 "+total+" 层，重叠 "+covered+" 层，"+(above?"搜索面板在前":"有装饰在前"));
   return;
  }
  blocked=Rectangle.Empty;
 }
}



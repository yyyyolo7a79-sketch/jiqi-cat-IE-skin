using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Host {
 const string Candidate="WeType.NativeCandidate.Direct2D.v2";
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string name);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int v,int size);
 [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
 [StructLayout(LayoutKind.Sequential)] struct Rect {public int l,t,r,b;}
 public string status="等待微信输入法横排候选窗";
 int owner;
 IntPtr known;
 delegate void Handler(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint thread,uint time);
 [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min,uint max,IntPtr module,Handler fn,uint pid,uint thread,uint flags);
 [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
 Handler callback;
 IntPtr visibility,movement,target;
 public Action Changed;
 public bool Watching {get{return visibility!=IntPtr.Zero&&movement!=IntPtr.Zero;}}
 public void Stop(){
  target=IntPtr.Zero;
  if(visibility!=IntPtr.Zero)UnhookWinEvent(visibility);
  if(movement!=IntPtr.Zero)UnhookWinEvent(movement);
  visibility=movement=IntPtr.Zero;
 }
 public void Watch(IntPtr h,int pid){
  if(Changed==null||pid<=0||target==h)return;
  Stop();target=h;
  if(callback==null)callback=delegate(IntPtr hook,uint evt,IntPtr hwnd,int obj,int child,uint thread,uint time){
   if(hwnd==target&&obj==0&&child==0&&Changed!=null){
    try{Changed();}catch(System.ComponentModel.Win32Exception){}
   }
  };
  visibility=SetWinEventHook(0x8001,0x8003,IntPtr.Zero,callback,(uint)pid,0,0);
  movement=SetWinEventHook(0x800B,0x800B,IntPtr.Zero,callback,(uint)pid,0,0);
 }
 bool Renderer(IntPtr h){
  int pid;
  if(GetWindowThreadProcessId(h,out pid)==0)return false;
  if(h==known&&pid==owner)return true;
  try{
   using(var p=Process.GetProcessById(pid)){
    if(!String.Equals(p.ProcessName,"wetype_renderer",StringComparison.OrdinalIgnoreCase))return false;
   }
  }catch(ArgumentException){return false;}catch(InvalidOperationException){return false;}catch(System.ComponentModel.Win32Exception){return false;}
  owner=pid;known=h;return true;
 }
 public static Rectangle Fit(Rectangle box,int dpi,int cloak){
  double d=dpi/96.0;
  if(cloak!=0 || box.Height<18*d || box.Height>80*d || box.Width<box.Height*2)return Rectangle.Empty;
  return box;
 }
 public Rectangle Measure(IntPtr h,bool probe){
  Rect r; int cloak;
  if(h==IntPtr.Zero||(!probe&&!IsWindowVisible(h))||!GetWindowRect(h,out r))return Rectangle.Empty;
  if(DwmGetWindowAttribute(h,14,out cloak,4)!=0)cloak=0;
  int dpi=(int)GetDpiForWindow(h);if(dpi==0)dpi=96;
  var raw=Rectangle.FromLTRB(r.l,r.t,r.r,r.b);
  var a=Fit(raw,dpi,cloak);
  if(!probe)status="微信候选窗 "+raw.Width+" × "+raw.Height+(a.IsEmpty?"（已跳过）":"");
  return !a.IsEmpty&&Screen.FromRectangle(a).Bounds.IntersectsWith(a)?a:Rectangle.Empty;
 }
 public Rectangle Find(bool probe){
  IntPtr h=IntPtr.Zero;
  for(int j=0;j<16;j++){
   h=FindWindowEx(IntPtr.Zero,h,Candidate,null);
   if(h==IntPtr.Zero)break;
   if(!Renderer(h))continue;
   if(!probe&&(target==IntPtr.Zero||IsWindowVisible(h)))Watch(h,owner);
   var a=Measure(h,probe);
   if(!a.IsEmpty)return a;
  }
  if(!probe&&target!=IntPtr.Zero&&target!=known)Watch(known,owner);
  return Rectangle.Empty;
 }
}

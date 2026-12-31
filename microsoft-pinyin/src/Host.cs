using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Windows.Forms;
class Host {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string name);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,out int v,int size);
 [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr c);
 [StructLayout(LayoutKind.Sequential)] struct Rect {public int l,t,r,b;}
 public string status="等待系统候选窗",details="仅检查窗口边界和显示状态";
 public int count;
 public static Rectangle Fit(Rectangle box,int dpi,int style,int cloak){
  double d=dpi/96.0;
  if(cloak!=0 || (style&0x08000008)!=0x08000008 || box.Height<48*d || box.Height>96*d || box.Width<box.Height*3)return Rectangle.Empty;
  int x=(int)Math.Round(11*d), y=(int)Math.Round(19*d);
  return new Rectangle(box.Left+x,box.Top+y+1,box.Width-2*x,box.Height-2*y-2);
 }
 public Rectangle Find(bool probe){
  int shell;GetWindowThreadProcessId(GetShellWindow(),out shell);
  IntPtr h=IntPtr.Zero;
  for(int j=0;j<128;j++){
   h=FindWindowEx(IntPtr.Zero,h,"ApplicationFrameWindow",null);
   if(h==IntPtr.Zero)break;
   int pid;GetWindowThreadProcessId(h,out pid);
   if(pid!=shell||!IsWindowVisible(h))continue;
   Rect r;int cloak;
   if(!GetWindowRect(h,out r)||DwmGetWindowAttribute(h,14,out cloak,4)!=0)continue;
   var raw=Rectangle.FromLTRB(r.l,r.t,r.r,r.b);
   int dpi=(int)GetDpiForWindow(h);if(dpi==0)dpi=96;
   var a=Fit(raw,dpi,GetWindowLong(h,-20),0);
   if(a.IsEmpty)continue;
   status="系统浮窗 "+raw.Width+" × "+raw.Height+(cloak==0?" 显示":" 已收起");
   if(cloak!=0)continue;
   if(Screen.FromRectangle(a).Bounds.IntersectsWith(a)){count++;return a;}
  }
  return Rectangle.Empty;
 }
}

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Sprite : Form {
 [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dst,ref Point pt,ref Size size,IntPtr src,ref Point origin,uint key,ref uint blend,uint flags);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr h);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{
  var c=base.CreateParams;c.ExStyle|=0x080800A8;return c;
 }}
 public Sprite(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;}
 public void PaintFrame(Bitmap atlas,int k,bool left,Rectangle pos,bool tuck, Rectangle screen){
  var full=pos;pos.Intersect(screen);
  if(pos.Width<=0||pos.Height<=0){Hide();return;}
  Point p=pos.Location,origin=Point.Empty; Size size=pos.Size;
  using(var b=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb)){
   using(Graphics g=Graphics.FromImage(b)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.DrawImage(atlas,new Rectangle(full.Left-pos.Left,full.Top-pos.Top,full.Width,full.Height),new Rectangle(k%8*320+(left?0:164),k/8*260+(tuck?152:0),left?164:156,tuck?108:(left?200:260)),GraphicsUnit.Pixel);
   }
   Send(b,p);
  }
 }
 bool previousDemo;
 public void Belly(Rectangle a, int extra,bool demo){
  if(demo)extra=Math.Max(extra,10);
  if(a.IsEmpty){Hide();return;}
  int top=5;
  var pos=new Rectangle(a.X,a.Y-top,a.Width,a.Height+top+extra);
  if(Visible&&Bounds==pos&&previousDemo==demo)return;
  previousDemo=demo;
  using(var b=new Bitmap(pos.Width,pos.Height,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(b)){
    int w=b.Width,h=b.Height;
    using(var violet=new LinearGradientBrush(new Point(0,0),new Point(w,0),Color.FromArgb(141,127,223),Color.FromArgb(140,119,223))){
     violet.InterpolationColors=new ColorBlend{Colors=new[]{Color.FromArgb(139,117,203),Color.FromArgb(245,173,228),Color.FromArgb(140,136,238),Color.FromArgb(245,173,228),Color.FromArgb(139,117,203)},Positions=new[]{0f,.25f,.5f,.75f,1f}};
     g.FillRectangle(violet,0,0,w,5);
     g.FillRectangle(violet,0,h-7,w,7);
    }
    using(var cream=new SolidBrush(Color.FromArgb(255,244,245))){
     
     g.FillRectangle(cream,0,top+a.Height,w,extra-7);
     if(demo){
      g.FillRectangle(cream,0,top,w,a.Height);
      using(var font=new Font("Microsoft YaHei UI",17,GraphicsUnit.Pixel))
       TextRenderer.DrawText(g,"1  极其     2  机器     3  及其     4  激起     5  记起",font,new Rectangle(14,top,w-28,a.Height),Color.Indigo,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
     }
    }
    using(var line=new Pen(Color.FromArgb(66,44,101),2)){
     g.DrawLine(line,0,h-1,w,h-1);
     g.DrawLine(line,0,0,w,0);
    }
    g.DrawLine(Pens.Wheat,0,4,w,4);
    g.DrawLine(Pens.Wheat,0,h-7,w,h-7);
    g.SmoothingMode=SmoothingMode.AntiAlias;
    foreach(int x in new[]{18,w-18}){
     int y=h-6;
     var pts=new[]{new Point(x,y-6),new Point(x+2,y-2),new Point(x+7,y),new Point(x+2,y+2),new Point(x,y+5),new Point(x-2,y+2),new Point(x-7,y),new Point(x-2,y-2)};
     g.FillPolygon(Brushes.LemonChiffon,pts);g.DrawPolygon(Pens.MediumPurple,pts);
    }
   }
   Send(b,pos.Location);
  }
 }
 void Send(Bitmap b,Point p){
   Size size=b.Size;Point origin=Point.Empty;
   var dc=CreateCompatibleDC(IntPtr.Zero);
   var bmp=b.GetHbitmap(Color.FromArgb(0));var old=SelectObject(dc,bmp);
   try{
    uint blend=0x01ff0000;
    if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref p,ref size,dc,ref origin,0,ref blend,2))throw new System.ComponentModel.Win32Exception();
   }finally{SelectObject(dc,old);DeleteObject(bmp);DeleteDC(dc);}
  if(!Visible)Show();
  SetWindowPos(Handle,new IntPtr(-1),p.X,p.Y,size.Width,size.Height,0x10);
 }
}


using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

class Sprite : Form {
 [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dst,ref Point pt,ref Size size,IntPtr src,ref Point origin,uint key,ref uint blend,uint flags);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int cmd);
 [DllImport("user32.dll")] static extern IntPtr BeginDeferWindowPos(int count);
 [DllImport("user32.dll")] static extern IntPtr DeferWindowPos(IntPtr hdwp,IntPtr h,IntPtr after,int x,int y,int cx,int cy,uint flags);
 [DllImport("user32.dll")] static extern bool EndDeferWindowPos(IntPtr hdwp);
 [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr h);
 [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
 [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);

 static readonly IntPtr HWND_TOPMOST=new IntPtr(-1);
 const uint SWP_NOSIZE=0x0001,SWP_NOMOVE=0x0002,SWP_NOACTIVATE=0x0010,SWP_SHOWWINDOW=0x0040;

 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{
  var c=base.CreateParams;c.ExStyle|=0x080800A8;return c;
 }}

 bool shown;
 // 缓存上次绘制内容参数：若仅窗口平移、帧号/尺寸/裁切未变，直接跳过 GDI+ 重绘并用原子移动避免拖尾残影
 int cKind,cFrame=-1,cRot,cOx,cOy,cFw,cFh,cW,cH;
 byte cAlpha=255;
 bool cLeft,cTuck;
 Point cPos;
 Point pendingPos;
 bool hasPendingMove;

 public Sprite(){FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;}
 public bool IsShown {get{return shown;}}

 public void HideFast(){
  hasPendingMove=false;
  if(!shown && !Visible)return;
  if(IsHandleCreated)ShowWindow(Handle,0);
  else Hide();
  shown=false;
 }

 // 同一批中仅发生平移的图层通过 DeferWindowPos 一次原子提交，避免三层先后跳动造成残影
 public static void CommitMoves(params Sprite[] sprites){
  int n=0;
  for(int i=0;i<sprites.Length;i++)if(sprites[i].hasPendingMove)n++;
  if(n==0)return;
  IntPtr hdwp=BeginDeferWindowPos(n);
  for(int i=0;i<sprites.Length;i++){
   var s=sprites[i];
   if(!s.hasPendingMove)continue;
   s.hasPendingMove=false;
   Point pt=s.pendingPos;
   uint flags=SWP_NOSIZE|SWP_NOACTIVATE|(s.shown?0u:SWP_SHOWWINDOW);
   if(hdwp!=IntPtr.Zero)hdwp=DeferWindowPos(hdwp,s.Handle,HWND_TOPMOST,pt.X,pt.Y,0,0,flags);
   else SetWindowPos(s.Handle,HWND_TOPMOST,pt.X,pt.Y,0,0,flags);
   s.cPos=pt;
   s.shown=true;
  }
  if(hdwp!=IntPtr.Zero)EndDeferWindowPos(hdwp);
 }

 // left 裁切宽度取 162（去除精灵图右侧 2px 透明边距），让猫爪与肚皮左沿零缝贴合
 // rot: 0=正常横向；270=左贴边底侧倒挂探头；90=左下贴边顶侧正立探头；alpha: 255=不透明，半透明防挡拼音时约 115
 public void PaintFrame(Bitmap atlas,int k,bool left,Rectangle pos,bool tuck,Rectangle screen,int rot=0,byte alpha=255){
  hasPendingMove=false;
  var full=pos;
  pos.Intersect(screen);
  if(pos.Width<=0||pos.Height<=0){HideFast();return;}
  int ox=full.Left-pos.Left,oy=full.Top-pos.Top;
  if(cKind==1 && cFrame==k && cLeft==left && cTuck==tuck && cRot==rot && cAlpha==alpha &&
     cOx==ox && cOy==oy && cFw==full.Width && cFh==full.Height &&
     cW==pos.Width && cH==pos.Height){
   if(!shown || cPos!=pos.Location){
    if(!IsHandleCreated){var _=Handle;}
    pendingPos=pos.Location;
    hasPendingMove=true;
   }
   return;
  }
  var src=new Rectangle(k%8*320+(left?0:164),k/8*260+(tuck?152:0),left?162:156,tuck?108:(left?200:260));
  using(var b=new Bitmap(pos.Width,pos.Height,PixelFormat.Format32bppPArgb)){
   using(Graphics g=Graphics.FromImage(b)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    var dst=new Rectangle(ox,oy,full.Width,full.Height);
    if(rot==0){
     g.DrawImage(atlas,dst,src,GraphicsUnit.Pixel);
    }else{
     using(var cell=new Bitmap(src.Width,src.Height,PixelFormat.Format32bppPArgb)){
      using(var cg=Graphics.FromImage(cell))cg.DrawImage(atlas,new Rectangle(0,0,src.Width,src.Height),src,GraphicsUnit.Pixel);
      cell.RotateFlip(rot==90?RotateFlipType.Rotate90FlipNone:RotateFlipType.Rotate270FlipNone);
      g.DrawImage(cell,dst,new Rectangle(0,0,cell.Width,cell.Height),GraphicsUnit.Pixel);
     }
    }
   }
   Send(b,pos.Location,alpha);
  }
  cKind=1;cFrame=k;cLeft=left;cTuck=tuck;cRot=rot;cAlpha=alpha;
  cOx=ox;cOy=oy;cFw=full.Width;cFh=full.Height;cW=pos.Width;cH=pos.Height;cPos=pos.Location;
 }

 public void Belly(Rectangle a,int extra){
  hasPendingMove=false;
  if(a.IsEmpty||extra<=0){HideFast();return;}
  int top=5;
  var pos=new Rectangle(a.X,a.Y-top,a.Width,a.Height+top+extra);
  if(cKind==2 && cW==pos.Width && cH==pos.Height && cFrame==extra){
   if(!shown || cPos!=pos.Location){
    if(!IsHandleCreated){var _=Handle;}
    pendingPos=pos.Location;
    hasPendingMove=true;
   }
   return;
  }
  using(var b=new Bitmap(pos.Width,pos.Height,PixelFormat.Format32bppPArgb)){
   using(Graphics g=Graphics.FromImage(b)){
    int w=b.Width,h=b.Height;
    using(var violet=new LinearGradientBrush(new Point(0,0),new Point(w,0),Color.FromArgb(141,127,223),Color.FromArgb(140,119,223))){
     violet.InterpolationColors=new ColorBlend{Colors=new[]{Color.FromArgb(139,117,203),Color.FromArgb(245,173,228),Color.FromArgb(140,136,238),Color.FromArgb(245,173,228),Color.FromArgb(139,117,203)},Positions=new[]{0f,.25f,.5f,.75f,1f}};
     g.FillRectangle(violet,0,0,w,5);
     g.FillRectangle(violet,0,h-7,w,7);
    }
    using(var cream=new SolidBrush(Color.FromArgb(255,244,245))){
     g.FillRectangle(cream,0,top,w,3);
     if(extra>3)g.FillRectangle(cream,0,top+a.Height-4,w,extra-3);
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
   Send(b,pos.Location,255);
  }
  cKind=2;cFrame=extra;cAlpha=255;cW=pos.Width;cH=pos.Height;cPos=pos.Location;
 }

 void Send(Bitmap b,Point p,byte alpha){
  if(!IsHandleCreated){var _=Handle;}
  Size size=b.Size;Point origin=Point.Empty;
  var dc=CreateCompatibleDC(IntPtr.Zero);
  var bmp=b.GetHbitmap(Color.FromArgb(0));var old=SelectObject(dc,bmp);
  try{
   uint blend=0x01000000u|((uint)alpha<<16);
   if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref p,ref size,dc,ref origin,0,ref blend,2))throw new System.ComponentModel.Win32Exception();
  }finally{SelectObject(dc,old);DeleteObject(bmp);DeleteDC(dc);}
  if(!shown){
   SetWindowPos(Handle,HWND_TOPMOST,p.X,p.Y,size.Width,size.Height,SWP_NOACTIVATE|SWP_SHOWWINDOW);
   shown=true;
  }else{
   SetWindowPos(Handle,HWND_TOPMOST,0,0,0,0,SWP_NOMOVE|SWP_NOSIZE|SWP_NOACTIVATE);
  }
 }
}

using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;

class Cat:ApplicationContext {
 readonly ToolStripMenuItem start=new ToolStripMenuItem("登录时自动启动");
 Notice notice;
 void ShowNotice(bool already){
  RefreshLogin();
  if(notice==null||notice.IsDisposed){
   notice=new Notice(already,start);
   notice.Show();
  }else notice.MarkRunning();
  notice.Activate();
 }
 void RefreshLogin(){
  try{start.Checked=Login.Enabled();start.Enabled=true;}
  catch{start.Enabled=false;}
 }
 readonly Host host=new Host();
 readonly Sprite left=new Sprite(),right=new Sprite(),belly=new Sprite();
 int pad=12;
 readonly NotifyIcon tray=new NotifyIcon();
 readonly Timer timer=new Timer();
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly Bitmap atlas=new Bitmap(typeof(Cat).Assembly.GetManifestResourceStream("sprites.png"));
 long demoUntil;
 bool paused;
 int last=-1;
 Rectangle prev;
 static Rectangle Place(Rectangle a,Rectangle screen,bool head,int extra=18){
  int h=Math.Min(172,Math.Max(64,2*a.Height+extra));
  int w=(int)(h*(head?.82:.60));
  if(!head){
   double scale=(a.Height+extra+(extra>0?5:0))/103.0;
   w=(int)Math.Round(156*scale);h=(int)Math.Round(260*scale);
  }
  int x=head?a.Left-w:a.Right;
  int y=a.Top+(a.Height+extra-h)/2-(extra>0?2:0);
  if(!head)y=a.Top-(extra>0?5:0)-(int)Math.Round(h*49.0/260);
  int clipTop=Math.Max(0,screen.Top-y);
  int clipBottom=Math.Max(0,y+h-screen.Bottom);
  if(x<screen.Left||x+w>screen.Right){
   if(!head){
    int th=(int)Math.Round(h*108.0/260);
    return a.Bottom+extra+th<=screen.Bottom?new Rectangle(a.Right-w,a.Bottom+extra,w,th):Rectangle.Empty;
   }
   x=head?a.Left:a.Right-w;
   y=a.Bottom+extra+h<=screen.Bottom?a.Bottom+extra:a.Top-h;
  }
  var box=new Rectangle(x,y+clipTop,w,h-clipTop-clipBottom);
  return box.Height>0&&screen.Contains(box)&&!box.IntersectsWith(a)?box:Rectangle.Empty;
 }
 void Draw(Rectangle a,int k){
  Rectangle screen=Screen.FromRectangle(a).WorkingArea;
  int extra=Math.Min((int)Math.Round(pad*a.Height/52.0),screen.Bottom-a.Bottom);
  if(extra<10)extra=0;
  belly.Belly(extra==0?Rectangle.Empty:a,extra);
  var r=Place(a,screen,false,extra);
  left.PaintFrame(atlas,k,true,Place(a,screen,true,extra));
  right.PaintFrame(atlas,k,false,r,r.Top>=a.Bottom);
 }
 void Step(object sender,EventArgs e){
  long now=clock.ElapsedMilliseconds;
  Rectangle a=paused?Rectangle.Empty:host.Find(false);
  if(!paused&&a.IsEmpty&&now<demoUntil){
   var s=Screen.FromPoint(Cursor.Position).WorkingArea;
   a=new Rectangle(s.Left+s.Width/2-220,s.Top+s.Height/2,440,54);
  }
  if(a.IsEmpty){
   if(!prev.IsEmpty){left.Hide();right.Hide();belly.Hide();prev=Rectangle.Empty;}
   timer.Interval=paused?800:100;return;
  }
  timer.Interval=30;
  int k=(int)(now*30/1000%72);
  if(k!=last||prev!=a){Draw(a,k);prev=a;last=k;}
 }
 Cat(bool test){
  if(test)return;
  var menu=new ContextMenuStrip();
  menu.Items.Add("预览动画 5 秒",null,delegate{paused=false;demoUntil=clock.ElapsedMilliseconds+5000;});
  var sizes=new ToolStripMenuItem("肚皮厚度");
  foreach(int n in new[]{0,12,18,26}){
   int value=n;
   var entry=new ToolStripMenuItem(n==0?"原尺寸":n==12?"标准":n==18?"厚":"加厚");
   entry.Click+=delegate{pad=value;last=-1;};
   sizes.DropDownOpening+=delegate{entry.Checked=pad==value;};
   sizes.DropDownItems.Add(entry);
  }
  menu.Items.Add(sizes);
  var pause=menu.Items.Add("暂停",null,delegate{paused=!paused;demoUntil=0;});
  menu.Opening+=delegate{pause.Text=paused?"恢复":"暂停";};
  menu.Items.Add(start);
  menu.Opening+=delegate{RefreshLogin();};
  start.Click+=delegate{
   try{Login.Set(!Login.Enabled());start.Checked=Login.Enabled();}
   catch(Exception ex){MessageBox.Show(ex.Message,"无法更新登录选项");}
  };
  menu.Items.Add("查看最近窗口尺寸",null,delegate{MessageBox.Show(host.status,"星眠 · 最近检测");});
  menu.Items.Add("退出星眠",null,delegate{ExitThread();});
  tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  tray.ContextMenuStrip=menu;tray.Text="星眠 0.12 · 微软拼音装饰";tray.Visible=true;
  timer.Tick+=Step;timer.Interval=75;timer.Start();
 }
 protected override void Dispose(bool disposing){
  if(disposing){if(notice!=null)notice.Dispose();timer.Dispose();tray.Visible=false;tray.Dispose();left.Dispose();right.Dispose();belly.Dispose();atlas.Dispose();}
  base.Dispose(disposing);
 }
 [STAThread] static int Main(string[] args){
  Host.SetProcessDpiAwarenessContext(new IntPtr(-4));
  bool manual=args.Length==0;
  bool normal=manual||(args.Length==1&&args[0]=="--login");
  Application.EnableVisualStyles();
  using(var request=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,normal?@"Local\JiqiNoticePinyin":null))
  using(var one=new System.Threading.Mutex(false,normal?"Local\\JiqiCatIME05":"Local\\JiqiCatCheck07")){
   try{if(!one.WaitOne(0)){
    if(manual)request.Set();
    return normal?0:4;
   }}catch(System.Threading.AbandonedMutexException){}
   bool test=args.Length==1&&args[0]=="--check";
   using(var c=new Cat(test)){
    if(normal){
     try{Login.Initialize();}catch(Exception ex){if(manual)MessageBox.Show("星眠可以继续使用。请右键托盘猫头检查登录时自动启动。"+Environment.NewLine+ex.Message,"无法设置登录启动");}
    }
    if(test){
     var raw=new Rectangle(0,0,901,110);
     if(Host.Fit(raw,144,0x8200008,0).Width!=869||!Host.Fit(raw,144,0x8200008,2).IsEmpty||!Host.Fit(raw,144,0,0).IsEmpty)return 3;
     Rectangle s=Screen.PrimaryScreen.WorkingArea;
     foreach(int x in new[]{s.Left,s.Left+200,s.Right-440})
      foreach(bool l in new[]{true,false}){
       var a=new Rectangle(x,s.Top+180,440,52);
       var r=Place(a,s,l);
       if(r.IsEmpty||r.IntersectsWith(a)||!s.Contains(r))return 2;
      }
     var edge=new Rectangle(s.Right-1137,s.Top+180,1120,54);
     var tail=Place(edge,s,false);
     if(tail.Top!=edge.Bottom+18||tail.Right!=edge.Right||tail.IntersectsWith(edge))return 5;
     c.Draw(edge,0);
     for(int k=0;k<72;k++)c.Draw(new Rectangle(s.Left+200,s.Top+180,440,52),k);
     c.left.Hide();c.right.Hide();c.belly.Hide();
    }else {
     if(args.Length==1&&args[0]=="--smoke"){
      c.demoUntil=1200;
      var stop=new Timer{Interval=1600};
      stop.Tick+=delegate{stop.Stop();c.ExitThread();};
      stop.Start();
     }

     if(normal)c.timer.Tick+=delegate{if(request.WaitOne(0))c.ShowNotice(true);};
     if(manual)c.ShowNotice(false);
     Application.Run(c);
    }
   }
  }
  return 0;
 }
}

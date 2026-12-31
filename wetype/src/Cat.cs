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
 readonly SearchCheck search=new SearchCheck();
 bool updating;
 void ClearLayers(){
  left.Hide();right.Hide();belly.Hide();prev=Rectangle.Empty;
 }
 readonly Sprite left=new Sprite(),right=new Sprite(),belly=new Sprite();
 int pad=12;
 readonly NotifyIcon tray=new NotifyIcon();
 readonly Timer timer=new Timer();
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly Bitmap atlas=new Bitmap(typeof(Cat).Assembly.GetManifestResourceStream("sprites.png"));
 long demoUntil;
 bool paused;
 int last=-1;
 bool preview;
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
  
  
  if(x<screen.Left||x+w>screen.Right){
   if(!head){
    int th=(int)Math.Round(h*108.0/260);
    return a.Bottom+extra+th<=screen.Bottom?new Rectangle(a.Right-w,a.Bottom+extra,w,th):Rectangle.Empty;
   }
   x=head?a.Left:a.Right-w;
   y=a.Bottom+extra+h<=screen.Bottom?a.Bottom+extra:a.Top-h;
  }
  var box=new Rectangle(x,y,w,h);

  return box.Height>0&&screen.IntersectsWith(box)&&!box.IntersectsWith(a)?box:Rectangle.Empty;
 }
 void Draw(Rectangle a,int k){
  Rectangle screen=Screen.FromRectangle(a).WorkingArea;
  int extra=Math.Min((int)Math.Round(pad*a.Height/52.0),screen.Bottom-a.Bottom);
  if(extra<8||a.Top-screen.Top<5)extra=0;
  belly.Belly(extra==0&&!preview?Rectangle.Empty:a,extra,preview);
  var r=Place(a,screen,false,extra);
  var l=Place(a,screen,true,extra);
  left.PaintFrame(atlas,k,true,l,false,screen);
  right.PaintFrame(atlas,k,false,r,r.Top>=a.Bottom,screen);
 }
 void Step(object sender,EventArgs e){
  if(updating)return;
  updating=true;
  try{RefreshLayers();}finally{updating=false;}
 }
 void RefreshLayers(){
  long now=clock.ElapsedMilliseconds;
  Rectangle a=paused?Rectangle.Empty:host.Find(false);
  bool demo=!paused&&a.IsEmpty&&now<demoUntil;
  if(demo!=preview){preview=demo;last=-1;}
  if(demo){
   var s=Screen.FromPoint(Cursor.Position).WorkingArea;
   a=new Rectangle(s.Left+s.Width/2-285,s.Top+s.Height/2,571,41);
  }
  if(a.IsEmpty){
   if(!prev.IsEmpty)ClearLayers();
   if(!paused)search.Sample(now,a,left,right,belly);
   timer.Interval=paused?800:(host.Watching?40:15);return;
  }
  timer.Interval=15;
  int k=(int)(now*30/1000%72);
  Follow(search,now,a,k,demo);
 }
 void Follow(SearchCheck search,long now,Rectangle a,int k,bool demo){
  if(!prev.IsEmpty&&a.Location!=prev.Location)ClearLayers();
  if(!demo&&a!=search.source){
   Draw(a,k);prev=a;last=k;
  }
  if(!demo)search.Sample(now,a,left,right,belly);
  if(!demo&&a==search.source&&!search.blocked.IsEmpty){
   left.Hide();right.Hide();belly.Hide();prev=Rectangle.Empty;timer.Interval=90;return;
  }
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
  menu.Items.Add("查看跟随状态",null,delegate{MessageBox.Show(host.status+Environment.NewLine+search.panelStatus+Environment.NewLine+"最近一次搜索与候选栏同时显示"+Environment.NewLine+search.result,"星眠 · 微信输入法");});
  menu.Items.Add("退出星眠 · 微信输入法",null,delegate{ExitThread();});
  tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  tray.ContextMenuStrip=menu;tray.Text="星眠 0.7 · 微信输入法";tray.Visible=true;
  host.Changed=delegate{if(!paused)Step(null,EventArgs.Empty);};
  timer.Tick+=Step;timer.Interval=15;timer.Start();
 }
 protected override void Dispose(bool disposing){
  if(disposing){if(notice!=null)notice.Dispose();host.Changed=null;host.Stop();timer.Dispose();tray.Visible=false;tray.Dispose();left.Dispose();right.Dispose();belly.Dispose();atlas.Dispose();}
  base.Dispose(disposing);
 }
 [STAThread] static int Main(string[] args){
  Host.SetProcessDpiAwarenessContext(new IntPtr(-4));
  bool manual=args.Length==0;
  bool normal=manual||(args.Length==1&&args[0]=="--login");
  Application.EnableVisualStyles();
  using(var request=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,normal?@"Local\JiqiNoticeWeType":null))
  using(var one=new System.Threading.Mutex(false,normal?"Local\\JiqiCatWeType":"Local\\JiqiCatWeTypeCheck")){
   try{if(!one.WaitOne(0)){
    if(manual)request.Set();
    return normal?0:4;
   }}catch(System.Threading.AbandonedMutexException){}
   bool test=args.Length==1&&(args[0]=="--check"||args[0]=="--probe");
   using(var c=new Cat(test)){
    if(args.Length==1&&args[0]=="--probe"){
     var actual=c.host.Find(true);
     Console.WriteLine("WeType renderer candidate bounds: "+actual);
     c.host.Changed=delegate{};
     c.host.Find(false);
     Console.WriteLine("WeType event subscriptions: "+c.host.Watching);
     return actual.IsEmpty||!c.host.Watching?9:0;
    }
    if(normal){
     try{Login.Initialize();}catch(Exception ex){if(manual)MessageBox.Show(ex.Message,"无法设置登录启动");}
    }
    if(test){
     if(!Login.FirstRun(null,null)||Login.FirstRun(1,null)||Login.FirstRun(null,"existing"))return 19;
     var raw=new Rectangle(0,0,571,41);
     if(Host.Fit(raw,144,0)!=raw||!Host.Fit(raw,144,2).IsEmpty||!Host.Fit(new Rectangle(0,0,120,250),144,0).IsEmpty)return 3;
     using(var f=new Form{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(220,220,571,41)}){
      if(!c.host.Measure(f.Handle,false).IsEmpty)return 7;
      var watch=new Host();
      int events=0;
      watch.Changed=delegate{
       events++;
       var area=watch.Measure(f.Handle,false);
       if(area.IsEmpty)c.ClearLayers();else c.Follow(c.search,c.clock.ElapsedMilliseconds,area,1,false);
      };
      watch.Watch(f.Handle,Process.GetCurrentProcess().Id);
      if(!watch.Watching)return 20;
      f.Show();
      Application.DoEvents();
      if(events==0||!c.belly.Visible)return 21;
      f.Left+=30;
      Application.DoEvents();
      if(c.left.Right!=f.Left||c.right.Left!=f.Right)return 22;
      var delay=Stopwatch.StartNew();
      f.Hide();Application.DoEvents();
      if(c.left.Visible||c.right.Visible||c.belly.Visible)return 23;
      Console.WriteLine("Events: "+events+", hide through message pump: "+delay.Elapsed.TotalMilliseconds+" ms");
      watch.Stop();
      f.Show();
      foreach(int width in new[]{571,940,324}){
       f.Bounds=new Rectangle(220,220,width,41);
       var observed=c.host.Measure(f.Handle,false);
       if(observed!=f.Bounds)return 8;
       c.Draw(observed,0);
       if(c.left.Right!=observed.Left||c.right.Left!=observed.Right||c.belly.Width!=width)return 10;
      }
      f.Bounds=new Rectangle(100,100,980,450);
      var check=new SearchCheck(Process.GetCurrentProcess().Id);
      check.Sample(1,new Rectangle(220,220,324,41),c.left,c.right,c.belly);
      if(!check.result.Contains("装饰 3 层"))return 13;
      check.Sample(500,Rectangle.Empty,c.left,c.right,c.belly);
      if(!check.panelStatus.Contains("未定位")||!check.result.Contains("装饰 3 层"))return 14;

      var candidate=new Rectangle(220,220,324,41);
      c.Follow(check,750,candidate,0,false);
      f.TopMost=true;f.BringToFront();
      c.Follow(check,1000,candidate,1,false);
      c.Follow(check,1250,candidate,2,false);
      if(c.left.Visible||c.right.Visible||c.belly.Visible)return 17;
      if(check.blocked.IsEmpty)return 15;
      f.Hide();
      c.Follow(check,1600,candidate,3,false);
      if(!c.left.Visible||!c.right.Visible||!c.belly.Visible||c.left.Right!=candidate.Left||c.right.Left!=candidate.Right||c.belly.Top!=candidate.Top-5)return 18;
      if(!check.blocked.IsEmpty)return 16;
      if(!c.host.Measure(f.Handle,false).IsEmpty)return 11;
     }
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
     foreach(int y in new[]{s.Top,s.Bottom-62}){
      var row=new Rectangle(s.Left+180,y,857,62);
      c.Draw(row,12);
      foreach(var layer in new[]{c.left,c.right})
       if(!layer.Visible||!s.Contains(layer.Bounds)||layer.Bounds.IntersectsWith(row))return 12;
     }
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







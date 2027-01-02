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
 int avoidMode=0; // 0=自动（候选框随光标右移时猫头半透明），1=始终半透明，2=关闭（始终不透明）
 IntPtr caretFollowHwnd;
 bool updating;
 readonly NotifyIcon tray=new NotifyIcon();
 readonly Timer timer=new Timer();
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly Bitmap atlas=new Bitmap(typeof(Cat).Assembly.GetManifestResourceStream("sprites.png"));
 long demoUntil;
 bool paused;
 int last=-1;
 bool lastAvoid;
 Rectangle prev;

 void ClearLayers(){
  left.HideFast();right.HideFast();belly.HideFast();prev=Rectangle.Empty;
 }

 // 头部定位：始终保持饱满二头身比例并按颈部连接带中心（95.5/200）严格居中对齐肚皮；
 // 左贴边时旋转探头（优先底侧 270° 倒挂、无下空间时顶侧 90° 正立），绝不露直切口
 static Rectangle PlaceHead(Rectangle a,Rectangle screen,int extra,out int rot){
  rot=0;
  int topBorder=extra>0?5:0;
  int barTop=a.Top-topBorder;
  int barH=a.Height+extra+topBorder;
  double barMid=barTop+barH/2.0;

  int h=Math.Min(172,Math.Max(68,Math.Max(2*a.Height+extra,(int)Math.Round(barH*200.0/121.0))));
  int w=(int)Math.Round(h*162.0/200.0);
  int y=(int)Math.Round(barMid-h*95.5/200.0);
  int x=a.Left-w;

  // 左侧空间不足：优先旋转 270° 爪子紧贴底边倒挂探头；若底侧空间不足则旋转 90° 正立趴在顶边
  if(x<screen.Left){
   int tw=Math.Min(136,Math.Max(84,h));
   int th=(int)Math.Round(tw*162.0/200.0);
   int tx=Math.Max(screen.Left,Math.Min(a.Left+6,screen.Right-tw));
   if(a.Bottom+extra+th<=screen.Bottom){
    rot=270;
    return new Rectangle(tx,a.Bottom+extra,tw,th);
   }
   if(barTop-th>=screen.Top){
    rot=90;
    return new Rectangle(tx,barTop-th,tw,th);
   }
   return Rectangle.Empty;
  }

  var box=new Rectangle(x,y,w,h);
  return box.Height>0&&screen.IntersectsWith(box)&&!box.IntersectsWith(a)?box:Rectangle.Empty;
 }

 static Rectangle PlaceTail(Rectangle a,Rectangle screen,int extra){
  double scale=(a.Height+extra+(extra>0?5:0))/103.0;
  int w=(int)Math.Round(156*scale),h=(int)Math.Round(260*scale);
  int x=a.Right;
  int y=a.Top-(extra>0?5:0)-(int)Math.Round(h*49.0/260);
  if(x+w>screen.Right){
   int th=(int)Math.Round(h*108.0/260);
   return a.Bottom+extra+th<=screen.Bottom?new Rectangle(a.Right-w,a.Bottom+extra,w,th):Rectangle.Empty;
  }
  var box=new Rectangle(x,y,w,h);
  return box.Height>0&&screen.IntersectsWith(box)&&!box.IntersectsWith(a)?box:Rectangle.Empty;
 }

 void Draw(Rectangle a,int k,bool avoidTop){
  Rectangle screen=Screen.FromRectangle(a).WorkingArea;
  int extra=Math.Min((int)Math.Round(pad*a.Height/52.0),screen.Bottom-a.Bottom);
  if(extra<8||a.Top-screen.Top<5)extra=0;
  belly.Belly(extra==0?Rectangle.Empty:a,extra);
  int headRot;
  var l=PlaceHead(a,screen,extra,out headRot);
  var r=PlaceTail(a,screen,extra);
  // 仅当猫头可能盖住上方拼音（正常左侧或顶侧正立）且开启防挡透视时半透明（~45%），底侧倒挂时不挡上方文字保持不透明
  byte headAlpha=(byte)(avoidTop && headRot!=270 ? 115 : 255);
  left.PaintFrame(atlas,k,true,l,false,screen,headRot,headAlpha);
  right.PaintFrame(atlas,k,false,r,r.Top>=a.Bottom,screen,0,255);
  Sprite.CommitMoves(belly,left,right);
 }

 void Step(object sender,EventArgs e){
  if(updating)return;
  updating=true;
  try{RefreshLayers();}finally{updating=false;}
 }

 void RefreshLayers(){
  long now=clock.ElapsedMilliseconds;
  Rectangle a=paused?Rectangle.Empty:host.Find(false);
  bool demo=false;
  if(!paused&&a.IsEmpty&&now<demoUntil){
   demo=true;
   var s=Screen.FromPoint(Cursor.Position).WorkingArea;
   a=new Rectangle(s.Left+s.Width/2-220,s.Top+s.Height/2,440,54);
  }
  if(a.IsEmpty){
   if(!prev.IsEmpty)ClearLayers();
   timer.Interval=paused?800:(host.Watching?40:30);return;
  }
  IntPtr fg=demo?IntPtr.Zero:Host.ForegroundWindow();
  // 同一行输入中候选框明显随光标右移（微信 4.2.2 等），记住该窗口句柄为光标跟随型输入框
  if(!demo && fg!=IntPtr.Zero && !prev.IsEmpty && Math.Abs(a.Top-prev.Top)<=4 && a.Left-prev.Left>=6)
   caretFollowHwnd=fg;
  // 跨行或跨窗口大跳时先瞬间清屏再画新位置，杜绝旧坐标残影
  if(!prev.IsEmpty && (Math.Abs(a.X-prev.X)>48 || Math.Abs(a.Y-prev.Y)>12))
   ClearLayers();

  bool avoidTop=avoidMode==1||(avoidMode==0&&!demo&&fg!=IntPtr.Zero&&fg==caretFollowHwnd);
  timer.Interval=16;
  int k=(int)(now*30/1000%72);
  if(k!=last||prev!=a||avoidTop!=lastAvoid){Draw(a,k,avoidTop);prev=a;last=k;lastAvoid=avoidTop;}
 }

 Cat(bool test){
  if(test)return;
  avoidMode=Login.GetAvoidTopMode();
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
  var avoidMenu=new ToolStripMenuItem("防挡上方拼音");
  var avoidLabels=new[]{"自动（跟光标时半透明）","始终半透明","关闭（始终不透明）"};
  for(int i=0;i<avoidLabels.Length;i++){
   int mode=i;
   var entry=new ToolStripMenuItem(avoidLabels[i]);
   entry.Click+=delegate{avoidMode=mode;Login.SetAvoidTopMode(mode);last=-1;};
   avoidMenu.DropDownOpening+=delegate{entry.Checked=avoidMode==mode;};
   avoidMenu.DropDownItems.Add(entry);
  }
  menu.Items.Add(avoidMenu);
  var pause=menu.Items.Add("暂停",null,delegate{paused=!paused;demoUntil=0;});
  menu.Opening+=delegate{pause.Text=paused?"恢复":"暂停";};
  menu.Items.Add(start);
  menu.Opening+=delegate{RefreshLogin();};
  start.Click+=delegate{
   try{Login.Set(!Login.Enabled());start.Checked=Login.Enabled();}
   catch(Exception ex){MessageBox.Show(ex.Message,"无法更新登录选项");}
  };
  menu.Items.Add("查看最近窗口尺寸",null,delegate{
   MessageBox.Show(host.status+Environment.NewLine+"实时事件监听："+(host.Watching?"已开启":"轮询")
    +Environment.NewLine+"系统版本：Build "+Host.OsBuild+(Host.IsWin11?"（Win11）":"（Win10）"),"星眠 · 最近检测");
  });
  menu.Items.Add("退出星眠",null,delegate{ExitThread();});
  tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  tray.ContextMenuStrip=menu;tray.Text="星眠 0.13 · 微软拼音装饰";tray.Visible=true;
  host.Changed=delegate{if(!paused)Step(null,EventArgs.Empty);};
  host.Hidden=delegate{if(!paused&&demoUntil<=clock.ElapsedMilliseconds)ClearLayers();};
  timer.Tick+=Step;timer.Interval=30;timer.Start();
 }

 protected override void Dispose(bool disposing){
  if(disposing){if(notice!=null)notice.Dispose();host.Changed=null;host.Hidden=null;host.Stop();timer.Dispose();tray.Visible=false;tray.Dispose();left.Dispose();right.Dispose();belly.Dispose();atlas.Dispose();}
  base.Dispose(disposing);
 }

 [STAThread] static int Main(string[] args){
  Host.EnableDpiAwareness();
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
     // 1. Win11 现代候选窗（含 11/19px 阴影扣减）
     var raw11=new Rectangle(0,0,901,110);
     if(Host.FitModern(raw11,144,0x08200008,0,true)!=new Rectangle(16,29,869,52)
        ||!Host.FitModern(raw11,144,0x08200008,2,true).IsEmpty
        ||!Host.FitModern(raw11,144,0,0,true).IsEmpty)return 3;

     // 2. Win10 2004-22H2 紧凑现代候选窗（19045 实测 870x69 / 1059x69 @ 144 DPI，及短候选词 260x69）
     foreach(int w in new[]{260,870,1059}){
      var compact=new Rectangle(200,180,w,69);
      if(Host.FitModern(compact,144,0x08200008,0,false)!=compact
         ||!Host.FitModern(compact,144,0x08200008,2,false).IsEmpty
         ||!Host.FitModern(compact,144,0,0,false).IsEmpty)return 11;
     }

     // 3. Win10 1809-1909 / 兼容模式传统候选窗（Issue #5 实测 466x44 / 585x44 @ 96 DPI）
     foreach(int w in new[]{466,585}){
      var classic=new Rectangle(120,240,w,44);
      if(Host.FitClassic(classic,96,0x08080008,0)!=classic
         ||!Host.FitClassic(classic,96,0x08080008,2).IsEmpty
         ||!Host.FitClassic(classic,96,0,0).IsEmpty)return 12;
     }
     if(!Host.FitClassic(new Rectangle(120,240,140,240),96,0x08080008,0).IsEmpty)return 13;

     // 4. 头部严格按颈部居中对齐肚皮、左贴边旋转探头与右贴边垂尾校验
     Rectangle s=Screen.PrimaryScreen.WorkingArea;
     int rot;
     var mid=new Rectangle(s.Left+240,s.Top+180,440,52);
     var hMid=PlaceHead(mid,s,12,out rot);
     // 颈部中心 (95.5/200) 须精确落在肚皮中线 (barTop + barH/2) ±1.5px 内，且保持饱满大头（>=114px）
     double barMid=(mid.Top-5)+(52+12+5)/2.0;
     double neckMid=hMid.Top+hMid.Height*95.5/200.0;
     if(rot!=0||hMid.Height<114||hMid.Right!=mid.Left||Math.Abs(neckMid-barMid)>1.5||hMid.IntersectsWith(mid))return 2;

     // 左贴边：底侧 270° 倒挂 & 顶侧 90° 正立
     var topLeft=new Rectangle(s.Left+8,s.Top+12,440,52);
     var hLeftBot=PlaceHead(topLeft,s,0,out rot);
     if(rot!=270||hLeftBot.Top!=topLeft.Bottom||hLeftBot.IntersectsWith(topLeft)||!s.Contains(hLeftBot))return 16;

     var botLeft=new Rectangle(s.Left+8,s.Bottom-64,440,52);
     var hLeftTop=PlaceHead(botLeft,s,0,out rot);
     if(rot!=90||hLeftTop.Bottom!=botLeft.Top||hLeftTop.IntersectsWith(botLeft)||!s.Contains(hLeftTop))return 17;

     var edge=new Rectangle(s.Right-1137,s.Top+180,1120,54);
     var tail=PlaceTail(edge,s,18);
     if(tail.Top!=edge.Bottom+18||tail.Right!=edge.Right||tail.IntersectsWith(edge))return 5;

     // 5. 实测 WinEventHook 实时跟随、平移同步与瞬间隐藏（验证零残影）
     using(var f=new Form{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,TopMost=true,Bounds=new Rectangle(s.Left+240,s.Top+220,466,44)}){
      var watch=new Host();
      int events=0;
      watch.Changed=delegate{
       events++;
       if(f.Visible)c.Draw(f.Bounds,0,false);else c.ClearLayers();
      };
      watch.Hidden=delegate{events++;c.ClearLayers();};
      watch.Watch(f.Handle,Process.GetCurrentProcess().Id,true);
      if(!watch.Watching)return 20;
      f.Show();Application.DoEvents();
      if(events==0||!c.left.IsShown||!c.belly.IsShown)return 21;
      f.Left+=24;Application.DoEvents();
      if(c.left.Right!=f.Left||c.right.Left!=f.Right)return 22;
      var sw=Stopwatch.StartNew();
      f.Hide();Application.DoEvents();
      sw.Stop();
      if(c.left.IsShown||c.right.IsShown||c.belly.IsShown)return 23;
      Console.WriteLine("WinEventHook OK: events="+events+", hide="+sw.Elapsed.TotalMilliseconds.ToString("F2")+"ms");
      watch.Stop();
     }

     // 6. 实绘多场景与 72 帧压力测试
     c.Draw(topLeft,0,false);
     c.Draw(botLeft,12,false);
     c.Draw(edge,0,false);
     c.Draw(mid,18,true);
     c.Draw(new Rectangle(s.Left+240,s.Top+180,466,44),0,false);
     for(int k=0;k<72;k++)c.Draw(mid,k,false);
     c.ClearLayers();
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

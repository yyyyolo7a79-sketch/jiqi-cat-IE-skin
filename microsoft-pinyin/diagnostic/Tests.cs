using System;
using System.Drawing;
using System.Windows.Forms;
class Tests {
    static void Assert(bool v){if(!v)throw new Exception("test failed");}
    [STAThread]static void Main(){
        Application.EnableVisualStyles();
        const int flags=0x08000008;
        var r=new Rectangle(100,100,901,110);
        foreach(int dpi in new[]{96,120,144,192})
        foreach(int height in new[]{30,48,70,72,96,110,145,192,250})
        foreach(int flag in new[]{0,8,flags})
        foreach(int cloak in new[]{0,1}){
            r.Height=height;
            Assert(Probe.Rule("ApplicationFrameWindow",true,true,cloak,flag,r,dpi,true).StartsWith("通过")==!Host.Fit(r,dpi,flag,cloak).IsEmpty);
        }
        r.Height=110;
        Assert(Probe.Rule("Other",false,false,-1,flags,r,144,false).Contains("外壳进程"));
        Assert(Audit.Registration(null)=="未登记");
        Assert(!Audit.Registration("\"C:\\private\\StarCat.exe\" --login").Contains("private"));
        Assert(Audit.Registration("\"C:\\"+new string('x',250)+"\\StarCat.exe\" --login").Contains("260"));
        var scan=new Probe();
        var area=Screen.PrimaryScreen.WorkingArea;
        scan.Scan(area,true);scan.Scan(area,false);
        Assert(scan.samples==1 && !scan.Summary().Contains(Environment.UserName+"\\"));
        using(var f=new MainForm()){
            f.StartPosition=FormStartPosition.Manual;
            f.Location=new Point(-6000,-6000);
            f.Show();Application.DoEvents();f.Test();
            if(Environment.GetEnvironmentVariable("PROBE_UI_TEST")=="1"){
                using(var b=new Bitmap(f.Width,f.Height)){
                    f.DrawToBitmap(b,new Rectangle(Point.Empty,f.Size));
                    b.Save("probe-layout.png");
                }
            }
            f.Close();
        }
        Console.WriteLine("PASS 216 cases + startup + UI");
    }
}

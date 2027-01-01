using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

class InputBox:TextBox {
    public bool started, ended;
    protected override void WndProc(ref Message m){
        if(m.Msg==0x10D)started=true;
        if(m.Msg==0x10E&&started)ended=true;
        base.WndProc(ref m);
    }
}

class MainForm:Form {
    readonly InputBox input=new InputBox{Enabled=false,MaxLength=32,ShortcutsEnabled=false};
    readonly Button begin=new Button{Text="开始检测",AutoSize=true};
    readonly Button finish=new Button{Text="生成报告",AutoSize=true,Enabled=false};
    readonly Button save=new Button{Text="另存为 TXT",AutoSize=true,Enabled=false};
    readonly Label status=new Label{Text="请先切换到微软拼音中文模式。",AutoSize=true};
    readonly TextBox report=new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=Color.White};
    readonly ComboBox mode=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
    readonly Timer timer=new Timer{Interval=120};
    readonly Stopwatch watch=new Stopwatch();
    Probe probe;
    string environment;
    void Begin(){
        timer.Stop();
        input.Clear();input.Enabled=true;
        mode.Enabled=begin.Enabled=save.Enabled=false;
        finish.Enabled=true;
        report.Clear();
        ActiveControl=input;
        input.Focus();
        input.started=input.ended=false;
        probe=new Probe();
        int dpi;
        using(var g=input.CreateGraphics())dpi=(int)g.DpiX;
        var os=Environment.OSVersion.Version;
        string family=os.Major!=10?"Windows":os.Build>=22000?"Windows 11":"Windows 10";
        environment="星眠 · 微软拼音诊断 1.0  /  对照正式版 0.12\r\n"+family+" / "+
          Environment.OSVersion.Version+" / "+(Environment.Is64BitOperatingSystem?"64":"32")+" 位 / 测试框 DPI "+dpi+
          " / "+mode.Text+"\r\n"+Audit.Startup();
        if(input.Focused)probe.Scan(input.RectangleToScreen(input.ClientRectangle),true);
        watch.Restart();
        status.Text="请在上方输入 jiqi，保持候选栏 3 秒，按 Esc 后点「生成报告」。";
        timer.Start();
    }
    void Tick(){
        if(watch.Elapsed.TotalSeconds>=15){Finish();return;}
        if(input.Focused)probe.Scan(input.RectangleToScreen(input.ClientRectangle),false);
        status.Text="还剩 "+(15-(int)watch.Elapsed.TotalSeconds)+" 秒  ·  "+
           (!input.Focused?"请点回测试框":input.started?"已收到组词消息，停留 3 秒后按 Esc，再点「生成报告」。":"输入 jiqi，保持候选栏 3 秒后按 Esc。");
    }
    void Finish(){
        timer.Stop();
        report.Text=environment+"\r\n组词开始 "+input.started+" / 结束 "+input.ended+
           "\r\n"+probe.Summary()+"\r\n窗口变化仅为线索。请另附是否看到候选栏及星眠动画。";
        begin.Enabled=true;
        begin.Focus();
        report.Select(0,0);
        input.Enabled=finish.Enabled=false;
        input.Clear();
        mode.Enabled=begin.Enabled=save.Enabled=true;
        status.Text=probe.samples==0?"没有采到样本，请重试并保持测试框焦点。":"检测结束。核对后可保存或复制，关闭窗口即可退出。";
        begin.Text="重新检测";
    }
    void Save(){
        using(var dlg=new SaveFileDialog{Filter="文本文件|*.txt",FileName="PinyinProbe.txt",OverwritePrompt=true}){
            if(dlg.ShowDialog()!=DialogResult.OK)return;
            try{File.WriteAllText(dlg.FileName,report.Text,new UTF8Encoding(true));status.Text="报告已保存。请只分享你核对过的内容。";}
            catch(Exception){status.Text="无法保存，请换一个可写目录，或选中报告按 Ctrl+C。";}
        }
    }
    public MainForm(){
        Text="星眠  ·  微软拼音兼容性检测  1.0";
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition=FormStartPosition.CenterScreen;
        AutoScaleMode=AutoScaleMode.None;
        Font=new Font("Microsoft YaHei UI",10);
        BackColor=Color.FromArgb(248,246,255);
        ForeColor=Color.FromArgb(60,45,84);
        int u=Font.Height;
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        ClientSize=new Size(Math.Min(36*u,area.Width-32),Math.Min(24*u,area.Height-80));
        var rows=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=7,Padding=new Padding(u),AutoScroll=true};
        Controls.Add(rows);
        mode.Items.AddRange(new object[]{"版本不确定","新版微软拼音","以前版本的微软拼音"});
        mode.SelectedIndex=0;
        mode.Width=10*u;
        var bar=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Top};
        bar.Controls.AddRange(new Control[]{mode,begin,finish,save});
        begin.BackColor=Color.FromArgb(92,64,151);begin.ForeColor=Color.White;
        input.Font=new Font(Font.FontFamily,14);
        report.Dock=DockStyle.Fill;
        input.Dock=DockStyle.Top;
        var title=new Label{Text="输入 jiqi，观察候选栏",Font=new Font(Font.FontFamily,15,FontStyle.Bold),AutoSize=true};
        var tip=new Label{Text="仅在测试框聚焦时采样窗口信息，最长 15 秒。报告含系统版本、窗口特征及星眠启动状态。不会记录输入内容、截屏或自动上传。",AutoSize=true};
        var note=new Label{Text="本地报告  ·  仅供排查，检测工具不会显示猫条或开启自启。",AutoSize=true};
        int i=0;
        foreach(Control item in new Control[]{title,tip,bar,input,status,note,report}){
            item.Margin=new Padding(0,0,0,u/3);
            rows.RowStyles.Add(i==6?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.AutoSize));
            rows.Controls.Add(item,0,i++);
        }
        rows.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));

        rows.AutoScrollMinSize=new Size(0,u*19);
        begin.Click+=delegate{Begin();};
        finish.Click+=delegate{Finish();};
        save.Click+=delegate{Save();};
        timer.Tick+=delegate{Tick();};
        FormClosed+=delegate{timer.Dispose();};
    }
    internal void Test(){
        Begin();input.Text="DO_NOT_EXPORT";Tick();
        probe.Scan(input.RectangleToScreen(input.ClientRectangle),false);
        Finish();
        if(timer.Enabled||!save.Enabled||report.Text.Contains("DO_NOT_EXPORT")||report.Height<Font.Height*2)throw new Exception("report");
        Console.WriteLine(report.Text.Split('\r')[1]+" / "+ClientSize+" / "+report.Bounds);
        Begin();probe.Scan(input.RectangleToScreen(input.ClientRectangle),false);Finish();
    }
    [STAThread]static void Main(){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}

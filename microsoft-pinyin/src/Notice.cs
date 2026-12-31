using System;
using System.Windows.Forms;
using System.Drawing;
sealed class Notice:Form {
 readonly ToolStripMenuItem source;
 readonly Label title=new Label();
 readonly CheckBox login=new CheckBox();
 const string App="微软拼音 · 星眠";
 public void MarkRunning(){title.Text=App+"已在运行";}
 void Sync(object sender,EventArgs args){
  login.Enabled=source.Enabled;
  login.CheckState=!source.Enabled?CheckState.Indeterminate:source.Checked?CheckState.Checked:CheckState.Unchecked;
 }
 public Notice(bool already,ToolStripMenuItem start){
  source=start;
  Text="星眠 0.12";
  FormBorderStyle=FormBorderStyle.FixedDialog;
  ShowInTaskbar=false;TopMost=false;MinimizeBox=MaximizeBox=false;
  StartPosition=FormStartPosition.CenterScreen;
  AutoScaleMode=AutoScaleMode.None;
  AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;
  BackColor=Color.FromArgb(249,246,255);
  int unit;
  using(var g=CreateGraphics())unit=(int)Math.Round(g.DpiX/24f);
  var rows=new TableLayoutPanel{AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,
   ColumnCount=1,RowCount=4,Padding=new Padding(5*unit,4*unit,5*unit,4*unit),Margin=Padding.Empty};
  Controls.Add(rows);
  Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  title.Text=App+(already?"已在运行":"已启动");
  title.Font=new Font("Microsoft YaHei UI",12,FontStyle.Bold);
  title.ForeColor=Color.FromArgb(80,49,129);
  login.Text="登录时自动启动";
  login.AutoCheck=false;
  login.Click+=delegate{source.PerformClick();Sync(null,null);};
  source.CheckedChanged+=Sync;
  source.EnabledChanged+=Sync;
  Sync(null,null);
  var hint=new Label{Text="关闭此窗口后，星眠会继续在托盘运行。"};
  var done=new Button{Text="关闭",Anchor=AnchorStyles.Right,DialogResult=DialogResult.Cancel,
   Padding=new Padding(3*unit,unit,3*unit,unit),BackColor=Color.FromArgb(92,64,151),
   ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
  done.FlatAppearance.BorderSize=0;
  done.Click+=delegate{Close();};
  CancelButton=done;
  var items=new Control[]{title,login,hint,done};
  for(int i=0;i<items.Length;i++){
   var item=items[i];
   item.AutoSize=true;
   if(i>0)item.Font=new Font("Microsoft YaHei UI",10);
   if(i==1||i==2)item.ForeColor=Color.FromArgb(84,71,107);
   item.Margin=new Padding(0,i==0?0:2*unit,0,0);
   rows.RowStyles.Add(new RowStyle(SizeType.AutoSize));
   rows.Controls.Add(item,0,i);
  }
 }
 protected override void Dispose(bool disposing){
  if(disposing && source!=null){source.CheckedChanged-=Sync;source.EnabledChanged-=Sync;}
  base.Dispose(disposing);
 }
}

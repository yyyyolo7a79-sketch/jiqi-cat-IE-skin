using System;
using System.Windows.Forms;
using Microsoft.Win32;
static class Login {
 const string Path=@"Software\Microsoft\Windows\CurrentVersion\Run";
 const string Name="JiqiStarCatPinyin";
 const string Pref=@"Software\JiqiStarCat\Pinyin";
 static string Legacy {get{return "\""+Application.ExecutablePath+"\"";}}
 static bool Matches(RegistryKey key){
  return key!=null && string.Equals(key.GetValue(Name) as string,Command,StringComparison.OrdinalIgnoreCase);
 }
 public static bool Enabled(){
  using(var key=Registry.CurrentUser.OpenSubKey(Path))return Matches(key);
 }
 static string Command {get{return Legacy+" --login";}}
 public static bool FirstRun(object marker,object command){return marker==null&&command==null;}
 public static void Initialize(){
  using(var pref=Registry.CurrentUser.CreateSubKey(Pref)){
   var marker=pref.GetValue("LoginConfigured");
   using(var run=Registry.CurrentUser.OpenSubKey(Path)){
    object previous=run==null?null:run.GetValue(Name);
    string cmd=previous as string ?? "";
    if(FirstRun(marker,previous) || string.Equals(cmd,Legacy,StringComparison.OrdinalIgnoreCase) ||
       string.Equals(cmd.Trim('"'),System.IO.Path.Combine(Application.StartupPath,"StarCat09.exe"),StringComparison.OrdinalIgnoreCase))
     Set(true);
    else if(marker==null)pref.SetValue("LoginConfigured",1,RegistryValueKind.DWord);
   }
  }
 }
 public static void Set(bool enable){
  using(var pref=Registry.CurrentUser.CreateSubKey(Pref))
  using(var key=Registry.CurrentUser.CreateSubKey(Path)){
   if(enable)key.SetValue(Name,Command,RegistryValueKind.String);
   else if(Matches(key))key.DeleteValue(Name,false);
   pref.SetValue("LoginConfigured",1,RegistryValueKind.DWord);
  }
 }
 // 0=自动（微信等光标跟随输入框），1=始终防挡上方拼音，2=关闭（经典居中）
 public static int GetAvoidTopMode(){
  try{
   using(var pref=Registry.CurrentUser.OpenSubKey(Pref)){
    object v=pref==null?null:pref.GetValue("AvoidTopMode");
    if(v is int){int n=(int)v;if(n>=0&&n<=2)return n;}
   }
  }catch{}
  return 0;
 }
 public static void SetAvoidTopMode(int mode){
  try{
   using(var pref=Registry.CurrentUser.CreateSubKey(Pref))
    pref.SetValue("AvoidTopMode",mode,RegistryValueKind.DWord);
  }catch{}
 }
}

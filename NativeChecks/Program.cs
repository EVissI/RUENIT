using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.Generic;
using static DesktopApi;
using A=System.Windows.Automation.AutomationElement;

class Checks {
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(nint w);
 [DllImport("user32.dll")]static extern bool ShowWindow(nint w,int cmd);
 [DllImport("user32.dll")]static extern nint FindWindowEx(nint root,nint after,string cls,string title);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(nint w);
 static readonly string root=AppContext.BaseDirectory;
 static void Log(string text){Console.WriteLine(text);File.AppendAllText("result.txt",text+"\n");}
 static DesktopAccess access;
 static Window owner;
 static int failed;
 static IEnumerable<nint> Windows(string cls){
  nint w=0;
  while((w=FindWindowEx(0,w,cls,null))!=0)if(IsWindowVisible(w))yield return w;
 }
 static A Target(nint w,int app){
  var e=A.FromHandle(w);
  if(app==Chrome&&!e.Current.Name.Contains("RUENIT QA"))return null;
  var rootRect=e.Current.BoundingRectangle;
  var filter=new OrCondition(new PropertyCondition(A.ControlTypeProperty,ControlType.Document),new PropertyCondition(A.ControlTypeProperty,ControlType.Edit));
  foreach(A i in e.FindAll(TreeScope.Descendants,filter)){
   var s=i.Current;
   if(s.IsPassword||s.IsOffscreen)continue;
   if(app==Chrome&&(s.BoundingRectangle.Height<80||s.ClassName!=""))continue;
   Log($"role {s.ControlType.ProgrammaticName} {s.ClassName} framework={s.FrameworkId}");
   if(DeskField.Recognized(app,s.ControlType,s.FrameworkId,s.ClassName,s.BoundingRectangle,rootRect))return i;
  }
  return null;
 }
 static void Check(bool condition,string label){
  Log(label+(condition?" PASS":" FAIL"));
  if(!condition)failed++;
 }
 static async Task Test(int app){
  string cls=app==Notepad?"Notepad":"Chrome_WidgetWin_1";
  var old=Windows(cls).ToHashSet();
  Log("start "+cls);
  var temp=Path.Combine(Environment.CurrentDirectory,Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(temp);
  var file=Path.Combine(temp,"RUENIT-QA.txt");
  File.WriteAllText(file,"");
  var browser=Path.Combine(Environment.CurrentDirectory,@"Chrome\chrome.exe");
  using Process proc=app==Notepad?Process.Start("notepad.exe","\""+file+"\""):
   Process.Start(browser,$"--user-data-dir=\"{temp}\" --no-first-run --disable-sync --no-default-browser-check --disable-background-networking --new-window \"{new Uri(Path.Combine(root,"try.html")).AbsoluteUri}\"");
  nint w=0;
  for(int k=0;k<100&&w==0;k++){
   w=Windows(cls).FirstOrDefault(h=>!old.Contains(h));
   if(w==0)await Task.Delay(150);
  }
  if(w==0){Check(false,"window");return;}
  GetWindowThreadProcessId(w,out int pid);
  await Task.Delay(app==Chrome?4200:2200);
  var a=A.FromHandle(w);
  Log($"identified {Identify(w,pid)}");
  if(Identify(w,pid)!=app||!a.Current.Name.Contains(app==Chrome?"RUENIT QA":"RUENIT-QA")){Check(false,"window identity");return;}
  try{
   SetForegroundWindow(w);await Task.Delay(540);
   if(w!=GetForegroundWindow()){ShowWindow(w,6);await Task.Delay(370);ShowWindow(w,9);await Task.Delay(750);}
   A field=null;
   for(int k=0;k<5&&field==null;k++){field=await Task.Run(()=>Target(w,app));if(field==null)await Task.Delay(700);}
   if(field==null){Check(false,"field");return;}
   await Task.Run(()=>field.SetFocus());await Task.Delay(470);
   var f=await Task.Run(()=>DeskField.Capture(w,pid,app));
   Log("focus="+(w==GetForegroundWindow())+" match="+Automation.Compare(A.FocusedElement,field));
   bool Same()=>f!=null&&f.Active()&&Automation.Compare(field,A.FocusedElement)&&!field.Current.IsPassword;
   string Value()=>DeskField.Normal(((TextPattern)field.GetCurrentPattern(TextPattern.Pattern)).DocumentRange.GetText(48)).Trim('\r','\n','\u200b','\uFEFF','\ufffc');
   if(!Same()||Value()!=""){Check(false,"blank field");return;}
   access.Configure(app);
   for(int i=0;i<60&&access.Current!=app;i++)await Task.Delay(60);
   if(access.Current!=app){Check(false,"not ready");return;}
   int keys=access.Keys,undos=access.Undos;
   bool audio=false,pet=false;
   string value="";
   async Task Type(string text){
    foreach(char c in text){
     if(!Same()||Value()!=value||!Insert(c.ToString(),Same))throw new Exception("interrupted");
     value+=c;
     for(int k=0;k<10;k++){await Task.Delay(20);audio|=Feedback.Voices>0;pet|=access.Showing;}
     if(app==Chrome){
      var probe=await Task.Run(()=>DeskField.Capture(w,pid,app));
      Log($"event {value.Length} L={probe?.Left.Length} R={probe?.Right.Length} seen={access.Keys-keys}");
     }
    }
   }
   await Type("ghbdtn ");
   for(int k=0;k<45&&!access.UndoRegistered;k++)await Task.Delay(50);
   await Task.Delay(280);
   Check(Same()&&Value()=="привет ","correction");
   Check(access.Keys-keys==7,"seven events");
   Check(audio,"mixer");Check(pet,"bunny");
   if(access.UndoRegistered&&Same())PostMessage(new WindowInteropHelper(owner).Handle,0x312,13461,0);
   await Task.Delay(750);
   Check(Same()&&Value()==value&&access.Undos>undos,"undo");
   access.Configure(0);
   Check(!access.Showing&&access.Current==0&&!access.UndoRegistered,"revoked");
   if(app==Chrome){
    var edits=a.FindAll(TreeScope.Descendants,new PropertyCondition(A.ControlTypeProperty,ControlType.Edit));
    A pw=edits.Cast<A>().First(x=>x.Current.IsPassword);
    await Task.Run(()=>pw.SetFocus());await Task.Delay(400);
    access.Configure(app);await Task.Delay(850);
    Check(Automation.Compare(A.FocusedElement,pw)&&!access.Showing&&access.Current==0&&Feedback.Voices==0,"password blocked");
   }
  }finally{access.Configure(0);if(app==Chrome)PostMessage(w,16,0,0);}
 }
 [STAThread]static int Main(string[] args){
  if(!Store.Standard||!Environment.UserName.StartsWith("KitTester",StringComparison.Ordinal)||System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())return 9;
  var ui=new Application();
  Store.Scope=Guid.NewGuid().ToString("N");Store.P=new Profile{Sound=1,ExternalSound=true};
  owner=new Window{Width=280,Height=88,Title="RUENIT QA",Content="Проверка полей RUENIT"};
  owner.Loaded+=async (s,e)=>{
   access=new DesktopAccess(owner);access.Diagnostic=Log;
   foreach(int app in new[]{Notepad,Chrome}){
    try{await Test(app);}
    catch(Exception ex){Log(ex.GetType().Name);failed++;}
   }
   access.Dispose();Feedback.Stop();Log($"failures={failed}");ui.Shutdown();
  };
  ui.Run(owner);return failed;
 }
}

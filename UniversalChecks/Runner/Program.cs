using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using A=System.Windows.Automation.AutomationElement;
using static DesktopApi;

internal static class Check {
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(nint w);
 [DllImport("user32.dll")]static extern bool ShowWindow(nint w,int n);
 [StructLayout(LayoutKind.Explicit,Size=40)]struct Input{
  [FieldOffset(0)]public uint type;
  [FieldOffset(8)]public ushort code;
  [FieldOffset(12)]public uint flags;
 }
 [DllImport("user32.dll")]static extern uint SendInput(uint count,Input[] input,int size);
 static int failed;
 static Window owner;
 static void Assert(bool ok,string action){
  Console.WriteLine(action+(ok?" PASS":" FAIL"));
  if(!ok)throw new InvalidOperationException(action);
 }
 static async Task<bool> Wait(Func<bool> ready,int count=60){
  for(int k=0;k<count;k++){if(ready())return true;await Task.Delay(45);}
  return ready();
 }
 static async Task Test(string file,string mode){
  Console.WriteLine(mode);
  var token=Guid.NewGuid().ToString("N");
  using var p=Process.Start(new ProcessStartInfo(file,mode+" "+token){UseShellExecute=false});
  try{
   if(!await Wait(()=>{p.Refresh();return p.MainWindowHandle!=0;}))throw new Exception("fixture window");
   nint w=p.MainWindowHandle;
   var top=A.FromHandle(w);
   if(top.Current.ProcessId!=p.Id||top.Current.Name!="RUENIT QA "+token)throw new Exception("fixture identity");
   SetForegroundWindow(w);await Task.Delay(330);
   if(w!=GetForegroundWindow()){ShowWindow(w,6);await Task.Delay(200);ShowWindow(w,9);await Task.Delay(320);}
   A Find(string name){
    var match=name=="rich"?new PropertyCondition(A.ControlTypeProperty,ControlType.Document):
     new PropertyCondition(A.NameProperty,name);
    var field=top.FindFirst(TreeScope.Descendants,match);
    if(field==null||field.Current.ProcessId!=p.Id)throw new Exception("missing "+name);
    return field;
   }
   async Task Focus(A field){
    await Task.Run(()=>field.SetFocus());
    if(!await Wait(()=>w==GetForegroundWindow()&&Automation.Compare(field,A.FocusedElement)))throw new Exception("focus");
   }
   using var access=new DesktopAccess(owner,p.Id);
   access.Diagnostic=x=>Console.WriteLine("  "+x);
   var plain=Find("plain");
   await Focus(plain);
   Store.P=new Profile{Sound=1,ExternalSound=true};
   void Apply()=>access.Configure(DesktopAccess.Permissions(Store.P));
   Apply();await Task.Delay(380);
   Assert(Identify(w,p.Id)==0&&access.Current==0&&!access.Showing,"off by default");
   Store.P.UniversalEditors=true;
   Store.P.EditorExclusions=new[]{Path.GetFileName(file).ToUpperInvariant()};Apply();await Task.Delay(450);
   Assert(Identify(w,p.Id,Store.P.EditorExclusions)==0&&access.Current==0&&!access.Showing,"excluded");
   Store.P.EditorExclusions=Array.Empty<string>();Apply();
   Assert(Identify(w,p.Id,Store.P.EditorExclusions)==Universal,"host");
   async Task CheckField(string name,string input,string result,bool tab,bool back){
    var field=Find(name);
    await Focus(field);
    bool Same()=>GetForegroundWindow()==w&&field.Current.ProcessId==p.Id&&field.Current.HasKeyboardFocus&&
      !field.Current.IsPassword&&Automation.Compare(field,A.FocusedElement);
    string Value()=>DeskField.Normal(((TextPattern)field.GetCurrentPattern(TextPattern.Pattern)).DocumentRange.GetText(48)).TrimEnd('\r','\n');
    if(!Same()||Value()!="")throw new Exception("not empty");
    bool ready=await Wait(()=>access.Current==Universal&&access.Showing);
    Assert(ready,name+" ready");
    await Task.Delay(270);
    int keys=access.Keys,undos=access.Undos;
    bool heard=false;
    string typed="";
    foreach(char c in input){
     if(!Same()||Value()!=typed||!Insert(c.ToString(),Same))throw new Exception("stopped "+name+" "+typed.Length);
     typed+=c;
     for(int k=0;k<11;k++){await Task.Delay(13);heard|=Feedback.Voices>0;}
    }
    void Key(ushort vk,string expected){
     if(!Same()||!Ready()||Value()!=expected)throw new Exception("key precondition");
     if(SendInput(2,new[]{new Input{type=1,code=vk},new Input{type=1,code=vk,flags=2}},40)!=2)throw new Exception("key dispatch");
    }
    if(tab){
     Assert(await Wait(()=>access.HintRegistered),name+" hint");
     Key(9,input);
    }
    Assert(await Wait(()=>Same()&&Value()==result&&access.UndoRegistered),name+" correction");
    Assert(heard&&access.Showing&&access.Keys==keys+input.Length,name+" events, bunny and mixer");
    await Task.Delay(230);
    Key(back?(ushort)8:(ushort)119,result);
    Assert(await Wait(()=>Same()&&Value()==(back?input[..^1]:input)&&access.Undos>undos),name+(back?" Backspace":" F8"));
    await Task.Delay(260);
   }
   await CheckField("plain","ghbdtn ","привет ",false,true);
   await CheckField("multi","tht ","that ",true,true);
   await CheckField("rich","пишу сообение ","пишу сообщение ",false,false);
   await Focus(plain);
   await Task.Delay(350);
   if(w!=GetForegroundWindow()||!Automation.Compare(plain,A.FocusedElement))throw new Exception("selection focus");
   var pattern=(TextPattern)plain.GetCurrentPattern(TextPattern.Pattern);
   pattern.DocumentRange.Select();await Task.Delay(480);
   Assert(access.Current==0&&!access.Showing&&!access.HintRegistered&&!access.UndoRegistered,"selection blocked");
   var tail=pattern.DocumentRange;
   tail.MoveEndpointByRange(System.Windows.Automation.Text.TextPatternRangeEndpoint.Start,tail,System.Windows.Automation.Text.TextPatternRangeEndpoint.End);
   tail.Select();
   var blocked=mode=="forms"?new[]{"password","customPassword","locked","button"}:new[]{"password","locked","button"};
   foreach(string name in blocked){
    var field=Find(name);await Focus(field);await Task.Delay(450);
    Assert(access.Current==0&&!access.Showing&&!access.HintRegistered&&!access.UndoRegistered&&Feedback.Voices==0,name+" blocked");
   }
   await Focus(plain);
   Assert(await Wait(()=>access.Current==Universal&&access.Showing),"return");
   Store.P.EditorExclusions=new[]{Path.GetFileName(file)};Apply();await Task.Delay(400);
   Assert(access.Current==0&&!access.Showing,"live exclusion");
   Store.P.EditorExclusions=Array.Empty<string>();Apply();
   Assert(await Wait(()=>access.Current==Universal&&access.Showing),"restored");
   Store.P.Pause=true;await Task.Delay(420);
   Assert(access.Current==0&&!access.Showing,"pause");
   Store.P.Pause=false;Store.P.UniversalEditors=false;Apply();await Task.Delay(350);
   Assert(access.Current==0&&!access.Showing,"revoked");
  }finally{
   if(!p.HasExited){p.CloseMainWindow();if(!p.WaitForExit(1700))p.Kill();}
  }
 }
 [STAThread]static int Main(string[] args){
  if(args.Length!=1||!Store.Standard)return 9;
  var file=Path.GetFullPath(args[0]);
  if(Path.GetFileName(file)!="Fields.exe"||!File.Exists(file))return 8;
  Store.Scope=Guid.NewGuid().ToString("N");
  var ui=new Application();var prev=GetForegroundWindow();
  owner=new Window{Width=285,Height=88,ShowActivated=false,Title="RUENIT QA",Content="Проверка полей WinForms и WPF"};
  owner.Loaded+=async (s,e)=>{
   foreach(string mode in new[]{"forms","wpf"}){
    try{await Test(file,mode);}
    catch(Exception ex){Console.WriteLine("failed "+ex.GetType().Name+" "+ex.Message);failed++;}
   }
   Console.WriteLine("failures="+failed+" peak="+Process.GetCurrentProcess().PeakWorkingSet64);
   Feedback.Stop();owner.Close();if(prev!=0)SetForegroundWindow(prev);ui.Shutdown();
  };
  ui.Run(owner);return failed;
 }
}

using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Input;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Reflection;
using F=System.Windows.Forms;
class MotionTest {
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern nint SendMessage(nint hwnd,uint message,nuint key,nint data);
 static readonly string log="artifacts/real0211/external.txt";
 static void Log(string s){Console.WriteLine(s);File.AppendAllText(log,s+"\n");}
 [STAThread] static int Main(string[] args){
  if(Environment.UserName!="KitTester"||!Store.Standard||System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())return 9;
  if(args.Length==2&&Guid.TryParseExact(args[1],"N",out var id)){
   int i=0;
   string text="";bool valid=true;
   void Act(Action<string> set,Action close){
    i++;
    if(i>95&&i<=175){text+="abвг"[i%4];set(text);}
    if(i>201&&i<=281){text=text[..^1];set(text);}
    if(i>330)close();
   }
   if(args[0]=="forms"){
    var box=new F.TextBox{Width=610,Left=20,Top=30};
    using var win=new F.Form{Text="RUENIT QA "+id,Width=680,Height=230};
    win.Controls.Add(box);
    using var t=new F.Timer{Interval=18};
    t.Tick+=(s,e)=>Act(x=>{
     SendMessage(box.Handle,0x102,x.Length>box.TextLength?x[^1]:(char)8,1);
     valid&=box.Text==x;
    },win.Close);
    win.Shown+=(s,e)=>{win.Activate();box.Focus();t.Start();};
    F.Application.Run(win);
   }else{
    var app=new Application();
    var box=new TextBox{Margin=new Thickness(25),Height=34};
    var win=new Window{Title="RUENIT QA "+id,Width=680,Height=230,Content=box};
    var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(18)};
    t.Tick+=(s,e)=>Act(x=>{
     if(x.Length>box.Text.Length)TextCompositionManager.StartComposition(new TextComposition(InputManager.Current,box,x[^1].ToString()));
     else System.Windows.Documents.EditingCommands.Backspace.Execute(null,box);
     valid&=box.Text==x;
    },win.Close);
    win.Loaded+=(s,e)=>{win.Activate();box.Focus();t.Start();};
    app.Run(win);
   }
   return valid&&text==""&&i>330?0:3;
  }
  if(args.Length!=0)return 9;
  Store.Scope=Guid.NewGuid().ToString("N");Store.P=new Profile{UniversalEditors=true};
  var ui=new Application();
  var owner=new Window{Width=280,Height=108,Title="RUENIT QA",ShowActivated=false};
  int fail=0;
  Directory.CreateDirectory("artifacts/real0211");
  File.WriteAllText(log,"");
  owner.Loaded+=async (s,e)=>{
   try{
    using var walker=new DeskLife();
    foreach(string mode in new[]{"forms","wpf"}){
     var info=new ProcessStartInfo(Environment.ProcessPath){UseShellExecute=false};
     if(Path.GetFileNameWithoutExtension(Environment.ProcessPath).Equals("dotnet",StringComparison.OrdinalIgnoreCase))info.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
     info.ArgumentList.Add(mode);info.ArgumentList.Add(Guid.NewGuid().ToString("N"));
     using var p=Process.Start(info);
     using var access=new DesktopAccess(owner,p.Id);
     access.Configure(DesktopAccess.Permissions(Store.P));
     int own=0;
     int active=0,shown=0,first=0,last=0,forward=0,back=0;
     double prev=-1,gap=0;
     var clock=Stopwatch.StartNew();
     var when=clock.Elapsed.TotalMilliseconds;
     while(!p.HasExited&&clock.Elapsed.TotalSeconds<22){
      await Task.Delay(13);
      var win=DesktopApi.GetForegroundWindow();
      if(win!=0){
       DesktopApi.GetWindowThreadProcessId(win,out int pid);
       if(pid==p.Id)own++;
      }
      if(access.Current>0)active++;
      if(!walker.Attached)continue;
      var pet=ui.Windows.OfType<Window>().Select(w=>w.Content).OfType<Bunny>().FirstOrDefault();
      if(pet==null||!DeskLife.InField(pet))continue;
      double pos=pet.LandingPoint()?.X??double.NaN;
      if(!double.IsFinite(pos))continue;
      if(shown++==0)first=pet.Draws;
      if(prev>=0){if(pos>prev)forward++;if(pos<prev)back++;}
      if(last!=pet.Draws){
       double t=clock.Elapsed.TotalMilliseconds;
       if(last>0&&prev!=pos)gap=Math.Max(gap,t-when);
       when=t;
      }
      last=pet.Draws;prev=pos;
     }
     await Task.Delay(300);
     bool ok=p.HasExited&&p.ExitCode==0&&last-first>50&&forward>=4&&back>=4&&walker.Visible;
     Log($"{mode} input={p.HasExited&&p.ExitCode==0} own={own} ready={active} attached={shown} events={access.Keys} paints={last-first} forward={forward} back={back} maxGapWhenMovingMs={gap:F1} returned={walker.Visible} ok={ok}");
     if(!ok)fail++;
    }
   }catch(Exception ex){Log(ex.GetType().Name);fail++;}
   finally{ui.Shutdown();}
  };
  ui.Run(owner);
  return fail;
 }
}

using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Interop;

partial class Journey {
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SendMessageW")]
 static extern nint SpriteMessage(nint w,int msg,nint wp,nint lp);
 [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]
 static extern nint SpriteStyle(nint w,int index);
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern nint WindowFromPoint(System.Drawing.Point point);
 static void LifeCheck(int interval){
  var box=Field();box.Focus();Pump();
  var pet=Find<Bunny>(home).Single();
  void Wait(double ms){
   var frame=new DispatcherFrame();
   var done=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
   done.Tick+=(s,e)=>{done.Stop();frame.Continue=false;};
   done.Start();Dispatcher.PushFrame(frame);
  }
  Check(DesktopAccess.RemovedBatch("abcd","a")&&DesktopAccess.RemovedBatch("abcd","")&&
        DesktopAccess.RemovedBatch(new string('x',94)+"yz","bb"+new string('x',94))&&
        !DesktopAccess.RemovedBatch("abcd","abc")&&!DesktopAccess.RemovedBatch("abcd","bc"),"batch erase animation only");
  var rect=new Rect(-1840,110,1710,900);
  var e=new Excursion(new Point(-910,930),43);
  var visited=new System.Collections.Generic.HashSet<Pastime>();
  for(int n=0;n<18000;n++){
   e.Step(rect,.016);visited.Add(e.Act);
   if(!rect.Contains(e.Feet))throw new Exception("edge");
  }
  e.Rest(Pastime.Nap,58);
  e.Step(rect,.23);
  Check(visited.Count==7,"patrol, snack, groom, butterfly, book, nap and rests");
  e.Fly(new Point(-1300,200),true);
  for(int n=0;n<34;n++)e.Step(rect,.016);
  Check(e.Arrived&&(e.Feet-e.To).Length<1,"summon lands on screen target");
  e.Fly(new Point(120,-640),true);
  for(int n=0;n<34;n++)e.Step(rect,.016);
  Check(e.Arrived&&(e.Feet-e.To).Length<1,"target above primary screen");
  Check(!DeskLife.Allowed(false),"reduced theme disables patrol");
  if(!SystemParameters.ClientAreaAnimation)return;
  var life=((Home)home).Walker??throw new Exception("no desktop pet");
  Wait(420);
  Check(life.Passive&&life.Visible&&box.IsKeyboardFocused&&!DeskLife.InField(pet),"desktop passive, no focus steal");
  var layer=Application.Current.Windows.OfType<Window>().Single(w=>w.Title=="RUENIT · прогулка");
  var foot=layer.PointToScreen(new Point(layer.Width/2,117));
  var screen=System.Windows.Forms.Screen.FromPoint(new((int)foot.X,(int)foot.Y));
  Check(screen.WorkingArea.Contains((int)foot.X,(int)foot.Y),"sprite within desktop work area");
  var handle=new WindowInteropHelper(layer).Handle;
  const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
  var walk=(Excursion)typeof(DeskLife).GetField("route",flags).GetValue(life);
  nint Mouse(int msg,int x=114,int y=78,nint target=0){
   var dpi=VisualTreeHelper.GetDpi(layer).DpiScaleX;
   return SpriteMessage(target==0?handle:target,msg,0,((int)(y*dpi)<<16)|((int)(x*dpi)&65535));
  }
  Check((SpriteStyle(handle,-20)&32)==0&&Mouse(0x21)==3,"desktop accepts mouse without activation");
  nint Hit(int x,int y){
   var p=layer.PointToScreen(new Point(x,y));
   return WindowFromPoint(new((int)p.X,(int)p.Y));
  }
  Check(Hit(114,78)==handle&&Hit(4,4)!=handle,"Windows hits rabbit but skips transparent margin");
  Mouse(0x200,107);Mouse(0x200,122);
  Check(!walk.Loved,"passing cursor alone does not pet");
  for(int x=121;x>=112;x--)Mouse(0x200,x);
  Check(walk.Loved,"slow reverse stroke produces heart");
  Wait(330);
  Mouse(0x201);Mouse(0x202);
  Check(walk.Jump&&!walk.Loved,"tap hops");
  Mouse(0x204);
  Check(walk.Act==Pastime.Snack,"right button feeds");
  var start=walk.Feet;
  Mouse(0x201);Mouse(0x200,42,18);
  Check(walk.Held&&walk.Feet.X<start.X-60&&walk.Feet.Y<start.Y-45,"drag follows relative offset");
  walk.Hold(.016);
  double tilt=walk.Swing;
  Check(tilt<0&&Math.Abs(tilt)<3,"swing starts gradually in drag direction");
  Mouse(0x202,42,18);
  Check(!walk.Held&&walk.Dropping&&walk.Swing==tilt&&walk.Duration>=10,"drop preserves grip pose");
  var placed=walk.Feet;
  Wait(550);
  Check(walk.Feet==placed&&!walk.Dropping&&walk.Swing==0,"drop settles without drifting");
  walk.Rest(Pastime.Nap,58);walk.Age=2;Wait(240);
  var nap=(NapWindow)typeof(DeskLife).GetField("sleeper",flags).GetValue(life);
  if(nap?.Visible==true){
   Check(Mouse(0x21,60,55,nap.Handle)==3,"sleep without activation");
   Mouse(0x200,51,55,nap.Handle);Mouse(0x200,68,55,nap.Handle);Mouse(0x200,58,55,nap.Handle);
   Wait(180);
   Check(walk.Loved&&layer.IsVisible&&!nap.Visible,"stroke wakes cached sleep");
  }else Check(layer.IsVisible&&walk.Act==Pastime.Nap,"sleep fallback");
  Store.P.BunnyMouse=false;Wait(150);
  Mouse(0x204);
  Check((SpriteStyle(handle,-20)&32)!=0&&walk.Act!=Pastime.Snack,"opt out passes through");
  Store.P.BunnyMouse=true;Wait(120);
  Check(box.IsKeyboardFocused&&life.Passive,"focus survives play");
  Mouse(0x201);Mouse(0x200,76,45);
  using(var signal=System.Threading.EventWaitHandle.OpenExisting(Store.Gate("editorActive"))){
   signal.Set();Wait(300);
   Check(!life.Visible&&!walk.Held,"editor pulse cancels drag and hides free pet");
   Wait(680);
   Check(life.Visible,"walk resumes after editor pulse");
  }
  Type("a");
  for(int n=0;n<8;n++){
   Wait(110);
   File.AppendAllText("artifacts/real0211/state.txt",$"{n} attached={life.Attached} layer={life.Visible} in={DeskLife.InField(pet)} visible={pet.Present} focus={box.IsKeyboardFocused} length={box.Text.Length} frames={pet.Frames}\n");
  }
  Check(life.Attached&&!life.Visible&&DeskLife.InField(pet)&&box.IsKeyboardFocused,"first key summons single pet");
  var target=new WindowInteropHelper(home).Handle;
  bool continuous=true;
  void Burst(bool erase){
   var clock=new Stopwatch();
   var gaps=new System.Collections.Generic.List<double>();
   double before=0,dispatch=0,stall=0;int missed=0;
   int count=pet.Frames,draws=pet.Draws;
   // Queue synthetic input independently of layout and animation on the UI thread.
   var ticker=(DispatcherTimer)typeof(Bunny).GetField("timer",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(pet);
   void OnTick(object sender,EventArgs args){
    if(!clock.IsRunning)return;
    double now=clock.Elapsed.TotalMilliseconds;
    stall=Math.Max(stall,now-dispatch);dispatch=now;
    if(pet.Frames==count){missed++;return;}
    gaps.Add(now-before);before=now;count=pet.Frames;
   }
   ticker.Tick+=OnTick;
   try{
    var send=System.Threading.Tasks.Task.Run(()=>{
     clock.Restart();
     for(int i=0;i<96;i++){
      while(clock.Elapsed.TotalMilliseconds<i*interval)System.Threading.Thread.Sleep(1);
      if(erase){
       PostMessage(target,256,8,1);PostMessage(target,257,8,unchecked((int)0xc0000001));
      }else PostMessage(target,0x102,"abcd"[i%4],1);
     }
    });
    while(!send.IsCompleted)Wait(10);
    send.GetAwaiter().GetResult();
   }finally{ticker.Tick-=OnTick;}
   gaps.Add(clock.Elapsed.TotalMilliseconds-before);
   int rendered=pet.Draws-draws;
   Wait(180);
   var series=gaps.Order().ToArray();
   string label=erase?"erase":"type";
   File.AppendAllText("artifacts/real0211/cadence.txt",$"{label} events=96 interval={interval} steps={series.Length-1} draws={rendered} ms={before:F1} p95={series.ElementAtOrDefault((int)(.95*series.Length)):F1} max={series.DefaultIfEmpty().Max():F1} length={box.Text.Length} skipped={missed} timerMax={stall:F1}\n");
   Check(box.Text==(erase?"a":"a"+string.Concat(Enumerable.Repeat("abcd",24))),label+" text intact");
   continuous&=series.Length-1>=45&&rendered>=35&&series.Max()<160;
  }
  Burst(false);Burst(true);
  pet.HidePet();Wait(65);
  Check(!life.Attached&&!pet.Present,"unavailable caret hides field pet");
  pet.Refresh();pet.Input('a',false,false);Wait(80);
  Check(life.Attached&&!life.Visible,"short caret interruption avoids repeated flight");
  using var proc=Process.GetCurrentProcess();
  var cpu=proc.TotalProcessorTime;
  var idleTime=Stopwatch.StartNew();
  Wait(10900);
  proc.Refresh();
  double usage=(proc.TotalProcessorTime-cpu).TotalMilliseconds/idleTime.Elapsed.TotalMilliseconds;
  File.AppendAllText("artifacts/real0211/cadence.txt",$"test process peakMiB={proc.PeakWorkingSet64/1048576d:F1} postInputCpuOneCore={usage*100:F2}%\n");
  Check(!life.Attached&&life.Visible&&!DeskLife.InField(pet),"idle releases field");
  Type("b");Wait(610);
  Check(life.Attached&&!life.Visible,"wake again");
  Click("Настройки");Wait(320);
  Check(!life.Attached&&life.Visible,"walk after leaving field");
  Toggle("Заяц на рабочем столе");Wait(340);
  Check(((Home)home).Walker==null&&!life.Visible&&!DeskLife.Allowed(true),"walk disabled");
  Click("Главная");var quiet=Field();quiet.Focus();Wait(300);
  var sleeper=Find<Bunny>(home).Single();
  sleeper.Arrive(sleeper.Anchor().X,1);Wait(520);
  int initial=sleeper.Draws;
  Wait(1500);
  int paints=sleeper.Draws-initial;
  File.AppendAllText("artifacts/real0211/cadence.txt",$"field nap draws={paints} ms=1500\n");
  Check(sleeper.Mood==1&&paints>=26,"field nap stays animated");
  Type("a");Wait(150);
  Check(sleeper.Mood!=1&&quiet.IsKeyboardFocused,"field wakes on input");
  Click("Настройки");
  Toggle("Заяц на рабочем столе");Wait(180);
  Check(((Home)home).Walker?.Visible==true,"re-enable walk");
  ((Home)home).TrayCheck();Wait(240);
  Check(((Home)home).Walker?.Visible==true,"walk restored after pause and tray toggle");
  SettingsPage();Click("Вид");Click("Без анимации");Wait(120);
  Check(((Home)home).Walker==null,"view preferences stop walk immediately");
  Click("Сбросить вид");Wait(240);
  Check(((Home)home).Walker?.Visible==true,"reset view restores walk immediately");
  Check(continuous,"continuous type and erase motion");
 }
}

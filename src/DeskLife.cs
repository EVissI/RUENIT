using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using F=System.Windows.Forms;

// Coordinates are physical screen pixels. Only the small sprite window moves.
internal sealed class Excursion {
 readonly Random rng;
 internal Point Feet,From,To;
 internal Pastime Act=Pastime.Watch;
 internal double Dpi=1,Age,Duration=4.8,Clock,Flight,Scale=1,Landing;
 internal bool Held,Loved,Jump;
 internal Vector Grip;
 internal double Swing,Carry;
 double swingSpeed,lastX;
 internal bool Dropping;
 internal void PickUp(Vector grip){
  Rest(Pastime.Watch,12);
  Held=true;Landing=0;Grip=grip;lastX=Feet.X;
 }
 internal void Hold(double dt){
  Clock+=dt;
  if(!Held)return;
  Carry=Math.Min(1,Carry+dt/.14);
  // Integrate once per frame, independent of the mouse message rate.
  double target=Math.Clamp((Feet.X-lastX)/Dpi/Math.Max(.005,dt)*.018,-11,11);
  lastX=Feet.X;
  while(dt>0){
   double h=Math.Min(.008,dt);
   swingSpeed+=((target-Swing)*380-28*swingSpeed)*h;
   Swing+=swingSpeed*h;dt-=h;
  }
 }
 internal void Drop(){
  Held=false;Dropping=true;Age=0;
 }
 internal int Facing=-1;
 internal bool Flying=>Act is Pastime.Hop or Pastime.Help;
 internal bool Arrived=>Act==Pastime.Help&&Age>=Duration;
 int hops,job,energy=3;
 double takeoffScale=1;
 readonly Pastime[] jobs={Pastime.Snack,Pastime.Butterfly,Pastime.Groom,Pastime.Read};
 public Excursion(Point start,int seed){
  Feet=From=To=start;rng=new Random(seed);job=rng.Next(jobs.Length);
 }
 internal void Rest(Pastime act,double seconds){
  Held=Loved=Jump=Dropping=false;Swing=Carry=swingSpeed=0;
  Act=act;Age=Flight=0;Duration=seconds;Scale=1;
 }
 internal void Fly(Point point,bool help){
  Held=Loved=Jump=Dropping=false;Swing=Carry=swingSpeed=0;
  From=Feet;To=point;takeoffScale=Scale;
  if(help){energy=3;hops=0;}
  var delta=To-From;
  Facing=delta.X>=0?1:-1;
  Act=help?Pastime.Help:Pastime.Hop;
  Age=0;Flight=0;
  Duration=help?Math.Clamp(.20+delta.Length/5500,.24,.46):Math.Clamp(.38+delta.Length/2000,.43,.84);
 }
 internal void Step(Rect bounds,double dt,double dpi=1){
  Dpi=dpi;Age+=dt;Clock+=dt;Landing=Math.Max(0,Landing-dt*5);
  if(Dropping&&Age>=.42){Dropping=false;Swing=Carry=0;}
  if(Flying){
   double t=Math.Clamp((Age/Duration-.09)/.91,0,1);
   double u=t*t*(3-2*t);
   Flight=4*t*(1-t);
   double height=Math.Min(180*dpi,46*dpi+(To-From).Length*.16);
   Feet=new Point(From.X+(To.X-From.X)*u,Math.Max(Math.Min(bounds.Top,Math.Min(From.Y,To.Y)),From.Y+(To.Y-From.Y)*u-height*Flight));
   Scale=takeoffScale+((Act==Pastime.Help?.52:1)-takeoffScale)*u;
   if(Act==Pastime.Help)return;
   if(t<1)return;
   Feet=To;Landing=1;
   if(--hops>0){Rest(Pastime.Watch,.22);return;}
   if(--energy<=0){
    // After two activities, take a longer nap. The first keystroke interrupts it.
    energy=3;
    Rest(Pastime.Nap,48+rng.NextDouble()*28);
    return;
   }
   var action=jobs[job++%jobs.Length];
   Rest(action,action switch{Pastime.Read=>8,Pastime.Snack=>4.8,Pastime.Groom=>4.8,_=>5.4}+rng.NextDouble());
   return;
  }
  if(Age<Duration)return;
  if(hops<=0)hops=rng.Next(1,4);
  // Stay close to a work-area edge between jumps.
  double x=Math.Clamp(Feet.X+(rng.NextDouble()*.24+.12)*bounds.Width*Facing,bounds.Left,bounds.Right);
  if(Math.Abs(x-Feet.X)<65*dpi)x=bounds.Left+bounds.Width*(Feet.X>bounds.Left+bounds.Width/2?.22:.78);
  double y=bounds.Bottom-rng.NextDouble()*Math.Min(40*dpi,bounds.Height*.09);
  if(rng.Next(4)==0){
   x=Feet.X>bounds.Left+bounds.Width/2?bounds.Right:bounds.Left;
   y=bounds.Top+(.18+.64*rng.NextDouble())*bounds.Height;
  }
  Fly(new Point(x,y),false);
 }
}

internal sealed partial class DeskLife:IDisposable {
 sealed class Stage:FrameworkElement {
  internal Excursion Route;
  readonly Bunny artist=new(()=>false,()=>default,Brushes.MediumSlateBlue,Brushes.White,true);
  protected override void OnRender(DrawingContext dc){
   if(Route!=null)artist.PaintFree(dc,Route,114,117);
  }
 }
 static DeskLife current;
 internal static bool Editor;
 static EventWaitHandle guestPulse;
 static long guestActive,guestBeat;
 internal static bool InField(Bunny b){
  if(!b.Motion||!Store.P.Roaming||!Store.P.Motion||!SystemParameters.ClientAreaAnimation)return true;
  if(Editor)return Environment.TickCount64<guestActive;
  return current==null||current.suspended||current.client==b&&current.attached;
 }
 internal static void Wake(Bunny b){
  if(!b.Motion||!Store.P.Roaming||!Store.P.Motion||!SystemParameters.ClientAreaAnimation)return;
  if(Editor){
   bool start=Environment.TickCount64>=guestActive;
   guestActive=Environment.TickCount64+10500;
   GuestTick();if(start)b.BoundIn();return;
  }
  current?.Summon(b);
 }
 internal static void GuestTick(){
  long now=Environment.TickCount64;
  if(!Editor||now>=guestActive||now<guestBeat||!Store.P.Roaming||Store.P.Pause)return;
  guestBeat=now+180;
  try{
   guestPulse??=EventWaitHandle.OpenExisting(Store.Gate("editorActive"));
   guestPulse.Set();
  }catch(WaitHandleCannotBeOpenedException){}
 }
 internal static void Leave(Bunny pet){
  if(Editor)guestActive=0;
  if(current?.client==pet){
   // A temporary loss of the accessible caret must not queue a second full jump.
   if(current.attached)pet.ResumeUntil=Environment.TickCount64+420;
   current.Release();
  }
 }
 readonly DispatcherTimer timer=new(DispatcherPriority.Render);
 readonly Stage panel=new();
 readonly Window layer;
 readonly nint hwnd;
 readonly EventWaitHandle guests;
 readonly Excursion route;
 Bunny client;
 NapWindow sleeper;
 void EndNap(){sleeper?.Dispose();sleeper=null;}
 bool attached,suspended,disposed;
 long last,active,guestUntil,screenCheck;
 Rect bounds;
 double scale=1;
 int px=int.MinValue,py=int.MinValue;
 [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]static extern nint Style(nint w,int i);
 [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")]static extern nint Style(nint w,int i,nint value);
 [DllImport("user32.dll")]static extern bool SetWindowPos(nint w,nint after,int x,int y,int cx,int cy,uint flags);
 internal static bool Allowed(bool themeMotion)=>Store.P.Roaming&&Store.P.Motion&&themeMotion&&
   SystemParameters.ClientAreaAnimation&&!Store.P.Pause&&Store.Standard;
 internal bool Visible=>layer.IsVisible||sleeper?.Visible==true;
 internal bool Attached=>attached;
 internal bool Passive=>(Style(hwnd,-20).ToInt64()&0x08000080)==0x08000080;
 internal DeskLife(){
  guests=new EventWaitHandle(false,EventResetMode.AutoReset,Store.Gate("editorActive"));
  layer=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,ShowInTaskbar=false,ShowActivated=false,
   IsHitTestVisible=false,Focusable=false,Topmost=true,ResizeMode=ResizeMode.NoResize,Background=Brushes.Transparent,
   Width=228,Height=151,Content=panel,Title="RUENIT · прогулка"};
  hwnd=new WindowInteropHelper(layer).EnsureHandle();
  Style(hwnd,-20,Style(hwnd,-20)|0x080000a0);
  HwndSource.FromHwnd(hwnd).AddHook(MouseMessage);
  ReadArea(F.Screen.PrimaryScreen);
  panel.Route=route=new Excursion(new Point(bounds.Right-22,bounds.Bottom),Environment.TickCount);
  current=this;
  last=Stopwatch.GetTimestamp();
  timer.Tick+=Tick;timer.Interval=TimeSpan.FromMilliseconds(32);timer.Start();
 }
 void ReadArea(F.Screen screen){
  var area=screen.WorkingArea;
  scale=VisualTreeHelper.GetDpi(layer).DpiScaleX;
  bounds=new Rect(area.Left+108*scale,area.Top+108*scale,Math.Max(1,area.Width-216*scale),Math.Max(1,area.Height-121*scale));
 }
 void Rate(double n){
  var value=TimeSpan.FromMilliseconds(n);
  if(timer.Interval!=value)timer.Interval=value;
 }
 void Summon(Bunny b){
  active=Environment.TickCount64;
  if(client==b)return;
  EnableMouse(false);
  client?.InvalidateVisual();client=b;
  if(b.ResumeUntil>active){
   b.ResumeUntil=0;attached=true;
   EndNap();if(Visible)layer.Hide();
   b.Land();Rate(75);return;
  }
  attached=!Visible||suspended;
  if(!attached){
   route.Fly(b.LandingPoint()??route.Feet,true);
   last=Stopwatch.GetTimestamp();Rate(15);
  }
  b.InvalidateVisual();
 }
 void Release(){
  if(client==null)return;
  var b=client;
  if(attached){
   route.Feet=b.LandingPoint()??route.Feet;
   route.Scale=.52;
  }
  client=null;attached=false;b.InvalidateVisual();
  ReadArea(F.Screen.FromPoint(new((int)route.Feet.X,(int)route.Feet.Y)));
  route.Fly(new Point(Math.Clamp(route.Feet.X+175*scale,bounds.Left,bounds.Right),bounds.Bottom),false);
  last=Stopwatch.GetTimestamp();Rate(15);
 }
 static bool Fullscreen(){
  var w=DesktopApi.GetForegroundWindow();
  if(w==0||!DesktopApi.GetWindowRect(w,out var r)||DesktopApi.Class(w) is "Progman" or "WorkerW")return false;
  var s=F.Screen.FromHandle(w).Bounds;
  return r.left<=s.Left&&r.top<=s.Top&&r.right>=s.Right&&r.bottom>=s.Bottom;
 }
 void Tick(object sender,EventArgs e){
  if(disposed)return;
  long now=Environment.TickCount64,stamp=Stopwatch.GetTimestamp();
  double dt=Math.Clamp(Stopwatch.GetElapsedTime(last,stamp).TotalSeconds,.001,route.Act is Pastime.Help or Pastime.Nap?.50:.12);last=stamp;
  if(guests.WaitOne(0))guestUntil=now+540;
  if(now>=screenCheck){
   screenCheck=now+500;
   bool stop=Fullscreen()||!SystemParameters.ClientAreaAnimation;
   if(stop!=suspended){suspended=stop;client?.InvalidateVisual();}
   if(!route.Flying){
    ReadArea(F.Screen.FromPoint(new((int)route.Feet.X,(int)route.Feet.Y)));
    route.Feet=new Point(Math.Clamp(route.Feet.X,bounds.Left,bounds.Right),Math.Clamp(route.Feet.Y,bounds.Top,bounds.Bottom));
   }
  }
  if(suspended||now<guestUntil||Store.P.Pause||!Store.P.Roaming){
   EnableMouse(false);EndNap();if(Visible)layer.Hide();Rate(100);return;
  }
  if(client!=null&&(!client.Present||now-active>=10500&&!client.Offering))Release();
  if(client!=null){
   if(attached){Rate(75);return;}
   var p=client.LandingPoint();
   if(p.HasValue)route.To=p.Value;
  }
  EnableMouse(client==null&&Store.P.BunnyMouse);
  if(pressed){
   var p=F.Control.MousePosition;
   MoveHand(new Point(p.X,p.Y),(F.Control.MouseButtons&F.MouseButtons.Left)==0);
  }
  if(pressed)route.Hold(dt);
  else route.Step(bounds,dt,scale);
  if(route.Arrived&&client!=null){
   EndNap();attached=true;layer.Hide();client.Land();Rate(75);return;
  }
  bool asleep=route.Act==Pastime.Nap&&route.Age>1.3;
  if(sleeper!=null&&(!asleep||!sleeper.Matches(scale,route.Facing)))EndNap();
  if(asleep){
   sleeper??=new NapWindow(scale,route.Facing,interactive?MouseMessage:null);
   if(sleeper.Paint(route)){
    if(layer.IsVisible)layer.Hide();
    Rate(pressed?15:27);return;
   }
   if(sleeper.Visible)sleeper.Dispose();
  }
  int x=(int)Math.Round(route.Feet.X-114*scale),y=(int)Math.Round(route.Feet.Y-117*scale);
  if(x!=px||y!=py||!Visible){
   SetWindowPos(hwnd,0,x,y,0,0,0x15);px=x;py=y;
  }
  if(!Visible)layer.Show();
  panel.InvalidateVisual();
  Rate(asleep?27:15);
 }
 public void Dispose(){
  if(disposed)return;
  disposed=true;EndNap();timer.Stop();timer.Tick-=Tick;
  if(current==this)current=null;
  client?.InvalidateVisual();client=null;guests.Dispose();layer.Close();
 }
}

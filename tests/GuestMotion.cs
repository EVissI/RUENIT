using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

partial class Journey {
 // The host samples only the test VM framebuffer. No synchronous reads on the guest.
 static void GuestMotion(){
  if(Environment.UserName!="KitTester"||!Store.Standard||System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable())
   throw new InvalidOperationException("Requires the isolated RUENIT guest test profile");
  var life=((Home)home).Walker??throw new InvalidOperationException("Motion unavailable");
  var route=(Excursion)typeof(DeskLife).GetField("route",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(life);
  var box=Field();box.Focus();
  void Wait(int duration){
   var frame=new DispatcherFrame();
   var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(duration)};
   timer.Tick+=(s,e)=>{timer.Stop();frame.Continue=false;};
   timer.Start();Dispatcher.PushFrame(frame);
  }
  var version=typeof(Home).Assembly.GetName().Version.ToString(3);
  Console.WriteLine(version+"  guest display  motion="+SystemParameters.ClientAreaAnimation);
  // A small reference clock and a solid activity ID, outside the sampled rabbit rectangle.
  var swatch=new SolidColorBrush(Colors.Black);
  swatch.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(Colors.Black,Colors.White,
    TimeSpan.FromSeconds(1)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever});
  var id=new SolidColorBrush();
  var marker=new Window{Topmost=true,ShowInTaskbar=false,ShowActivated=false,Focusable=false,
   ResizeMode=ResizeMode.NoResize,WindowStyle=WindowStyle.None,Left=540,Top=335,Width=40,Height=40,
   Background=swatch,Content=new System.Windows.Controls.Border{Background=id,Margin=new Thickness(16,0,0,0)}};
  marker.Show();Wait(2400);
  int n=0;
  foreach(var act in new[]{Pastime.Snack,Pastime.Read,Pastime.Butterfly,Pastime.Groom,Pastime.Nap}){
   route.Feet=new Point(670,420);
   route.Rest(act,30);route.Age=1.6;
   Wait(680);
   if(!life.Visible||!box.IsKeyboardFocused)throw new Exception("Test window focus");
   id.Color=Color.FromRgb(214,(byte)(++n*32),119);
   Wait(5100);
   id.Color=Colors.Black;
   Console.WriteLine(n+" "+act+" active");
  }
  marker.Close();
  var wake=Stopwatch.StartNew();
  Type("a");
  while(!life.Attached&&wake.ElapsedMilliseconds<1500)Wait(10);
  Console.WriteLine("Nap to field "+wake.ElapsedMilliseconds+" ms, attached="+life.Attached);
  Check(life.Attached&&box.IsKeyboardFocused,"wake in guest");
 }
}

using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

partial class Journey {
 static void DragFrames(){
  const int count=90;
  var artist=new Bunny(()=>false,()=>default,Brushes.MediumSlateBlue,Brushes.White,true);
  var pose=new Excursion(new Point(58,126),0){Facing=1};
  var visual=new DrawingVisual();
  var area=new Rect(0,0,320,150);
  var frame=new RenderTargetBitmap(640,300,192,192,PixelFormats.Pbgra32);
  using var frames=File.Create("artifacts/real0211/drag.bgra");
  var pixels=new byte[640*300*4];
  for(int i=0;i<count;i++){
   if(i==9)pose.PickUp(new Vector(3,-48));
   if(i==55)pose.Drop();
   if(pose.Held){
    double u=(i-9)/46.0;
    pose.Feet=new Point(58+192*(.5-.5*Math.Cos(u*Math.PI))+40*Math.Sin(u*2*Math.PI),126-19*Math.Sin(u*Math.PI));
    pose.Hold(1.0/30);
   }else pose.Step(area,1.0/30);
   using(var dc=visual.RenderOpen()){
    dc.DrawRectangle(Brushes.Lavender,null,area);
    artist.PaintFree(dc,pose,pose.Feet.X,pose.Feet.Y);
   }
   frame.Clear();frame.Render(visual);frame.CopyPixels(pixels,640*4,0);frames.Write(pixels);
  }
 }
 // Drive the same Step and OnRender as the field, including the scene scheduler.
 static void SceneGallery(){
  var box=Field();box.Focus();Pump();
  var pet=Find<Bunny>(home).Single();
  const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
  var timer=(DispatcherTimer)typeof(Bunny).GetField("timer",flags).GetValue(pet);
  var render=typeof(Bunny).GetMethod("OnRender",flags);
  timer.Stop();
  Directory.CreateDirectory("artifacts/real0211");
  if(Environment.GetEnvironmentVariable("RUENIT_DRAG_FRAMES")=="1")DragFrames();
  var play=new DrawingVisual();
  using(var dc=play.RenderOpen()){
   dc.DrawRectangle(Brushes.Lavender,null,new Rect(0,0,800,230));
   var artist=new Bunny(()=>false,()=>default,Brushes.MediumSlateBlue,Brushes.White,true);
   var pose=new Excursion(default,42){Facing=1};
   for(int i=0;i<4;i++){
    pose.Rest(i==3?Pastime.Snack:Pastime.Watch,5);
    pose.Loved=i==0;pose.Held=i==1;pose.Jump=i==2;pose.Swing=i==1?-10:0;pose.Carry=i==1?1:0;pose.Grip=new Vector(0,-45);
    pose.Clock=pose.Age=i==2?.27:1.04;
    dc.PushTransform(new TranslateTransform(88+i*200,i==1?181:203));
    dc.PushTransform(new ScaleTransform(1.7,1.7));artist.PaintFree(dc,pose,0,0);dc.Pop();dc.Pop();
   }
  }
  var preview=new RenderTargetBitmap(800,230,96,96,PixelFormats.Pbgra32);
  preview.Render(play);
  var capture=new PngBitmapEncoder();capture.Frames.Add(BitmapFrame.Create(preview));
  using(var stream=File.Create("artifacts/real0211/play.png"))capture.Save(stream);
  var sheet=new DrawingVisual();
  using(var dc=sheet.RenderOpen()){
   dc.DrawRectangle(Brushes.White,null,new Rect(0,0,1000,600));
   var route=new Excursion(new Point(120,110),42){Facing=1};
   var artist=new Bunny(()=>false,()=>default,Brushes.MediumSlateBlue,Brushes.White,true);
   var jobs=new[]{Pastime.Snack,Pastime.Read,Pastime.Butterfly,Pastime.Groom};
   for(int i=0;i<jobs.Length;i++){
    route.Rest(jobs[i],5);route.Age=route.Clock=i==1?1.92:1.04;
    dc.PushTransform(new TranslateTransform(114+i*250,181));
    dc.PushTransform(new ScaleTransform(1.63,1.63));artist.PaintFree(dc,route,0,0);dc.Pop();dc.Pop();
   }
   var moods=Enum.GetValues<RabbitAct>().Where(m=>m!=RabbitAct.Normal).ToArray();
   Check(moods.Length==4,"only four moods");
   foreach(var mood in moods){
    var point=new Point(120,Math.Min(120,pet.ActualHeight-3));
    pet.ResetScene();pet.Arrive(point.X,0);pet.Land();
    pet.Observe(mood);
    for(int f=0;f<240;f++){
     if(f==35||f==72)pet.Input('a',false,false);
     pet.Step(point,.025);
     if(f==10)Check(pet.Outfit==RabbitAct.Normal,"delay "+mood);
     if(f==60||f==126){
      Check(pet.Outfit==mood,"live "+mood);
      double row=f==60?378:569;
      dc.PushTransform(new TranslateTransform(125+Array.IndexOf(moods,mood)*250,row));
      dc.PushTransform(new ScaleTransform(3.75,3.75));
      dc.PushTransform(new TranslateTransform(-point.X,-point.Y));
      render.Invoke(pet,new object[]{dc});dc.Pop();dc.Pop();dc.Pop();
     }
    }
    Check(pet.Outfit==RabbitAct.Normal,"one shot "+mood);
   }
   pet.ResetScene();pet.Observe(RabbitAct.Coffee);
   for(int i=0;i<30;i++)pet.Step(new Point(120,90),.025);
   var direct=typeof(Bunny).GetProperty("DirectReaction",flags);
   Check(pet.Outfit==RabbitAct.Coffee&&!(bool)direct.GetValue(pet),"coffee active");
   pet.Input(' ',true,false);Check((bool)direct.GetValue(pet),"correction priority");
   pet.Input(' ',false,true);Check((bool)direct.GetValue(pet),"undo priority");
   Store.P.Scenarios=false;pet.Step(new Point(120,90),.025);
   Check(pet.Outfit==RabbitAct.Normal,"moods switch");Store.P.Scenarios=true;
  }
  var bmp=new RenderTargetBitmap(1000,600,96,96,PixelFormats.Pbgra32);
  bmp.Render(sheet);
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
  using var output=File.Create("artifacts/real0211/bunny.png");png.Save(output);
  Check(box.IsKeyboardFocused&&box.Text.Length==0,"scene leaves focus and text alone");
 }
}

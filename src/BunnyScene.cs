using System;
using System.Windows.Media;

sealed partial class Bunny {
 RabbitAct activeScene,waiting,played;
 double wait,wear;
 public RabbitAct Outfit=>activeScene;
 public void ResetScene(){
  waiting=activeScene=played=RabbitAct.Normal;wait=wear=0;
 }
 public void Observe(RabbitAct act){
  if(!visible||!animated||!focused()||!Store.P.Scenarios){ResetScene();return;}
  if(act==waiting)return;
  waiting=act;wait=0;
 }
 bool DirectReaction=>emotion>0||dropAge>=0||travel>0||hint!=null||
  age<(trick switch{Trick.Stomp=>1.2,Trick.Skid=>.42,Trick.Tumble=>.68,_=>0});
 void AdvanceScene(double dt){
  if(!animated||!Store.P.Scenarios){ResetScene();return;}
  wait+=dt;
  if(activeScene!=RabbitAct.Normal){
   wear+=dt;
   if(wear>=5||idle>9){activeScene=RabbitAct.Normal;wear=0;}
  }
  if(wait<.48)return;
  if(waiting==RabbitAct.Normal){played=RabbitAct.Normal;return;}
  if(waiting==played||idle>4||DirectReaction)return;
  if(activeScene!=RabbitAct.Normal&&wear<2.1)return;
  activeScene=played=waiting;wear=0;
 }
 bool ShowScene(DrawingContext d,double center,double floor){
  if(activeScene==RabbitAct.Normal||DirectReaction||target<=Gutter/2+1)return false;
  // Keep the five-second performance in the strip below the active line.
  bool chase=activeScene==RabbitAct.Chase;
  double width=chase?108:68;
  double scale=Math.Min(chase?.285:.328,ActualWidth/(width*2));
  double cx=Math.Clamp(center,width*scale,Math.Max(width*scale,ActualWidth-width*scale));
  double facing=cx>ActualWidth/2?-1:1;
  At(d,cx,floor,0,facing*scale,scale);
  if(chase)d.PushClip(new RectangleGeometry(new System.Windows.Rect(-width,-180,width*2,192)));
  MoodFilm(d,activeScene,wear);
  if(chase)d.Pop();
  d.Pop();return true;
 }
 static Brush Accent(byte r,byte g,byte b){
  var brush=new SolidColorBrush(Color.FromRgb(r,g,b));brush.Freeze();return brush;
 }
 static readonly Brush amber=Accent(255,172,46),cherry=Accent(255,94,105),glass=Accent(184,242,250);
}

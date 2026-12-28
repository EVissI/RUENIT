using System;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

// One coarse pose, never characters, positions, timestamps or a history.
static class BunnyTrip {
 static MemoryMappedFile map;
 static MemoryMappedViewAccessor view;
 public static int Mood {
  get {
   try {
    if(view==null){
     map=MemoryMappedFile.CreateOrOpen(Store.Gate("mascot"),4);
     view=map.CreateViewAccessor();
    }
    return Math.Clamp(view.ReadInt32(0),0,3);
   }catch{return 0;}
  }
  set {try{view?.Write(0,value);}catch{}}
 }
}

enum Trick { Hop, Stretch, Startle, Stomp, Sulk, Skid, Tumble, Ponder }
sealed partial class Bunny:FrameworkElement {
 readonly DispatcherTimer timer=new(DispatcherPriority.Render);
 readonly Func<bool> focused;
 readonly Func<Point> caret;
 double y,vertical,goalY,emotion,emoteAge;
 Trick face;
 WordMood feeling;
 double dropAge=-1;
 Point drop;
 bool scolding=>feeling==WordMood.Scold;
 public const int Gutter=52,Room=56;
 public static Grid Wrap(TextBox b,Bunny pet){
  var grid=new Grid{Background=b.Background};
  grid.Children.Add(b);grid.Children.Add(pet);
  grid.MouseLeftButtonDown+=(s,e)=>{if(e.OriginalSource==grid)b.Focus();};
  void Place(){
   bool on=pet.Visibility==Visibility.Visible;
   b.Margin=on?new Thickness(Gutter,0,0,Room):new Thickness(0);
  }
  pet.IsVisibleChanged+=(s,e)=>Place();Place();
  return grid;
 }
 readonly Brush ink,eye;
 public bool Motion{get;set;}
 double x,target,velocity,air,landing,age,idle,phase,effort,time,travel,ears;
 int direction=1,published=-1;
 bool visible,animated;
 long last;
 int badFrames;
 internal int Frames{get;private set;}
 internal int Draws{get;private set;}
 internal long ResumeUntil;
 static readonly TimeSpan ActiveFrame=TimeSpan.FromMilliseconds(15);
 void Tempo(TimeSpan rate){
  if(rate==timer.Interval)return;
  timer.Interval=rate;
 }
 internal void Shift(double dx,double dy){
  x+=dx;target+=dx;y+=dy;goalY+=dy;
  if(dropAge>=0)drop.Offset(dx,dy);
 }
 Trick trick;
 public bool Present=>visible;
 internal Point Anchor()=>visible&&focused()?caret():new Point(double.NaN,0);
 public int Mood=>idle>=30?1:emotion>0&&face==Trick.Sulk&&feeling==WordMood.None?2:effort>.55?3:0;
 static double Clamp(double t)=>Math.Clamp(t,0,1);
 static double Ease(double t){t=Clamp(t);return t*t*(3-2*t);}
 public Bunny(Func<bool> focus,Func<Point> position,Brush color,Brush background,bool motion){
  focused=focus;caret=position;ink=color;eye=background;Motion=motion;
  ClipToBounds=true;IsHitTestVisible=false;Focusable=false;
  timer.Tick+=(s,e)=>Frame();
  Unloaded+=(s,e)=>HidePet();
  Loaded+=(s,e)=>Refresh();
  IsVisibleChanged+=(s,e)=>{if(IsVisible)Refresh();else HidePet();};
 }
 public static Bunny Bind(TextBox b,Func<bool> focus,Brush ink,Brush background,bool motion){
  var pet=new Bunny(focus,()=>{
   if(!b.IsArrangeValid)return new Point(double.NaN,0);
   var r=b.GetRectFromCharacterIndex(b.CaretIndex);
   if(r.IsEmpty||r.Bottom<0||r.Top>=b.ActualHeight)return new Point(double.NaN,0);
   bool tail=b.GetLineIndexFromCharacterIndex(b.CaretIndex)==b.LineCount-1;
   return tail?new Point(Gutter+r.X,Math.Min(r.Bottom,b.ActualHeight)+Room-4)
              :new Point(Gutter/2,r.Bottom);
  },ink,background,motion);
  b.GotKeyboardFocus+=(s,e)=>pet.Refresh();
  b.LostKeyboardFocus+=(s,e)=>pet.HidePet();
  b.PreviewKeyDown+=(s,e)=>{
   if(!pet.Present)return;
   if(e.Key==System.Windows.Input.Key.Back||e.Key==System.Windows.Input.Key.Delete)pet.Delete(b.SelectionLength>1);
   if(e.Key==System.Windows.Input.Key.Enter)pet.Jump();
  };
  return pet;
 }
 string hint;
 public bool Offering=>visible&&hint!=null;
 public void Offer(string word){
  string value=visible&&focused()&&ActualWidth>=140?word:null;
  if(hint==value)return;
  hint=value;InvalidateVisual();
 }
 internal Point? LandingPoint(){
  if(!visible||!IsLoaded||!IsVisible||!focused()||PresentationSource.FromVisual(this)==null)return null;
  try{
   var at=caret();
   if(!double.IsFinite(at.X))return null;
   return PointToScreen(new Point(Math.Clamp(at.X,23,Math.Max(23,ActualWidth-23)),
    Math.Clamp(at.Y,52,Math.Max(52,ActualHeight-3))));
  }catch(InvalidOperationException){return null;}
 }
 internal void BoundIn(){
  direction=target>ActualWidth/2?-1:1;
  x=target-direction*60;travel=.36;Tempo(ActiveFrame);InvalidateVisual();
 }
 internal void Land(){
  travel=0;x=target;y=goalY;velocity=vertical=air=0;landing=1;
  Tempo(ActiveFrame);InvalidateVisual();
 }
 public void HidePet(){
  hint=null;ResetScene();
  timer.Stop();dropAge=-1;
  if(!visible)return;
  DeskLife.Leave(this);visible=false;InvalidateVisual();
 }
 public void Refresh(){
  if(!IsLoaded||!IsVisible||!focused()){HidePet();return;}
  bool move=Motion&&Store.P.Motion&&SystemParameters.ClientAreaAnimation;
  if(visible&&move==animated)return;
  ResetScene();
  Opacity=1;animated=move;visible=true;
  var start=animated?caret():new Point(Gutter/2,52);
  y=goalY=double.IsFinite(start.Y)?Math.Clamp(start.Y,52,Math.Max(52,ActualHeight-3)):52;
  dropAge=-1;vertical=emotion=emoteAge=0;feeling=WordMood.None;
  Arrive(double.IsFinite(start.X)?start.X:Gutter/2,animated?BunnyTrip.Mood:0);
  face=trick;emotion=face==Trick.Sulk?1.4:0;
  last=Stopwatch.GetTimestamp();
  if(animated){Tempo(ActiveFrame);timer.Start();}else timer.Stop();
  InvalidateVisual();
 }
 internal void Arrive(double at,int mood){
  target=Math.Clamp(at,23,Math.Max(23,ActualWidth-23));
  direction=target>ActualWidth/2?-1:1;
  x=animated?target-direction*60:target;
  travel=animated?.36:0;
  ears=mood==1?54:15;
  velocity=phase=landing=time=air=0;
  idle=mood==1?31:0;effort=mood==3?.94:0;
  age=mood==2?.2:2;
  trick=mood==2?Trick.Sulk:Trick.Hop;
  published=mood;
 }
 void React(Trick next){
  if(!visible||!animated||!focused())return;
  if(idle>9)next=Trick.Startle;
  else if(idle>3&&next==Trick.Hop)next=Trick.Stretch;
  if(idle<.12)effort=Math.Min(1,effort+.15);
  if(next==Trick.Sulk||feeling==WordMood.None&&next is Trick.Ponder or Trick.Startle){
   feeling=WordMood.None;face=next;emoteAge=0;
   emotion=next==Trick.Sulk?1.6:next==Trick.Ponder?1:.55;
  }
  if(age>(next==Trick.Tumble?.66:.30)||next!=trick&&(next!=Trick.Hop||age>.19)){trick=next;age=0;}
  idle=0;
  if(Mood!=published){published=Mood;BunnyTrip.Mood=published;}
  Tempo(ActiveFrame);
 }
 public void Respond(WordMood mood){
  if(mood==WordMood.None)return;
  if(!visible||!animated||!focused())return;
  if(mood==WordMood.Drop){
   dropAge=0;feeling=WordMood.None;emotion=0;idle=0;
   trick=Trick.Hop;age=0;
   Tempo(ActiveFrame);
   return;
  }
  feeling=mood;emotion=1.65;emoteAge=0;idle=0;Tempo(ActiveFrame);
 }
 public void Delete(bool many){if(visible&&animated)DeskLife.Wake(this);dropAge=-1;React(many?Trick.Tumble:Trick.Skid);}
 public void Jump(){if(visible&&animated)DeskLife.Wake(this);React(Trick.Stretch);}
 public void Input(char c,bool changed,bool undo){
  if(visible&&animated)DeskLife.Wake(this);
  if(undo)dropAge=-1;
  React(undo?Trick.Sulk:changed?Trick.Stomp:c switch{
   ' '=>Trick.Stretch,'!'=>Trick.Startle,'?'=>Trick.Ponder,_=>Trick.Hop});
 }
 void Frame(){
  if(!visible||!focused()||!IsVisible){HidePet();return;}
  if(!SystemParameters.ClientAreaAnimation||!Store.P.Motion||!Motion){Refresh();return;}
  long now=Stopwatch.GetTimestamp();
  double dt=Math.Clamp(Stopwatch.GetElapsedTime(last,now).TotalSeconds,.001,idle>3?1.2:.085);last=now;
  if(idle>3&&!DeskLife.Editor&&!DeskLife.InField(this)&&hint==null){
   idle+=dt;
   Tempo(TimeSpan.FromMilliseconds(250));
   return;
  }
  var at=caret();
  if(!double.IsFinite(at.X)){
   if(++badFrames>4){dropAge=-1;Opacity=0;Tempo(TimeSpan.FromMilliseconds(75));}
   return;
  }
  badFrames=0;
  if(Opacity!=1)Opacity=1;
  Frames++;Step(at,dt);
  if(Mood!=published){published=Mood;BunnyTrip.Mood=published;}
  Tempo(idle<1.6||emotion>0||dropAge>=0?ActiveFrame:TimeSpan.FromMilliseconds(27));
  InvalidateVisual();
 }
 internal void Step(Point point,double dt){
  AdvanceScene(dt);
  double at=point.X;
  double row=Math.Clamp(point.Y,52,Math.Max(52,ActualHeight-3));
  if(Math.Abs(row-goalY)>5&&time>.4&&idle>.22)React(Trick.Stretch);
  goalY=row;
  emotion=Math.Max(0,emotion-dt);emoteAge+=dt;
  if(emotion==0)feeling=WordMood.None;
  for(double left=dt;left>0;left-=.008){
   double h=Math.Min(.008,left);
   vertical+=((goalY-y)*256-vertical*29)*h;
   y+=vertical*h;
  }
  time+=dt;age+=dt;idle+=dt;travel=Math.Max(0,travel-dt);
  effort=Math.Max(0,effort-dt*.42);
  double goal=Math.Clamp(at,23,Math.Max(23,ActualWidth-23));
  if(Math.Abs(goal-target)>3&&idle>.22&&time>.4)React(Trick.Stretch);
  target=goal;
  double gap=goal-x;
  if(Math.Abs(gap)>3)direction=Math.Sign(gap);
  if(travel>0){
   x=goal-direction*60*Math.Pow(travel/.36,2);
  }else{
   // A damped chase with bounded substeps after a slow layout pass.
   for(double left=dt;left>0;left-=.008){
    double h=Math.Min(.008,left);
    double k=effort>.55||Math.Abs(gap)>80?26:18;
    velocity+=((goal-x)*k*k-velocity*1.72*k)*h;
    x+=velocity*h;
   }
  }
  if(dropAge>=0){
   // Look back at the gag only while the user is still idle.
   if(dropAge<.8&&dropAge+dt>=.8&&idle>.7){
    face=Trick.Ponder;emotion=.94;emoteAge=0;
    direction=drop.X<x?-1:1;
   }
   if(dropAge<2&&dropAge+dt>=2&&idle>1.9){direction=-direction;trick=Trick.Stretch;age=0;}
   // Anchor once at takeoff. Discard the effect before a line change can put it over glyphs.
   if(dropAge<.16&&dropAge+dt>=.16){
    double spot=goal<=Gutter/2+1?Gutter/2:Math.Clamp(x-26*direction,12,Math.Max(12,ActualWidth-12));
    drop=new Point(spot,goal<=Gutter/2+1?Math.Max(22,row-33):row);
   }
   dropAge+=dt;
   if(dropAge>2.65||dropAge>=.16&&(drop.X>ActualWidth-10||drop.Y>ActualHeight||
    (goal>Gutter/2+1?Math.Abs(row-drop.Y)>3:Math.Abs(drop.Y-Math.Max(22,row-33))>3)))dropAge=-1;
  }
  phase+=dt*(10+Math.Min(14,Math.Abs(velocity)*.043));
  double jump=trick switch{Trick.Stretch=>15,Trick.Startle=>17,Trick.Stomp=>13,Trick.Skid=>5,Trick.Tumble=>12,Trick.Hop=>6,_=>0};
  double f=Clamp((age-.05)/(trick==Trick.Hop?.19:.33));
  double next=Math.Max(jump*4*f*(1-f),Math.Abs(velocity)>42?5*Math.Abs(Math.Sin(phase)):0);
  if(dropAge is >=0 and <.55)next=17*Math.Sin(Math.PI*Clamp((dropAge-.14)/.41));
  if(travel>0)next=Math.Max(next,11*Math.Sin(Math.PI*travel/.36));
  landing=Math.Max(0,landing-dt*6);
  if(air>.15&&next<=.15)landing=1;
  air=next;
  double angle=idle>29?54:trick==Trick.Startle&&age<.5?4:
   12+Math.Min(31,Math.Abs(velocity)*.24)+effort*16+landing*19;
  ears+=(angle-ears)*(1-Math.Exp(-dt*17));
 }
 static readonly Geometry Swirl=Geometry.Parse("M -7,0 C -12,0 -12,-7 -7,-8 C -9,-11 -6,-14 -3,-14 Q 0,-15 -2,-20 C 5,-19 7,-16 6,-13 Q 10,-12 8,-8 C 13,-6 12,0 7,0 Z");
 static readonly Geometry Grin=Geometry.Parse("M -3,-5 Q 0,-1 3,-5 Z");
 void DrawDrop(DrawingContext d){
  double t=dropAge-.16;
  double pop=Ease(t/.12)*(1-Ease((t-2.05)/.4));
  double bounce=Math.Sin(32*t)*Math.Exp(-7*t);
  d.PushOpacity(pop);
  d.PushTransform(new TranslateTransform(drop.X,drop.Y-8*(1-Ease(t/.17))));
  d.PushTransform(new ScaleTransform(pop*(1-.18*bounce),pop*(1+.28*bounce)));
  d.DrawEllipse(new SolidColorBrush(Color.FromArgb(40,76,45,24)),null,new Point(0,0),11,1.8);
  d.DrawGeometry(new SolidColorBrush(Color.FromRgb(151,83,45)),null,Swirl);
  d.DrawEllipse(new SolidColorBrush(Color.FromRgb(203,128,73)),null,new Point(1,-14),3,1.4);
  foreach(int i in new[]{-1,1})d.DrawEllipse(Brushes.White,null,new Point(4*i,-8),1.25,1.75);
  d.DrawGeometry(Brushes.White,null,Grin);
  d.Pop();d.Pop();d.Pop();
 }
 void DrawHint(DrawingContext d,double center,double floor){
   var label=new FormattedText("Tab   "+hint,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
    new Typeface("Segoe UI Semibold"),13,eye,VisualTreeHelper.GetDpi(this).PixelsPerDip){
    MaxTextWidth=Math.Max(90,ActualWidth-34),MaxLineCount=1,Trimming=TextTrimming.CharacterEllipsis};
   double width=label.Width+18;
   double left=Math.Clamp(center+26+width<ActualWidth?center+26:center-26-width,1,Math.Max(1,ActualWidth-width-1));
   double top=Math.Clamp(floor-37,0,Math.Max(0,ActualHeight-28));
   d.DrawRoundedRectangle(ink,null,new Rect(left,top,width,26),8,8);
   d.DrawText(label,new Point(left+9,top+4));
 }
 protected override void OnRender(DrawingContext d){
  if(!visible)return;
  if(!DeskLife.InField(this)){
   if(hint!=null)DrawHint(d,target,goalY);
   return;
  }
  Draws++;
  double sleep=Ease((idle-29)/1.2);
  double yawn=Math.Sin(Math.PI*Clamp((idle-10)/1.8));
  bool happy=feeling==WordMood.Smile,laugh=feeling==WordMood.Laugh;
  bool panic=feeling==WordMood.None&&face==Trick.Startle&&emotion>0;
  bool puzzled=feeling==WordMood.None&&face==Trick.Ponder&&emotion>0;
  bool sulk=emotion>0&&face==Trick.Sulk&&feeling==WordMood.None;
  bool skid=trick==Trick.Skid&&age<.42;
  bool flop=trick==Trick.Tumble&&age<.68;
  bool fast=effort>.55;
  double run=Clamp(Math.Abs(velocity)/100);
  double stride=Math.Sin(phase)*run;
  double squash=.21*landing+(age<.05?.14:0)+.13*sleep;
  if(dropAge is >=0 and <.2)squash+=.24*Math.Sin(Math.PI*dropAge/.2);
  if(laugh)squash+=.1*Math.Sin(emoteAge*20)*Cue(emoteAge,0,.2,1.3,1.64);
  double breath=Math.Sin(time*3.1)*(.025+.05*sleep);
  double tilt=sulk?14:puzzled?-17:skid?-18:flop?360*Ease(age/.5):stride*4;
  double size=.358;
  double center=Math.Clamp(x,19,Math.Max(19,ActualWidth-19));
  double floor=Math.Clamp(y,52,Math.Max(52,ActualHeight-3));
  // Keep the entire silhouette in the margin while editing a previous line.
  if(target<=Gutter/2+1)center=Gutter/2;
  else floor=Math.Max(floor,goalY);
  if(ShowScene(d,center,floor))return;
  if(laugh)floor-=4*Math.Abs(Math.Sin(emoteAge*10))*Cue(emoteAge,0,.2,1.3,1.64);
  if(scolding)center+=Math.Sin(emoteAge*15)*.9*Cue(emoteAge,0,.2,1.3,1.64);
  if(dropAge>=.16)DrawDrop(d);
  d.PushOpacity(animated?Ease((.36-travel)/.14):1);
  d.PushOpacity(.15);
  d.DrawEllipse(ink,null,new Point(center,floor),16-air*.38,1.9);d.Pop();
  double lift=Math.Min(air,Math.Max(0,Math.Min(12,floor-44)));
  At(d,center,floor-lift);
  d.PushTransform(new ScaleTransform((sulk?-1:1)*direction*size*(1+squash+.12*run),size*(1-squash+breath)));
  d.PushTransform(new RotateTransform(tilt,0,-38));
  void Link(double ax,double ay,double bx,double by,double r){
   var p=new Pen(ink,r*2){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
   d.DrawLine(p,new Point(ax,ay),new Point(bx,by));
  }
  DrawRabbit(d,run,stride,sleep,tilt,yawn,happy,laugh,panic,puzzled,sulk,skid,flop,fast);
  if(fast&&idle<1&&run>.2){
   d.PushOpacity(.65);Link(-52,-42,-62,-42,2);Link(-49,-54,-68,-54,2);d.Pop();
  }
  if(trick==Trick.Stomp&&age>.34&&age<1.17){
   double u=age-.34,b=Cue(u,0,.18,.58,.83);
   At(d,53,-80-9*u,0,b,b);Dot(d,leaf,0,0,13,13,fine);
   Mark(d,gleam,-6,0,-2,5);Mark(d,gleam,-2,5,7,-5);d.Pop();
  }
  if(sulk){
   double q=Cue(emoteAge,0,.25,1.06,1.48);
   if(q>0){
    At(d,-52,-75,0,q,q);
    d.DrawGeometry(null,Stroke(shade,4),PathOf("M-12 8 Q-12 -7 10 -7 L4 -13 M10 -7 L4 0"));d.Pop();
   }
  }
  if(trick==Trick.Stomp&&age>.36&&age<.65){
   d.PushOpacity(1-Clamp((age-.36)/.29));Link(47,-7,57,-19,2);Link(53,-4,68,-7,2);d.Pop();
  }
  d.Pop();d.Pop();d.Pop();
  if(hint!=null)DrawHint(d,center,floor);
  else if(sleep>.2||panic||puzzled){
   var label=sleep>.2?"z Z":panic?"!":"?";
   var glyph=new FormattedText(label,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
    new Typeface("Segoe UI Semibold"),11,ink,VisualTreeHelper.GetDpi(this).PixelsPerDip);
   double offset=sleep>.2?13:19;
   if(direction>0?center+offset+glyph.Width>ActualWidth:center-offset-glyph.Width<0)offset=-offset;
   double left=center+(direction>0?offset:-offset-glyph.Width);
   d.DrawText(glyph,new Point(Math.Clamp(left,0,Math.Max(0,ActualWidth-glyph.Width)),Math.Max(0,floor-(sleep>.2?41-3*Math.Sin(time*2):50))));
  }
  d.Pop();
 }
}

using System;
using System.Windows;
using System.Windows.Media;

enum Pastime { Watch, Hop, Snack, Groom, Read, Nap, Butterfly, Help }

sealed partial class Bunny {
 static Geometry PathOf(string path){var g=Geometry.Parse(path);g.Freeze();return g;}
 static Pen Stroke(Brush b,double w){
  var pen=new Pen(b,w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
  pen.Freeze();return pen;
 }
 static readonly Brush plum=Accent(43,27,83),fur=Accent(106,79,222),shade=Accent(74,49,164),
  lilac=Accent(170,144,255),milk=Accent(255,249,234),blush=Accent(255,145,151),earPink=Accent(255,171,174),
  coral=Accent(237,99,66),gold=Accent(255,194,44),leaf=Accent(65,186,123),blue=Accent(56,180,185),
  shadow=Accent(223,211,237),page=Accent(255,228,175);
 static readonly Pen edge=Stroke(plum,3.8),fine=Stroke(plum,2.7),detail=Stroke(plum,1.9),
  halo=Stroke(milk,6.8),gleam=Stroke(milk,2.9),light=Stroke(lilac,3),coralPen=Stroke(coral,2.6),green=Stroke(leaf,5);
 static readonly Geometry
  crown=PathOf("M-35 3 C-35 -20 -19 -29 1 -29 C21 -29 34 -16 34 1 C43 16 28 27 3 27 C-21 27 -40 21 -35 3Z"),
  maskFace=PathOf("M-26 8 C-27 -6 -17 -14 -7 -12 C-2 -12 3 -8 6 -5 C13 -15 26 -15 30 1 C42 16 22 24 4 24 C-14 24 -26 18 -26 8Z"),
  tallEar=PathOf("M-7 0 C-11 -14 -17 -43 -6 -49 C9 -57 14 -35 9 -15 L6 1Z"),
  inner=PathOf("M-4 -5 C-9 -28 -9 -43 -3 -43 C4 -44 6 -27 3 -6Z"),
  smile=PathOf("M-8 0 Q-4 5 0 0 Q4 5 8 -1"),
  snoot=PathOf("M-4 -1 Q-4 -3 0 -3 Q5 -3 4 -1 L1 2 Q0 3 -1 2Z"),
  closed=PathOf("M-5 0 Q0 4 5 0"),joy=PathOf("M-5 1 Q0 -5 5 1"),
  body=PathOf("M-33 -16 C-35 -38 -17 -49 5 -46 C20 -44 27 -27 20 -13 C14 2 -29 3 -33 -16Z"),
  bib=PathOf("M-16 -32 Q0 -17 22 -32 L13 -16 Q11 -13 7 -14Z"),
  scarfEnd=PathOf("M-9 -29 Q-37 -40 -48 -30 L-41 -25 L-47 -19 Q-32 -24 -10 -22Z");
 static void At(DrawingContext d,double x,double y,double angle=0,double sx=1,double sy=1){
  double a=angle*Math.PI/180,c=Math.Cos(a),s=Math.Sin(a);
  d.PushTransform(new MatrixTransform(c*sx,s*sx,-s*sy,c*sy,x,y));
 }
 static void Dot(DrawingContext d,Brush b,double x,double y,double rx,double ry,Pen p=null)=>
  d.DrawEllipse(b,p,new Point(x,y),rx,ry);
 static void Mark(DrawingContext d,Pen p,double a,double b,double x,double y)=>d.DrawLine(p,new Point(a,b),new Point(x,y));
 static void Ear(DrawingContext d,double x,double y,double angle,bool far){
  At(d,x,y,angle,far?.92:1,far?.93:1);
  d.DrawGeometry(far?shade:fur,edge,tallEar);
  d.DrawGeometry(far?blush:earPink,null,inner);
  if(!far)Mark(d,light,-9,-34,-7,-43);
  d.Pop();
 }
 static void Paw(DrawingContext d,double x,double y,double a,bool far=false){
  At(d,x,y,a);Dot(d,far?shade:fur,0,0,9,6.6,fine);
  Dot(d,far?shadow:milk,3.6,.6,3.9,4.1);d.Pop();
 }
 internal const double NapCycle=3.6;
 internal void PaintFree(DrawingContext d,Excursion e,double cx,double floor){
  double t=e.Age;
  double cycle=t*(2*Math.PI/NapCycle);
  time=e.Act==Pastime.Nap?Math.Sin(cycle)*.44:e.Clock;
  phase=e.Act==Pastime.Nap?cycle/.82:e.Clock*12;
  double nap=e.Act==Pastime.Nap?Ease(t/.85):0;
  double yaw=e.Act==Pastime.Nap?Math.Sin(Math.PI*Clamp(t/1.05)):0;
  bool loved=e.Loved&&t<1.64;
  emoteAge=t;
  double bounce=e.Jump?Math.Sin(Math.PI*Clamp((t-.08)/.38)):0;
  double rise=e.Flight;
  double anticipation=e.Flying?Math.Sin(Math.PI*Clamp(t/(e.Duration*.12))):0;
  double release=e.Dropping?Ease(t/.185):0;
  double carry=Ease(e.Carry)*(1-release);
  double angle=e.Swing*(1-release);
  double settle=.19*e.Landing+.15*anticipation;
  if(e.Dropping)settle+=Ease(e.Carry)*(.105*Cue(t,.12,.195,.205,.30)-.028*Cue(t,.25,.32,.33,.42));
  if(e.Jump)settle+=.16*(Cue(t,0,.06,.08,.15)+Cue(t,.4,.47,.49,.63));
  double size=.742*e.Scale;
  air=rise*14;
  ears=13+nap*51+e.Landing*28+rise*39+Math.Sin(e.Act==Pastime.Nap?cycle*2:e.Clock*3.1)*4;
  ears+=carry*(17+4*Math.Sin(time*5))+angle*.6;
  if(loved)ears+=24*Cue(t,0,.28,1.3,1.64);
  double breath=(.025+.032*nap)*Math.Sin(e.Act==Pastime.Nap?cycle:time*3.2);
  // A small ear flick in the middle of a longer breath.
  ears+=nap*13*Math.Pow(Math.Max(0,Math.Cos(cycle-3.1)),24);
  if(e.Act==Pastime.Hop){
   double ground=(e.From.Y+(e.To.Y-e.From.Y)*Ease((t/e.Duration-.09)/.91)-e.Feet.Y)/e.Dpi;
   if(ground>=0&&ground<28){
    d.PushOpacity(.18*(1-Ease(ground/28)));
    Dot(d,plum,cx,floor+ground,22-10*rise,3);d.Pop();
   }
  }
  if(e.Landing>0&&!e.Flying){
   double u=1-e.Landing;
   d.PushOpacity(e.Landing*.52);
   for(int side=-1;side<=1;side+=2)for(int k=0;k<3;k++)
    Dot(d,lilac,cx+side*(28+u*(13+k*7)),floor-2-(5+5*k)*Math.Sin(u*Math.PI),6-4*u,4-3*u);
   d.Pop();
  }
  if(!e.Flying){
   d.PushOpacity(.2*(1-carry));Dot(d,plum,cx,floor+1,30+breath*22,4);d.Pop();
  }
  if(angle!=0)d.PushTransform(new RotateTransform(angle,cx+e.Grip.X,floor+e.Grip.Y));
  At(d,cx,floor-16*bounce,rise*(e.To.Y>e.From.Y?10:-12)*e.Facing,
   size*(1+settle+.1*rise-.38*nap*breath)*e.Facing,size*(1+breath-settle-.08*nap));
  DrawRabbit(d,rise+bounce,Math.Sin(e.Clock*12)*(rise+bounce),nap,0,yaw,loved,false,carry>.28||e.Act==Pastime.Help,
   e.Act==Pastime.Butterfly&&t<.45,false,false,false,false,e.Act,t,carry);
  if(nap>.65){
   for(int i=0;i<2;i++){
    double u=(t/NapCycle+.5*i)%1;
    d.PushOpacity(Math.Sin(u*Math.PI));
    At(d,40+11*u,-39-45*u,-14*e.Facing,e.Facing*(.6+u),.6+u);
    void Z(Pen pen){Mark(d,pen,0,-10,9,-10);Mark(d,pen,9,-10,0,0);Mark(d,pen,0,0,9,0);}
    Z(halo);Z(edge);
    d.Pop();d.Pop();
   }
  }
  d.Pop();
  if(angle!=0)d.Pop();
 }
 void DrawRabbit(DrawingContext d,double run,double stride,double sleep,double tilt,double yawn,
  bool happy,bool laugh,bool panic,bool puzzled,bool sulk,bool skid,bool flop,bool fast,
  Pastime act=Pastime.Watch,double beat=0,double carry=0){
  bool snack=act==Pastime.Snack,wash=act==Pastime.Groom,scout=act==Pastime.Watch&&beat>0;
  double beatBite=(beat-.42)/.88,part=beatBite-Math.Floor(beatBite);
  double bite=snack&&beatBite>=0&&beatBite<4?Cue(part,0,.32,.5,.92):0;
  double nibble=snack&&beatBite>=0&&beatBite<4?Cue(part,.28,.4,.46,.58):0;
  double gulp=snack?Cue(beat,3.8,4.14,4.28,4.75):0;
  double groom=wash?Cue(beat,.12,.57,2.4,2.96):0;
  double shake=wash?Math.Sin(beat*27)*Cue(beat,2.9,3.05,3.39,3.73):0;
  double glance=scout?Cue(beat,.48,.76,1.53,1.97)-Cue(beat,2.2,2.55,3.76,4.3):0;
  double listen=scout?Cue(beat,.25,.49,1.56,2)+Cue(beat,2,2.35,3.8,4.32):0;
  double reaction=(happy||laugh||scolding)?Cue(emoteAge,0,.28,1.3,1.64):0;
  bool reading=act==Pastime.Read;
  double pageTime=beat%2.5;
  double scan=Ease((pageTime%.7)/.54)*(1-Ease((pageTime%.7-.54)/.16));
  double look=pageTime<1.4?-2.8+5.6*scan:-2.8+5.6*Ease((pageTime-1.4)/.2)*(1-Ease((pageTime-1.62)/.54));
  double dip=reading?4*Ease((pageTime-.24)/1.1)-5*Math.Sin(Math.PI*Ease((pageTime-1.35)/.8))-4*Ease((pageTime-1.35)/.3):0;
  bool watch=act==Pastime.Butterfly;
  double uFlight=(beat-.06)*2*Math.PI/5;
  double peep=watch?.76*Math.Sin(2*uFlight)+.32*Math.Cos(3*uFlight):0;
  double leap=Clamp(air/11),kick=run*11+leap*6;
  double head=6+run*10+sleep*4,hy=-52+sleep*16+3*stride+(reading?4:0)+nibble*2+groom*3;
  double nod=tilt*.38+Math.Sin(time*2.7)*1.6+(puzzled?-9:0)+(reading?7:0)-peep*10;
  head+=glance*6+shake*3;hy+=3*bite-4*gulp-3*listen+groom*Math.Sin(beat*9)*2;
  nod+=glance*11+groom*6*Math.Sin(beat*4.5)+shake*12+4*bite-8*gulp+
    reaction*(happy?-9:laugh?Math.Sin(emoteAge*10)*10:7);
  if(reading){hy=-55+dip;head+=look*.47;nod=2+look*.85+dip*.66;}
  double a=ears+sleep*7+Math.Sin(time*4.6)*3;
  a+=8*shake-10*listen+9*gulp+reaction*(scolding?15:-8);
  double tailY=-20+Math.Sin(phase*.82)*3+sleep*7;
  Dot(d,milk,-34-run*3,tailY,10,10,edge);
  Dot(d,shadow,-30,tailY+3,6,5);
  double wiggle=carry*Math.Sin(time*6);
  At(d,14+kick*.78-stride*8-4*carry,-7-leap*8-stride*4+10*carry+wiggle, -8+stride*16+32*carry);
  Dot(d,shade,0,0,14,6.5,edge);d.Pop();
  {
   At(d,0,0,8*stride+Math.Sin(time*5)*3,1+run*.24,1);
   d.DrawGeometry(gold,fine,scarfEnd);d.Pop();
  }
  At(d,-2,0,0,1+sleep*.13,1-sleep*.29);
  d.DrawGeometry(fur,edge,body);
  Dot(d,milk,5,-18,14,11);
  Dot(d,shade,-19,-17,12,10);
  d.DrawGeometry(gold,fine,bib);
  d.Pop();
  At(d,-17-kick+stride*9,-7-leap*5+Math.Min(0,5*stride)+8*carry-wiggle,-7-stride*19-17*carry);
  Dot(d,fur,0,0,15,7,edge);Dot(d,milk,7,.2,6,4.4);d.Pop();
  double tuck=Ease(sleep/.72);
  if(!reading&&!wash&&!happy){
   At(d,18+kick*.5+14*tuck,-16-leap*8+stride*7+10*tuck+6*carry,0,1+.16*tuck,1-.16*tuck);
   Paw(d,0,0,skid?-65:-30+31*tuck,true);d.Pop();
  }
  void FrontPaw(){
   At(d,-6+run*6-10*stride+13*tuck,-17+11*tuck+6*carry-(skid?12:0)-leap*4,0,1+.27*tuck,1-.18*tuck);
   Paw(d,0,0,28-stride*33-31*tuck);d.Pop();
  }
  if(sleep>0)FrontPaw();
  At(d,head,hy,nod);
  Ear(d,11,-18,-a*.66+16+7*Math.Sin(time*3.1)+sleep*8+glance*16,true);
  Ear(d,-12,-17,-a-12-10*leap-groom*25-22*reaction*(scolding?1:0)-glance*10,false);
  d.DrawGeometry(fur,edge,crown);
  At(d,1,1,0,1,.98);d.DrawGeometry(milk,null,maskFace);d.Pop();
  Mark(d,light,-23,-17,-15,-21);
  Dot(d,lilac,-9,-23,2,1.6);
  double blink=1-Ease((Math.Abs(time%4.17-3.98)-.028)/.055);
  double gaze=scout?1+glance*2.9:snack?2:watch?2.45+.7*Math.Cos(2*uFlight):reading?look:1.1;
  bool shut=happy||laugh||sulk||sleep>.42||yawn>.3||groom>.38||gulp>.45||Math.Abs(shake)>.1||blink>.76;
  bool big=listen>.22||panic||puzzled||watch||fast;
  for(int side=-1;side<=1;side+=2){
   double ex=side<0?-8:22,ey=side<0?2:1;
   Dot(d,blush,ex+side*3,ey+8,side<0?6.4:4,3);
   At(d,ex,ey,scolding?side*-21:0,side<0?1:.86,1);
   if(shut){
    d.DrawGeometry(null,fine,happy||laugh||groom>.38?joy:closed);
   }else{
    double tall=big?7.4:reading?5.1:5.7;
    At(d,gaze,snack?2:reading?3+dip*.19:watch?-1.35-peep:0,0,1,Math.Max(.14,1-blink));
    Dot(d,plum,0,0,big?5.1:4.3,tall);
    Dot(d,Brushes.White,1.1,-tall*.45,1.65,1.65);
    d.Pop();
    if(scolding)Mark(d,fine,-5,-9,5,-9);else if(!big&&!reading&&!snack&&!scout)Mark(d,fine,-5,-4,6,-4);
    if(puzzled&&side<0)Mark(d,fine,-5,-10,3,-13);
   }
   d.Pop();
  }
  if(reading)Specs(d,dip*.27);
  At(d,9,8);
  d.DrawGeometry(plum,null,snoot);
  if(yawn>.05||laugh||panic||scolding||nibble>.32){
   double ry=yawn>.05?2+5*yawn: laugh?5:3.4;
   Dot(d,plum,0,ry+1,4.9,ry);
   Dot(d,blush,0,ry*1.52+1,3.1,ry*.4);
  }else if(sulk)Mark(d,fine,-3,6,3,5);
  else{At(d,0,2);d.DrawGeometry(null,detail,smile);d.Pop();}
  d.Pop();d.Pop();
  if(reading){
   ReadBook(d,pageTime,dip);
  }else if(snack){
   double r=nod*Math.PI/180;
   Snack(d,beat,bite,nibble,gulp,head+9*Math.Cos(r)-13*Math.Sin(r),hy+9*Math.Sin(r)+13*Math.Cos(r));
  }else if(wash){
   Wash(d,beat,groom);
  }else if(happy||laugh||scolding){
   Feel(d,emoteAge,happy,laugh);
  }else if(yawn>.01&&sleep==0){
   Reach(d,-10,-17,-6+15*yawn,-17-16*yawn,-50*yawn);
  }else if(trick==Trick.Ponder&&puzzled){
   Reach(d,-10,-17,6,-26,-55);
  }else if(sleep==0){
   FrontPaw();
  }

  if(watch)Butterfly(d,beat);
 }
 static readonly Brush binding=Accent(25,118,144),turquoise=Accent(40,175,179),endpaper=Accent(237,177,104);
 static readonly Geometry
  pageFold=PathOf("M2 -22 Q12 -28 26 -28"),coverLight=PathOf("M-30 -23 Q-14 -22 -2 -16 L-2 2 Q-13 -3 -29 -4Z"),
  covers=PathOf("M0 5 Q-12 -1 -31 -2 L-32 -25 Q-17 -25 0 -18 Q17 -25 32 -25 L31 -2 Q14 -2 0 5Z"),
  leaves=PathOf("M0 -16 Q-12 -21 -30 -22 L-29 -30 Q-12 -31 0 -23 Q12 -31 29 -30 L30 -22 Q12 -21 0 -16Z"),
  moon=PathOf("M-12 -17 C-21 -20 -25 -7 -16 -6 Q-10 -5 -9 -11 C-15 -6 -20 -15 -12 -17Z"),
  ribbon=PathOf("M0 0 L6 0 L6 11 L3 8 L0 11Z");
 static readonly Pen rim=Stroke(plum,2.1),crease=Stroke(endpaper,1.3);
 static void Specs(DrawingContext d,double lean){
  At(d,0,lean);
  Mark(d,rim,-32,-3,-19,1);Mark(d,rim,1,3,12,3);
  foreach(int i in new[]{-8,22}){
   d.DrawEllipse(null,rim,new Point(i,3),10.2,10.2);
   Mark(d,gleam,i-6,1,i-4,-2);
  }
  d.Pop();
 }
 static void ReadBook(DrawingContext d,double t,double nod){
  double turn=Ease((t-1.6)/.64),lift=Math.Sin(Math.PI*turn);
  double reach=Ease((t-1.27)/.32)*(1-Ease((t-1.76)/.29));
  double release=Math.Sin(Math.PI*Ease((t-1.76)/.29));
  double angle=turn*Math.PI;
  At(d,10,-6+nod*.5+Math.Sin(t*2*Math.PI/2.5)*.8,1.8*Math.Sin(t*2*Math.PI/2.5)-3*lift);
  At(d,13,-2,7*Math.Sin(t*4*Math.PI/2.5)+15*lift);
  d.DrawGeometry(coral,whisker,ribbon);d.Pop();
  d.DrawGeometry(endpaper,rim,leaves);
  At(d,0,-1.7,0,.98,1);
  d.DrawGeometry(milk,whisker,leaves);d.Pop();
  for(int s=-1;s<=1;s+=2){
   At(d,0,0,0,s,1);
   d.DrawGeometry(null,crease,pageFold);
   d.Pop();
  }
  double tipX=28*Math.Cos(angle),tipY=-31-10*lift;
  if(turn>0&&turn<1){
   double curl=lift*12,back=12*Math.Cos(angle);
   var leaf=new StreamGeometry();
   using(var g=leaf.Open()){
    g.BeginFigure(new Point(0,-24),true,true);
    g.BezierTo(new Point(back+curl,-32-13*lift),new Point(tipX+curl,-31-9*lift),new Point(tipX,tipY),true,false);
    g.QuadraticBezierTo(new Point(tipX-curl,-18-lift*8),new Point(tipX*.72-curl,-8),true,false);
    g.LineTo(new Point(0,-5),true,false);
   }
   d.DrawGeometry(turn<.47?milk:page,whisker,leaf);
  }
  d.DrawGeometry(binding,edge,covers);
  d.DrawGeometry(turquoise,null,coverLight);
  Mark(d,rim,0,-17,0,3);
  Mark(d,gleam,5,-12,5,-8);Mark(d,gleam,5,-4,5,-3);
  d.DrawGeometry(gold,null,moon);
  Dot(d,milk,-24,-17,1.2,1.2);Dot(d,milk,-8,-11,1.2,1.2);
  Paw(d,-31,-10,55);
  double px=32+(Math.Max(12,tipX)-29)*reach+2*release,py=-10+(tipY+20)*reach+5*release;
  if(reach>0){
   var arm=new Point(31,-10);var grip=new Point(px,py);
   d.DrawLine(Stroke(plum,14),arm,grip);
   d.DrawLine(Stroke(shade,10),arm,grip);
  }
  Paw(d,px,py,-53-40*reach,true);
  d.Pop();
 }
 static readonly Geometry upperWing=PathOf("M0 1 C2 -7 10 -16 17 -16 Q21 -16 19 -10 C18 -4 15 1 11 2 L2 4Z");
 static readonly Geometry lowerWing=PathOf("M1 0 C8 -2 17 -1 15 6 Q14 10 11 10 C9 15 3 12 1 6Z");
 static readonly Geometry sunWing=PathOf("M2 0 Q7 -11 15 -13 Q13 -3 8 -1 L2 1Z");
 static readonly Geometry roseWing=PathOf("M2 3 Q7 0 12 2 C14 6 10 9 7 9 Q4 9 2 3Z");
 static readonly Geometry feeler=PathOf("M0 -3 Q-1 -10 -4 -13 M0 -3 Q1 -10 4 -13");
 static readonly Brush poppy=Accent(246,83,60),apricot=Accent(255,154,40);
 static readonly Pen whisker=Stroke(plum,1.35);
 static void Butterfly(DrawingContext d,double beat){
  double t=beat*2*Math.PI/5;
  double beatPhase=17*t+1.6*Math.Sin(3*t)+.7*Math.Sin(5*t);
  double open=.5+.5*Math.Cos(beatPhase);
  double bank=.64*Math.Sin(2*t+.45)+.2*Math.Cos(3*t);
  double x=87+19*Math.Cos(2*t)+7*Math.Sin(3*t);
  double y=-78-17*Math.Sin(2*t)-8*Math.Cos(3*t)+1.4*Math.Sin(beatPhase-.4);
  At(d,x,y,-10+19*Math.Sin(2*t)+6*Math.Cos(3*t),1.1,1.1);
  void Wing(int side){
   double w=.29+.71*open;
   double turn=side*bank;
   double width=w*(.87+.13*turn)+.12*turn;
   d.PushTransform(new MatrixTransform(side*width,-.28*(1-open),0,1,0,0));
   d.DrawGeometry(plum,null,lowerWing);
   d.DrawGeometry(poppy,null,roseWing);
   Dot(d,milk,9,5,1.65,1.65);
   d.DrawGeometry(plum,null,upperWing);
   d.DrawGeometry(apricot,null,sunWing);
   Dot(d,gold,9,-7,2.1,2.55);
   Dot(d,milk,16.9,-12,1.24,1.24);
   Dot(d,milk,15.2,-7.7,1.12,1.12);
   Dot(d,milk,13,-4.1,.94,.94);
   d.Pop();
  }
  Wing(-1);Wing(1);
  d.DrawGeometry(null,whisker,feeler);
  foreach(int i in new[]{-1,1})Dot(d,plum,i*4,-13,1.14,1.14);
  Dot(d,plum,0,2,1.95,6.8);
  Dot(d,plum,0,-3.3,2.6,2.6);
  d.Pop();
 }
}

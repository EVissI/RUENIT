using System;
using System.Windows;
using System.Windows.Media;
using static System.Math;
sealed partial class Bunny {
 static readonly Geometry
  browArc=PathOf("M-4 0 Q0 -1.6 4 0"),
  planeA=PathOf("M-18 -10 L21 0 -12 7 -6 0Z"),
  planeB=PathOf("M-6 0 L21 0 -3 12Z"),
  planeC=PathOf("M-3 12 L3 5 21 0Z"),
  cup=PathOf("M-16 -9 Q-16 13 -6 14 L7 14 Q16 13 16 -9Z"),
  tinyHeart=PathOf("M0 5 C-14 -4 -4 -9 0 -4 C5 -10 13 -3 0 5"),
  bead=PathOf("M0 -9 C-1 -5 -11 4 -4 8 Q0 11 4 8 C10 4 2 -6 0 -9"),
  spirit=PathOf("M-10 -4 Q-16 -11 -13 -17 Q-10 -21 -5 -12 L-3 -9 L2 -9 Q4 -22 9 -20 Q13 -18 8 -7 C21 4 9 14 -5 19 Q-3 13 -9 9 Q-16 4 -10 -4Z");
 static readonly Brush mintCup=Accent(44,190,177),roast=Accent(108,51,43),ice=Accent(111,216,255),foam=Accent(255,244,208);
 static readonly Pen wisp=Stroke(Accent(158,140,196),1.85);
 internal static void MoodFilm(DrawingContext d,RabbitAct act,double t){
  double pi=PI,tau=2*pi,w=t*tau/5;
  double E(double a,double b)=>Ease((t-a)/(b-a));
  double Hold(double a,double b,double c,double e)=>E(a,b)*(1-E(c,e));
  double B(double a,double b)=>Sin(pi*E(a,b));
  bool chase=act==RabbitAct.Chase,nerves=act==RabbitAct.Nerves,cafe=act==RabbitAct.Coffee,done=act==RabbitAct.Overwhelmed;
  double run=chase?Hold(.48,1.02,2.52,2.94):0;
  double jump=chase?B(2.42,3.14):0;
  double stop=chase?Hold(2.91,3.14,3.34,3.95):0;
  double stride=Sin((t-1)*tau*3.1),push=run*(1-jump);
  double fear=nerves?Hold(.49,1.14,3.12,3.65):0;
  double flinch=nerves?B(3.13,3.57):0;
  double sigh=nerves?B(3.58,4.87):0;
  double twitch=Sin(t*46)*fear;
  double sip=cafe?Hold(1.09,1.65,2.51,3.04):0;
  double hot=cafe?B(.28,1.09):0;
  double lick=cafe?B(3.68,4.26):0;
  double froth=cafe?Hold(2.55,2.81,3.87,4.04):0;
  double flop=done?Hold(.74,1.08,3.91,4.32):0;
  double spring=done?B(4.05,4.58):0;
  double dread=done?B(.05,.81):0;
  double bounce=done?B(1.08,1.34):0;
  double h=jump*34+push*Abs(stride)*8+flinch*21+spring*22+bounce*5;
  double squat=chase?.17*B(.33,.79)+.18*B(3.05,3.4):nerves?.13*B(3.47,3.79):done?.21*B(1,1.33)+.12*B(4.48,4.8):0;
  double dx=chase?-38+55*E(.63,2.99)+18*jump+9*stop-55*E(3.62,4.92):nerves?twitch*1.35:cafe?-10:0;
  double pace=chase?B(3.62,4.92):0;
  h+=pace*7*Abs(Sin(t*15));
  d.PushOpacity(.15);Dot(d,plum,dx,0,38+flop*12-h*.46,4-h*.05);d.Pop();
  At(d,dx,-h,0,1+squat,1-squat);
  double tilt=4*Sin(w)+10*run-18*jump-17*stop+3*twitch-9*flinch+6*sigh+6*hot-13*sip+8*flop-8*spring;
  double headX=4+run*10+jump*9-9*stop+3*fear+6*hot-3*sip+12*flop;
  double headY=-53+1.5*Cos(2*w)+4*run-5*jump+3*twitch+5*fear+6*sigh-4*sip+5*hot+25*flop-6*dread;
  double droop=49*run+16*jump+24*stop+22*fear+27*sigh+58*flop-15*dread;
  double flap=push*stride*11+4*twitch+13*spring;
  double step=push*stride+pace*Sin(t*15);
  Dot(d,milk,-34-run*9-flop*9,-19+step*4+flop*4,10,10,edge);
  void Foot(double x,double y,double angle,bool far){
   At(d,x,y,angle);Dot(d,far?shade:fur,0,0,14,6.6,edge);
   Dot(d,far?shadow:milk,7,0,4.7,4.1);d.Pop();
  }
  Foot(15+step*14+18*stop-15*jump,-7-Abs(step)*6-12*jump,-9-20*step-23*stop,true);
  At(d,-2-8*flop,0,0,1+.28*flop,1-.42*flop);
  d.DrawGeometry(fur,edge,body);Dot(d,milk,5,-18,14,11);Dot(d,shade,-19,-17,12,10);
  d.DrawGeometry(gold,fine,bib);d.Pop();
  Foot(-17-step*14-17*jump-13*flop,-7-Max(0,-step)*9-14*jump,-7+step*28+24*jump,false);
  if(chase){
   // The knot and both roots share the collar's shoulder point.
   At(d,-21,-30);
   double flex=push*Sin(t*12-.5)*4+2*Sin(w*2)+stop*8;
   double tip=-31-13*run-5*jump;
   double fall=13-17*run-6*jump+flex;
   var fabric=new StreamGeometry();
   using(var g=fabric.Open()){
    g.BeginFigure(new Point(1,-4),true,true);
    g.BezierTo(new Point(-12,-7),new Point(tip+14,fall-9),new Point(tip,fall-6),true,false);
    g.LineTo(new Point(tip+6,fall),true,false);
    g.LineTo(new Point(tip+2,fall+6),true,false);
    g.BezierTo(new Point(tip+18,fall+3),new Point(-9,6),new Point(1,4),true,false);
   }
   d.DrawGeometry(gold,fine,fabric);
   Dot(d,gold,0,0,6,5,fine);
   d.Pop();
  }
  void Arm(double x,double y,double a,bool far){
   double from=far?19:-12+14*jump;
   Mark(d,Stroke(plum,14),from,-16,x,y);Mark(d,Stroke(far?shade:fur,10),from,-16,x,y);
   Paw(d,x,y,a,far);
  }
  if(chase)Arm(23+13*step+25*jump,-16-10*step-12*jump,-40,true);
  if(done){Paw(d,24+17*flop,-18+12*flop,-25,true);Paw(d,-10+19*flop,-17+11*flop,20);}
  At(d,headX,headY,tilt,1+.04*flop,1-.09*flop);
  Ear(d,11,-18,7-1.08*droop+flap+6*Sin(2*w)+flop*134,true);
  Ear(d,-12,-17,-24-droop+flap+5*Sin(3*w)-17*B(.12,.48),false);
  d.DrawGeometry(fur,edge,crown);d.DrawGeometry(milk,null,maskFace);
  Mark(d,light,-23,-17,-15,-21);Dot(d,lilac,-9,-23,2,1.6);
  double glance=nerves?2.45*(Hold(.22,.31,.71,.83)-Hold(.8,.94,1.49,1.62)+Hold(1.56,1.69,2.12,2.24)-Hold(2.25,2.34,2.86,3)):chase?1.8:0;
  double close=Max(B(.04,.23),B(4.62,4.8));
  close=Max(close,Max(sigh,Max(flop,Max(sip,stop))));
  for(int s=-1;s<=1;s+=2){
   double ex=s<0?-8:22;
   Dot(d,blush,ex+s*3,10,5.6+froth,3.2);
   At(d,ex,2,0,s,1);
   if(close>.82){
    d.DrawGeometry(null,fine,cafe?joy:closed);
   }else{
    double tall=5.4+fear*2+flinch*2+dread*2+2*jump;
    double pupil=1-.42*fear-.43*dread;
    double gy=chase?-2+stop*2:cafe?2.5:done?-dread*2:0;
    At(d,glance*s,gy,0,pupil,pupil*(1-close));
    Dot(d,plum,0,0,4.6,tall);Dot(d,Brushes.White,s*-1.1,-2,1.6,1.6);d.Pop();
   }
   double stress=Max(fear,dread);
   double focus=chase?run*(1-jump):0;
   double brow=Max(stress,focus)*(1-close);
   if(brow>.01){
    // Local X points outward on both sides. Keep the brow above the lid.
    double by=-9.2-1.8*focus-.55*stress;
    d.PushOpacity(brow);At(d,0,by,22*stress-18*focus,1,1);
    d.DrawGeometry(null,fine,browArc);d.Pop();d.Pop();
   }
   d.Pop();
  }
  At(d,9,8);d.DrawGeometry(plum,null,snoot);
  if(lick>0){Dot(d,plum,0,6,4.7,2.4+lick*1.1);}else if(hot>.2||flinch>.1||sigh>.1||dread>.25||spring>.13||jump>.1){
   Dot(d,plum,0,6,3.4,3.7+flinch*2);
  }else if(fear>.13){Mark(d,detail,-4,5,-1,3);Mark(d,detail,-1,3,2,5);Mark(d,detail,2,5,5,3);}
  else if(flop>.5){Mark(d,detail,-4,5,4,5);}
  else{At(d,0,2);d.DrawGeometry(null,detail,smile);d.Pop();}
  if(froth>0){
   At(d,5.6,4.3,0,froth,froth);
   Dot(d,foam,1,0,4.3,2.6,Stroke(endpaper,1.15));
   Dot(d,Brushes.White,3,-1,1.45,1.45);d.Pop();
  }
  if(lick>0){
   double curl=E(3.79,4.01);
   double tx=lick*(1+7*curl),ty=6+lick*(5-8*curl);
   var tongue=new StreamGeometry();
   using(var g=tongue.Open()){
    g.BeginFigure(new Point(0,6),false,false);
    g.QuadraticBezierTo(new Point(tx*.8,6+lick*6),new Point(tx,ty),true,false);
   }
   d.DrawGeometry(null,Stroke(plum,7*lick),tongue);
   d.DrawGeometry(null,Stroke(earPink,4.5*lick),tongue);
  }
  d.Pop();
  if(nerves){
   double rain=Hold(1.2,1.7,3.07,3.5),fly=E(3.09,3.55);
   if(rain>0){At(d,-26-25*fly,-12+19*E(1.4,3.14)-35*fly,-20*fly,rain,rain);
    d.DrawGeometry(ice,detail,bead);Mark(d,gleam,-2,2,-2,4);d.Pop();}
  }
  d.Pop();
  if(chase){
   Arm(-8-14*step+35*jump+14*stop,-16+6*step-9*jump,30-50*jump,false);
   double u=E(.01,.71);
   double px=-181+u*195+E(.71,2.52)*66+E(2.53,4.12)*96;
   double py=-101-29*Sin(t*2.7)-10*Sin(t*4.8);
   At(d,px-dx,py+h,-14*Cos(t*2.7)-9*Cos(t*4.8));
   d.DrawGeometry(ice,fine,planeB);d.DrawGeometry(milk,fine,planeA);d.DrawGeometry(turquoise,detail,planeC);
   Mark(d,detail,-6,0,17,0);d.Pop();
  }
  if(nerves){
   double hug=Hold(.32,.97,3.1,3.38),fidget=Sin(32*t)*hug;
   Arm(22-4*hug+13*flinch,-15-15*hug+fidget-15*flinch,-46,true);
   Arm(-7+13*hug-14*flinch,-16-13*hug-fidget-15*flinch,-30*hug,false);
  }
  if(cafe){
   double angle=-20*sip+Sin(2*w)*1.3;
   double ca=Cos(angle*pi/180),sa=Sin(angle*pi/180);
   double ct=Cos(tilt*pi/180),st=Sin(tilt*pi/180);
   double mx=headX+9*ct-13*st,my=headY+9*st+13*ct;
   double cx=24*(1-sip)+(mx+5*ca-9*sa)*sip;
   double cy=(-16+hot*2)*(1-sip)+(my+5*sa+9*ca)*sip;
   double handleX=cx+19*ca,handleY=cy+19*sa;
   Arm(handleX,handleY,-64,true);
   At(d,cx,cy,angle);
   for(int k=0;k<2;k++){
    double v=(t*.8+.5*k)%1;
    d.PushOpacity((1-Ease(sip*2.7))*Sin(v*pi)*.76);
    var curl=new StreamGeometry();
    using(var g=curl.Open()){
     double x=6+6*k+v*(14+hot*24),y=-13-22*v;
     g.BeginFigure(new Point(x,y),false,false);
     g.BezierTo(new Point(x+8,y-5),new Point(x+1+15*hot,y-9),new Point(x+8+20*hot,y-15),true,false);
    }
    d.DrawGeometry(null,wisp,curl);d.Pop();
   }
   Dot(d,mintCup,17,0,9,8,fine);Dot(d,milk,17,0,5,4,detail);
   d.DrawGeometry(mintCup,fine,cup);
   Dot(d,milk,0,-9,16,4,fine);Dot(d,roast,0,-8.7,13,2.6);
   At(d,0,3);d.DrawGeometry(milk,null,tinyHeart);d.Pop();
   d.Pop();
   Arm(cx-16*ca-4*sa,cy-16*sa+4*ca,-13+angle,false);Paw(d,handleX,handleY,-60+angle,true);
  }
  d.Pop();
  if(done){
   double a=Hold(1.37,2.56,3.52,4.14);
   if(a>0){
    double bob=Sin(3*w);
    d.PushOpacity(.86*Ease(a*2));
    At(d,dx+18+13*Sin(w*2)*a,-45-62*a+6*bob,10*Sin(w*3),a*1.17,a*1.17);
    d.DrawGeometry(milk,Stroke(shade,2.3),spirit);
    for(int s=-1;s<=1;s+=2){At(d,5*s,0,0,.62,.62);d.DrawGeometry(null,fine,closed);d.Pop();}
    Dot(d,plum,0,5,1.8,2.4);d.Pop();d.Pop();
   }
  }
 }
}

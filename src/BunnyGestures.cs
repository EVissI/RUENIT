using System;
using System.Windows;
using System.Windows.Media;
using static System.Math;
sealed partial class Bunny {
 static readonly Geometry flare=PathOf("M2 -10 Q2 -2 10 -2"),sparkle=PathOf("M0 -10 Q1 -1 8 0 Q1 1 0 10 Q-1 1 -8 0 Q-1 -1 0 -10Z"),
  rootVeg=PathOf("M0 0 Q1 -4 25 -10 C38 -13 38 13 25 10 Q1 4 0 0Z"),
  sprout=PathOf("M0 0 C4 -16 13 -16 9 -5 C22 -11 21 3 10 3 C18 10 8 16 0 0Z");
 static double Cue(double t,double a,double b,double c,double e)=>Ease((t-a)/(b-a))*(1-Ease((t-c)/(e-c)));
 static void Glint(DrawingContext d,double x,double y,double size){
  if(size<=0)return;
  At(d,x,y,0,size,size);d.DrawGeometry(gold,detail,sparkle);d.Pop();
 }
 static void Reach(DrawingContext d,double ax,double ay,double x,double y,double turn,bool far=false){
  Mark(d,Stroke(plum,14),ax,ay,x,y);Mark(d,Stroke(far?shade:fur,10),ax,ay,x,y);
  Paw(d,x,y,turn,far);
 }
 static void Wash(DrawingContext d,double t,double wash){
  for(int s=-1;s<=1;s+=2){
   double stroke=wash*(.5+.5*Sin(t*9+s*.56));
   double x=6+15*s+(7+s*4)*wash+5*s*stroke;
   double y=-16-18*wash-16*stroke;
   Reach(d,5+s*16,-18,x,y,s*(38+39*wash),s==1);
  }
  for(int i=0;i<6;i++){
   double side=i%2==0?1:-1,u=Clamp((t-.52-.43*i)/1.07);
   double x=7+side*(39+u*20+5*Sin(u*6)),y=-36-u*64;
   double radius=(4+2*(i%3))*Cue(u,0,.24,.87,1);
   if(radius>.1){
    d.PushOpacity(.87);Dot(d,glass,x,y,radius,radius,Stroke(blue,1.3));
    Dot(d,Brushes.White,x-radius*.28,y-radius*.34,radius*.32,radius*.28);d.Pop();
   }
   Glint(d,x,y,.63*Cue(u,.86,.93,.95,1));
  }
  Glint(d,51,-71,Cue(t,3.54,3.83,4,4.4));Glint(d,-39,-53,.72*Cue(t,3.87,4.12,4.22,4.61));
 }
 static void Snack(DrawingContext d,double t,double bite,double crunch,double swallow,double mx,double my){
  double cycle=(t-.42)/.88;
  double u=cycle-Floor(cycle);
  double amount=Clamp((Floor(cycle)+Ease((u-.39)/.14))/4);
  double show=Cue(t,.05,.4,3.77,4.21);
  double len=1-.73*amount;
  double x=mx+9*(1-bite),y=my+13*(1-bite)+24*(1-show);
  double angle=27-11*bite;
  if(show>.001){
   At(d,x,y,angle,show,show);
   At(d,31*len,0,-6+11*crunch,.88,.88);d.DrawGeometry(leaf,detail,sprout);d.Pop();
   At(d,0,0,0,len,.78+.22*len);d.DrawGeometry(amber,fine,rootVeg);
   Mark(d,coralPen,12,-3,13,0);Mark(d,coralPen,21,6,22,2);Mark(d,gleam,22,-5,27,-6);d.Pop();d.Pop();
  }
  Reach(d,-6,-16,-7+(x-1)*show,-17+(y+21)*show,-38);
  if(cycle>=0&&cycle<4){
   double p=Clamp((u-.46)/.51);
   if(p>0&&p<1)for(int i=0;i<3;i++){
    double r=(2.8-.4*i)*(1-p);
    Dot(d,i==1?gold:coral,mx+(i==0?-1:1)*(8+32*p),my-2*Sin(PI*p)+p*p*(14+i*10),r,r);
   }
  }
  Glint(d,52,-54,swallow*.85);
 }
 static void Feel(DrawingContext d,double t,bool happy,bool laugh){
  double a=Cue(t,0,.28,1.3,1.64);
  if(happy){
   double up=Ease((t-.34)/1.15),pop=Cue(t,.1,.44,1.2,1.61);
   double x=14+47*Ease((t-.33)/.62),y=-22-65*Ease((t-.69)/.8);
   if(pop>0){
    double s=(1.68+.12*Sin(15*t))*pop;
    At(d,x,y,12*Sin(6*t),s,s);d.DrawGeometry(cherry,Stroke(plum,1.25),tinyHeart);Dot(d,milk,-3,-3,1,1);d.Pop();
   }
   Reach(d,18,-16,18+a*(8+10*up),-16-a*(9+8*up),-48,true);
   Reach(d,-10,-16,-7+a*(10-16*up),-16-a*(9+6*up),-36);
   Glint(d,47,-91,.7*Cue(t,.98,1.18,1.24,1.55));
  }else if(laugh){
   double k=Abs(Sin(10*t));
   Reach(d,-10,-17,-7+10*a,-17-a*(6+4*k),-30);
   for(int i=0;i<6;i++){
    double u=Clamp((t-.14-i*.2)/.46),s=i%2==0?1:-1;
    double z=.56*Sin(PI*u);
    if(z>.01){At(d,11+s*(27+27*u),-50-14*Sin(PI*u)+u*12,s*(60+80*u),z,z);d.DrawGeometry(ice,detail,bead);d.Pop();}
   }
  }else{
   Reach(d,-9,-18,-7-10*a,-17-a*(6+5*Sin(15*t)),25);
   if(a>0){
    At(d,46,-84,-7+6*Sin(13*t),a,a);
    for(int k=0;k<4;k++){
     At(d,0,0,k*90);d.DrawGeometry(null,Stroke(coral,3.8),flare);d.Pop();
    }
    d.Pop();
   }
  }
 }
}

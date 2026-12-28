using System;
using System.Runtime.InteropServices;
using System.Windows;
using F=System.Windows.Forms;

internal sealed partial class DeskLife {
 [DllImport("user32.dll")]static extern bool ClientToScreen(nint window,ref System.Drawing.Point p);
 bool interactive,pressed;
 Point down,origin,previous;
 long lastStroke;
 double stroke,reverse;
 void EnableMouse(bool enabled){
  if(interactive==enabled)return;
  interactive=enabled;
  pressed=false;lastStroke=0;stroke=0;
  if(route.Held)route.Rest(Pastime.Watch,4);
  EndNap();
  var style=Style(hwnd,-20);
  Style(hwnd,-20,enabled?style&~0x20:style|0x20);
 }
 // Only the two layered desktop sprites receive messages. Transparent pixels
 // pass through Windows hit testing. Never activate or focus the sprite.
 nint MouseMessage(nint w,int msg,nint wp,nint lp,ref bool handled){
  if(!interactive||disposed)return 0;
  switch(msg){
   case 0x84:handled=true;return 1; // HTCLIENT
   case 0x21:handled=true;return 3; // MA_NOACTIVATE
   case 0x20:handled=true;F.Cursor.Current=F.Cursors.Hand;return 1;
   case 0x1f: // WM_CANCELMODE
    if(pressed)MoveHand(previous,true);
    return 0;
   case 0x200:case 0x201:case 0x202:case 0x203:case 0x204:case 0x205:break;
   default:return 0;
  }
  handled=true;
  var pos=new System.Drawing.Point(unchecked((short)(long)lp),unchecked((short)((long)lp>>16)));
  if(!ClientToScreen(w,ref pos))return 0;
  var p=new Point(pos.X,pos.Y);
  if(pressed){
   if(msg==0x200||msg==0x202)MoveHand(p,msg==0x202);
  }else if(msg==0x201||msg==0x203){
   pressed=true;down=previous=p;origin=route.Feet;lastStroke=0;Rate(15);
  }else if(msg==0x204){
   lastStroke=0;route.Rest(Pastime.Snack,5);
  }else if(msg==0x200&&wp==0&&!route.Flying&&!route.Dropping){
   Stroke(p);
  }
  return 0;
 }
 void Stroke(Point p){
  var delta=p-previous;
  if(delta.LengthSquared<scale*scale)return;
  previous=p;
  long now=Environment.TickCount64;
  double dx=delta.X/scale,height=(route.Feet.Y-p.Y)/scale;
  if(height<12||Math.Abs(p.X-route.Feet.X)>35*scale){lastStroke=0;return;}
  if(lastStroke==0||now-lastStroke>480||delta.Length>42*scale)stroke=reverse=0;
  else if(stroke*dx<0&&Math.Abs(stroke)>=10){
   reverse+=dx;
   if(Math.Abs(reverse)<4){lastStroke=now;return;}
   if(!route.Loved||route.Age>1.45){
    route.Rest(Pastime.Watch,6);route.Loved=true;
   }
   stroke=reverse;reverse=0;
  }else if(dx!=0){stroke+=dx;reverse=0;}
  lastStroke=now;
 }
 // During a drag the pointer can outrun a small non-activating window.
 // Tick samples the held button until release, even outside the silhouette.
 void MoveHand(Point p,bool release){
  var travel=p-down;
  if(!route.Held&&travel.Length>=4*scale){
   route.PickUp((down-origin)/scale);
  }
  if(route.Held){
   if(!bounds.Contains(origin+travel))ReadArea(F.Screen.FromPoint(new((int)p.X,(int)p.Y)));
   route.Feet=new Point(Math.Clamp(origin.X+travel.X,bounds.Left,bounds.Right),
                        Math.Clamp(origin.Y+travel.Y,bounds.Top,bounds.Bottom));
  }
  previous=p;
  if(!release)return;
  pressed=false;
  if(route.Held)route.Drop();
  else{route.Rest(Pastime.Watch,5);route.Jump=true;}
 }
}

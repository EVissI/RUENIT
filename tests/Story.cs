using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

partial class Journey {
 // A synthetic desktop for the animation preview. No desktop capture.
 static void Story(){
  var hero=Find<Bunny>(home).Single();
  Field().Focus();Pump();
  const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  var timer=(DispatcherTimer)typeof(Bunny).GetField("timer",flags).GetValue(hero);
  timer.Stop();
  var paint=typeof(Bunny).GetMethod("OnRender",flags);
  var artist=new Bunny(()=>false,()=>default,Brushes.MediumSlateBlue,Brushes.White,true);
  var route=new Excursion(new Point(128,359),6);
  route.Rest(Pastime.Nap,4);route.Age=1.6;route.Facing=1;
  Rect bounds=new Rect(0,104,720,260);
  static SolidColorBrush ColorOf(string c)=>new((Color)ColorConverter.ConvertFromString("#"+c));
  var snow=ColorOf("FFF4DC");var dusk=ColorOf("393255");var light=ColorOf("FFDAAF");
  var bg=new DrawingVisual();
  void Path(DrawingContext dc,string path,string color)=>dc.DrawGeometry(ColorOf(color),null,Geometry.Parse(path));
  using(var dc=bg.RenderOpen()){
   var sky=new LinearGradientBrush(ColorOf("827BD5").Color,ColorOf("FFD2C0").Color,90);
   sky.GradientStops.Add(new GradientStop(ColorOf("D1AFE4").Color,.40));
   sky.GradientStops.Add(new GradientStop(ColorOf("FFD3B8").Color,.66));
   dc.DrawRectangle(sky,null,new Rect(0,0,720,405));
   for(int k=4;k>0;k--){dc.PushOpacity(.08);dc.DrawEllipse(light,null,new Point(508,134),58+12*k,58+12*k);dc.Pop();}
   dc.DrawEllipse(snow,null,new Point(508,134),58,58);
   var rng=new Random(76);
   for(int i=0;i<60;i++){
    double x=rng.Next(720),y=rng.Next(112);
    dc.PushOpacity(.28+rng.NextDouble()*.52);dc.DrawEllipse(snow,null,new Point(x,y),.82,.82);dc.Pop();
   }
   Path(dc,"M0 164 L72 104 104 127 136 120 265 200 330 170 411 202 459 178 500 196 630 118 720 148 720 282 0 282Z","C69BC5");
   Path(dc,"M0 176 L72 104 50 136 134 184 90 170 144 205 0 244Z","AD8BC0");
   Path(dc,"M0 162 L62 188 128 166 248 234 302 214 350 226 411 204 521 234 623 178 689 134 720 139 720 285 0 285Z","967BB7");
   Path(dc,"M0 199 Q115 204 200 246 L309 237 371 252 461 247 512 253 626 213 720 204 720 277 0 277Z","8067A9");
   dc.DrawRectangle(new LinearGradientBrush(ColorOf("F3B9C1").Color,ColorOf("7979C4").Color,90),null,new Rect(0,262,720,142));
   for(int i=0;i<72;i++){
    double y=rng.Next(263,376),x=508+(rng.NextDouble()-.5)*(y-220);
    dc.PushOpacity(rng.NextDouble()*.78);
    dc.DrawRoundedRectangle(snow,null,new Rect(x-22,y,6+rng.Next(45),1.6),1,1);dc.Pop();
   }
   for(int i=0;i<2;i++){
    dc.PushTransform(new MatrixTransform(i==0?1:-1,0,0,1,i==0?0:720,0));
    Path(dc,"M0 221 L90 258 214 272 142 288 0 291Z","685795");
    Path(dc,"M0 254 Q62 281 146 300 L320 360 0 375Z","4D477F");
    for(int k=0;k<37;k++){
     double x=rng.Next(210),h=(1-x/245)*rng.Next(32,112),y=282+x*.28;
     dc.PushTransform(new MatrixTransform(h*.006,0,0,h*.01,x,y));
     Path(dc,"M-23 0 L-11 -24 -20 -21 -7 -50 -15 -45 0 -99 14 -45 7 -50 19 -21 11 -24 23 0Z","4D477F");
     dc.Pop();
    }
    dc.Pop();
   }
   Path(dc,"M0 302 Q145 348 260 346 Q500 366 720 311 L720 406 0 406Z","383461");
   dc.DrawRectangle(ColorOf("ECE9FF"),null,new Rect(0,359,720,46));
   for(int i=0;i<4;i++)dc.DrawRectangle(ColorOf("6652D3"),null,new Rect(252+i%2*10,373+i/2*10,9,9));
   dc.DrawRoundedRectangle(ColorOf("FFB33D"),null,new Rect(296,374,12,8),2,2);
   dc.DrawRoundedRectangle(ColorOf("FFCB57"),null,new Rect(296,377,23,15),3,3);
   dc.DrawEllipse(ColorOf("6E92D5"),null,new Point(353,382),11,11);
   dc.DrawEllipse(ColorOf("EEE9FF"),null,new Point(355,381),6,6);
   dc.DrawRoundedRectangle(ColorOf("A9A1D4"),null,new Rect(387,372,20,20),4,4);
   for(int i=0;i<3;i++)dc.DrawRectangle(Brushes.White,null,new Rect(391,377+i*4,11,1.5));
   dc.PushTransform(new MatrixTransform(.23,0,0,.23,429,370));
   dc.DrawGeometry(ColorOf("513AC9"),null,Geometry.Parse(Home.Rabbit));dc.Pop();
   dc.DrawRoundedRectangle(ColorOf("6652D3"),null,new Rect(434,397,15,2),1,1);
  }
  RenderTargetBitmap Raster(Visual scene){
   var bmp=new RenderTargetBitmap(960,540,128,128,PixelFormats.Pbgra32);
   bmp.Render(scene);return bmp;
  }
  var landscape=Raster(bg);landscape.Freeze();
  const string dir="artifacts/real0211/story";
  Directory.CreateDirectory(dir);
  var text="";int pos=0;
  hero.Arrive(65,0);hero.Land();
  for(int frame=0;frame<495;frame++){
   double t=frame/30d;
   switch(frame){
    case 42:route.Fly(new Point(316,359),false);break;
    case 60:route.Rest(Pastime.Snack,6);break;
    case 142:route.Fly(new Point(545,359),false);break;
    case 161:route.Rest(Pastime.Butterfly,6);break;
    case 217:route.Fly(new Point(402,359),false);break;
    case 234:route.Rest(Pastime.Read,7);break;
    case 323:route.Fly(new Point(190,201),true);break;
   }
   if(frame>=323&&frame<418&&(frame-323)%5==0){
    var keys="Ghbdtn как дела?";
    if(pos<keys.Length){
     var c=keys[pos++];text+=c;
     bool change=text=="Ghbdtn ";
     if(change)text="Привет ";
     hero.Input(c,change,false);
    }
   }
   var label=new FormattedText(text,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
    new Typeface("Segoe UI Semibold"),25,dusk,1.33);
   double caret=155+label.WidthIncludingTrailingWhitespace;
   var goal=new Point(caret,203);
   if(route.Act==Pastime.Help)route.To=goal;
   route.Step(bounds,1d/30);
   if(frame==323){hero.Arrive(caret,0);hero.Land();}
   if(frame>=323)hero.Step(new Point(caret,88),1d/30);
   if(frame>=425&&frame<445&&(frame-425)%3==0&&text.Length>0){
    text=text[..^1];hero.Delete(false);
   }
   var panel=new DrawingVisual();
   using(var dc=panel.RenderOpen()){
    dc.DrawImage(landscape,new Rect(0,0,720,405));
    if(frame>=306){
     double a=Math.Min(1,(frame-306)/10d);
     dc.PushOpacity(a);dc.PushTransform(new TranslateTransform(0,(1-a)*10));
     dc.PushOpacity(.14);dc.DrawRoundedRectangle(dusk,null,new Rect(119,87,480,148),19,19);dc.Pop();
     dc.DrawRoundedRectangle(Brushes.White,null,new Rect(119,79,480,148),19,19);
     dc.DrawText(label,new Point(155,106));
     if(frame<445||frame%26<16)dc.DrawRectangle(ColorOf("7960EC"),null,new Rect(caret+1,108,2,31));
     if(route.Arrived){
      dc.PushTransform(new TranslateTransform(caret,207));dc.PushTransform(new ScaleTransform(1.45,1.45));
      dc.PushTransform(new TranslateTransform(-caret,-88));
      paint.Invoke(hero,new object[]{dc});dc.Pop();dc.Pop();dc.Pop();
     }
     dc.Pop();dc.Pop();
    }
    if(!route.Arrived)artist.PaintFree(dc,route,route.Feet.X,route.Feet.Y);
   }
   var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(Raster(panel)));
   using var stream=File.Create($"{dir}/{frame:000}.png");png.Save(stream);
  }
 }
}

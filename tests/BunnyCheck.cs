using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
partial class Journey {
 static void BunnyCheck(bool movie){
  var field=Field();field.Focus();Pump();
  var pet=Find<FrameworkElement>(home).Single(x=>x.GetType().Name=="Bunny");
  var type=pet.GetType();
  object Read(string key)=>type.GetProperty(key).GetValue(pet);
  const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
  object Data(string key)=>type.GetField(key,flags).GetValue(pet);
  void Call(string method,params object[] args)=>type.GetMethod(method,flags).Invoke(pet,args);
  Check((bool)Read("Present")&&field.IsKeyboardFocused&&!pet.IsHitTestVisible&&!pet.Focusable,"mascot passive");
  if(!SystemParameters.ClientAreaAnimation){
   Check(!(bool)Data("animated"),"OS motion disabled");return;
  }
  var clock=(DispatcherTimer)Data("timer");
  void Freeze()=>clock.Stop();
  Freeze();
  void Advance(double t){
   var r=field.GetRectFromCharacterIndex(field.CaretIndex);
   CheckRect(r);
   Call("Step",Position(),t);pet.InvalidateVisual();
  }
  Point Position()=>((Func<Point>)Data("caret"))();
  void CheckRect(Rect rect){if(rect.IsEmpty)throw new Exception("Caret missing");}
  Call("Arrive",Position().X,1);Advance(.4);
  Check((int)Read("Mood")==1,"sleep on arrival");
  Type("a");Freeze();Check(Data("trick").ToString()=="Startle","startled awake");
  Type("bcdefghijklm");Freeze();Check((int)Read("Mood")==3,"sprint");
  for(int i=0;i<30;i++)Advance(.04);
  Check(Math.Abs((double)Data("x")-Position().X)<4,"follow caret");
  Call("Input",' ',false,true);Freeze();Check((int)Read("Mood")==2,"sulk");
  var wrap=(FrameworkElement)field.Parent;
  wrap.Width=410;wrap.HorizontalAlignment=HorizontalAlignment.Left;
  field.Clear();Pump();Freeze();
  if(movie){Movie();return;}
  void Settle(){Pump();Freeze();for(int i=0;i<18;i++)Advance(.04);}
  field.Clear();Type("OMG!!! ");Freeze();Advance(.19);
  Check((RabbitAct)Read("Outfit")==RabbitAct.Normal,"no immediate mood");
  Settle();Check((RabbitAct)Read("Outfit")==RabbitAct.Nerves,"nerves from live typing");
  Call("Observe",RabbitAct.Coffee);Settle();Check((RabbitAct)Read("Outfit")==RabbitAct.Nerves,"minimum mood interval");
  for(int n=0;n<3;n++)Settle();
  Check((RabbitAct)Read("Outfit")==RabbitAct.Coffee,"change after stable style");
  Call("ResetScene");
  field.Clear();Type("shitake ");Settle();Check(!(bool)type.GetProperty("scolding",flags).GetValue(pet),"no substring match");
  Check((double)Data("dropAge")<0,"no drop on substring");
  field.Clear();Type("какашка");Settle();Check((double)Data("dropAge")<0,"wait for boundary");
  Type("!");Settle();var spot=(Point)Data("drop");
  Check((double)Data("dropAge")>.16&&field.Text=="какашка!","drop without text edits");
  Type(" 123");Settle();Check((Point)Data("drop")==spot&&(double)Data("x")>spot.X+25,"drop stays behind");
  Settle();Settle();Check((double)Data("dropAge")<0,"drop fades");
  field.Clear();Type("SHIT!");Settle();Check((double)Data("dropAge")>.16,"English drop");
  Key(System.Windows.Input.Key.Back);Check((double)Data("dropAge")<0,"delete clears drop");
  field.Clear();Type("FUCK!");Settle();Check((bool)type.GetProperty("scolding",flags).GetValue(pet),"English strong ending");
  double start=(double)Data("x");
  Type(" ok ");Settle();Check((bool)type.GetProperty("scolding",flags).GetValue(pet)&&(double)Data("x")>start+12,"move while reacting");
  Settle();Check(!(bool)type.GetProperty("scolding",flags).GetValue(pet),"reaction expires");
  field.Clear();Type("бля");Settle();Check(!(bool)type.GetProperty("scolding",flags).GetValue(pet),"unfinished word");
  Type("ть ");Settle();Check((bool)type.GetProperty("scolding",flags).GetValue(pet),"Russian strong ending");
  field.Clear();Type("спасибо!");Settle();Check(Data("feeling").ToString()=="Smile","gratitude");
  field.Clear();Type("haha ");Settle();Check(Data("feeling").ToString()=="Laugh","laugh");
  double top=(double)Data("y");
  field.AppendText("\r\nВторая строка");field.CaretIndex=field.Text.Length;Settle();
  Check((double)Data("y")>top+12,"second line");
  field.AppendText(" и ещё немного текста для переноса");field.CaretIndex=field.Text.Length;Settle();
  Check(field.LineCount>=3&&(double)Data("y")>top+35,"soft wrap");
  field.CaretIndex=0;Settle();Check(Position().X<50,"earlier line in margin");
  field.AppendText(string.Concat(Enumerable.Repeat("\r\nтекст",9)));field.CaretIndex=field.Text.Length;field.ScrollToEnd();Settle();
  Check(field.VerticalOffset>0&&double.IsFinite(Position().X)&&(double)Data("y")<=pet.ActualHeight,"scroll follows visible caret");
  type.GetProperty("Motion").SetValue(pet,false);Call("Refresh");
  Check(!clock.IsEnabled&&(double)Data("x")<50,"reduced motion stays in margin");
  field.Clear();SettingsPage();Pump();Check(!(bool)Read("Present")&&!clock.IsEnabled,"navigation stops mascot");
  Toggle("В RUENIT");Click("Главная");Pump();
  Check(!Find<FrameworkElement>(home).Any(x=>x.GetType().Name=="Bunny"),"mascot disabled in home");
  void Movie(){
   Directory.CreateDirectory("artifacts/frames");
   field.Text="Кто тут оставил";field.CaretIndex=field.Text.Length;Pump();Freeze();
   Call("Arrive",Position().X,0);
   var panel=new DrawingVisual();
   var root=(FrameworkElement)home.Content;
   var corner=pet.TranslatePoint(new Point(),root);
   const int width=430,height=180;
   var events=new System.Collections.Generic.Dictionary<int,string>();
   void Write(int start,string text,int gap){foreach(char ch in text){events[start]=ch.ToString();start+=gap;}}
   Write(17," какашку?",4);
   Write(69," Не я!",4);
   for(int frame=0;frame<156;frame++){
    if(events.TryGetValue(frame,out var c))Type(c);
    Freeze();Advance(1d/30);Pump();
    using(var dc=panel.RenderOpen()){
     dc.DrawRectangle(home.Background,null,new Rect(0,0,width,height));
     var brush=new VisualBrush(root){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(corner.X-10,corner.Y,width,height),Stretch=Stretch.Fill};
     dc.DrawRectangle(brush,null,new Rect(0,0,width,height));
    }
    var bitmap=new RenderTargetBitmap(width*3,height*3,288,288,PixelFormats.Pbgra32);
    bitmap.Render(panel);
    var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
    using var file=File.Create($"artifacts/frames/{frame:000}.png");png.Save(file);
   }
  }
 }
}







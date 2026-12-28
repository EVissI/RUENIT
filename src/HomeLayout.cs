using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;

partial class Home {
 Brush muted,line,surface,tray,tint,keyFace;
 Border InputFrame(TextBox field){
  field.Margin=M();field.BorderThickness=M();field.Background=Brushes.Transparent;
  var frame=new Border{Background=surface,BorderBrush=line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Child=field,Margin=M(0,5)};
  field.GotKeyboardFocus+=(s,e)=>frame.BorderBrush=accent;
  field.LostKeyboardFocus+=(s,e)=>frame.BorderBrush=line;
  return frame;
 }
 Grid VolumeBar(Slider slider){
  var grid=new Grid();
  var track=new Border{Background=line,Height=6,CornerRadius=new CornerRadius(3),Margin=M(6,0)};
  var fill=new Border{Background=accent,Height=6,CornerRadius=new CornerRadius(3),HorizontalAlignment=HorizontalAlignment.Left,Margin=M(6,0)};
  var knob=new Border{Background=accent,Width=17,Height=17,CornerRadius=new CornerRadius(9),HorizontalAlignment=HorizontalAlignment.Left};
  void Update(){
   double x=Math.Max(0,grid.ActualWidth-17)*slider.Value/100;
   fill.Width=x+2;knob.Margin=new Thickness(x,0,0,0);
  }
  grid.SizeChanged+=(s,e)=>Update();slider.ValueChanged+=(s,e)=>Update();
  slider.Opacity=0;slider.Cursor=Cursors.Hand;
  slider.GotKeyboardFocus+=(s,e)=>knob.BorderThickness=new Thickness(2);
  slider.LostKeyboardFocus+=(s,e)=>knob.BorderThickness=M();knob.BorderBrush=fg;
  grid.Children.Add(track);grid.Children.Add(fill);grid.Children.Add(knob);grid.Children.Add(slider);
  return grid;
 }
 Grid inputArea;
 StackPanel section;
 Viewbox boardView;
 WrapPanel shortcuts;
 ScrollViewer viewport;
 static Brush Mix(Brush a,Brush b,double k){
  var x=((SolidColorBrush)a).Color;var y=((SolidColorBrush)b).Color;
  byte Blend(byte m,byte n)=>(byte)Math.Round(m+(n-m)*k);
  var brush=new SolidColorBrush(Color.FromRgb(Blend(x.R,y.R),Blend(x.G,y.G),Blend(x.B,y.B)));
  brush.Freeze();return brush;
 }
 TextBlock Muted(string text,double size=14){
  var t=Txt(text,size);t.Foreground=muted;return t;
 }
 void JumpTo(Border group)=>viewport.ScrollToVerticalOffset(group.TranslatePoint(new Point(),body).Y+body.Margin.Top-12);
 TextBlock Group(string name){
  section=new StackPanel();
  var group=new Border{Child=section,BorderBrush=line,BorderThickness=new Thickness(0,1,0,0),Padding=M(0,12)};group.Margin=new Thickness(0,0,0,14);
  body.Children.Add(group);
  if(name=="Режим исправления")correctionGroup=group;
  var title=Txt(name,18,true);title.FontFamily=serif;title.FontSize=22;title.Margin=new Thickness(0,0,0,6);Add(title);
  string link=name switch{
   "Приложения Windows"=>"Приложения","Отмена и статистика"=>"Отмена",
   "Режим исправления"=>"Исправления","Подсказки"=>"Подсказки","Заяц на рабочем столе"=>"Заяц","Вид проверки"=>"Вид",_=>null};
  if(shortcuts==null||link==null)return title;
  var jump=JournalButton(link,()=>JumpTo(group));
  jump.FontSize=17;jump.Padding=M(10,4);jump.MinHeight=32;
  jump.Margin=new Thickness(0,0,6,6);
  jump.Background=surface;
  jump.MouseLeave+=(s,e)=>jump.Background=surface;
  shortcuts.Children.Add(jump);return title;
 }
}

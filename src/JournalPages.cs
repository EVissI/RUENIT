using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;

partial class Home {
 bool details,changingDepth;
 Action<bool,bool> sizePage;
 Border correctionGroup;
 static readonly string[] modes={"Осторожный","Стандартный","Усиленный","Максимальный"};
 int lastSound=1;
 void OpenSettings(bool corrections){
  details=true;changingDepth=true;Draw(4);
  if(corrections){
   UpdateLayout();
   JumpTo(correctionGroup);
  }
 }
 void ChangeDepth(){
  details=!details;changingDepth=true;Draw(page);
 }
 void QuickSettings(){
  var switches=new WrapPanel();
  switches.Children.Add(Toggle("Звук клавиш",P.Sound!=0,x=>{
   if(P.Sound>0)lastSound=P.Sound;
   P.Sound=x?(lastSound==3&&theme.Sound==null?1:lastSound):0;Feedback.Stop();
  }));
  switches.Children.Add(Toggle("Показывать подсказки",P.Hints,x=>P.Hints=x));
  switches.Children.Add(Toggle("Заяц на рабочем столе",P.Roaming,x=>P.Roaming=x));
  switches.Children.Add(Toggle("Играть с зайцем мышью",P.BunnyMouse,x=>P.BunnyMouse=x));
  JournalSwitches(switches);
  var mode=new DockPanel();
  var current=JournalButton(modes[P.Strength]+"  ›",()=>OpenSettings(true));
  current.ToolTip="Выбрать режим исправления";DockPanel.SetDock(current,Dock.Right);
  mode.Children.Add(current);
  var title=Print("Исправления",23);mode.Children.Add(title);
  Add(mode);
  sizePage=(small,low)=>{
   title.FontSize=small?20:25;
   current.Padding=M(small?6:11,4);current.FontSize=small?17:21;
   mode.Margin=new Thickness(6,low?12:24,0,0);
  };
 }
 void SoundPage(string[] names,Action<int> play){
  var options=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Columns=names.Length,Margin=new Thickness(-5,0,-5,0)};
  // Small ink waveforms distinguish the sound choices without relying on colour.
  string[] waves={"M2 28 H90",
   "M2 28 H15 M20 23 V33 M25 13 V43 M30 2 V54 M35 12 V44 M40 18 V38 M45 21 V35 M50 24 V32 M55 25 V31 M60 26 V30 M65 28 H90",
   "M2 28 H9 M14 24 V32 M19 17 V39 M24 8 V48 M29 12 V44 M34 20 V36 M39 23 V33 M44 16 V40 M49 11 V45 M54 15 V41 M59 20 V36 M64 23 V33 M69 25 V31 M74 28 H90",
   "M2 28 H12 M17 18 V38 M22 11 V45 M27 21 V35 M32 26 V30 M37 13 V43 M42 5 V51 M47 10 V46 M52 18 V38 M57 23 V33 M62 15 V41 M67 23 V33 M72 28 H90"};
  for(int i=0;i<names.Length;i++){
   int index=i;
   var b=JournalButton(names[i],()=>play(index),P.Sound==i);
   b.Margin=M(5,0);b.Padding=M(4,8);b.ToolTip=i==0?"Выключить звук":"Выбрать и послушать";
   AutomationProperties.SetName(b,names[i]);
   var panel=new FrameworkElementFactory(typeof(StackPanel));
   var wave=new FrameworkElementFactory(typeof(System.Windows.Shapes.Path));
   wave.SetValue(System.Windows.Shapes.Path.DataProperty,Geometry.Parse(waves[i]));
   wave.SetValue(System.Windows.Shapes.Shape.StrokeProperty,fg);
   wave.SetValue(System.Windows.Shapes.Shape.StrokeThicknessProperty,3d);
   wave.SetValue(System.Windows.Shapes.Shape.StrokeStartLineCapProperty,PenLineCap.Round);
   wave.SetValue(System.Windows.Shapes.Shape.StrokeEndLineCapProperty,PenLineCap.Round);
   wave.SetValue(HeightProperty,60d);wave.SetValue(WidthProperty,94d);
   panel.AppendChild(wave);
   var label=new FrameworkElementFactory(typeof(TextBlock));label.SetValue(TextBlock.TextProperty,names[i]);
   label.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);
   label.SetValue(MarginProperty,new Thickness(0,6,0,0));panel.AppendChild(label);
   var fitted=new FrameworkElementFactory(typeof(Viewbox));fitted.SetValue(Viewbox.StretchDirectionProperty,StretchDirection.DownOnly);
   fitted.AppendChild(panel);b.ContentTemplate=new DataTemplate{VisualTree=fitted};
   options.Children.Add(b);
  }
  var sounds=Rule(options);Add(sounds);
  var level=new DockPanel();
  var volume=Print(P.Volume+" %",25);
  volume.TextAlignment=TextAlignment.Right;
  DockPanel.SetDock(volume,Dock.Right);level.Children.Add(volume);
  var title=Print("Громкость",26);title.Margin=new Thickness(0,0,16,0);level.Children.Add(title);
  var slider=new Slider{Minimum=0,Maximum=100,Value=P.Volume,IsMoveToPointEnabled=true,IsSnapToTickEnabled=true,TickFrequency=1,Height=40};
  AutomationProperties.SetName(slider,"Громкость");
  slider.ValueChanged+=(s,e)=>{P.Volume=(int)slider.Value;volume.Text=P.Volume+" %";if(P.Volume==0)Feedback.Stop();Save();};
  level.Children.Add(VolumeBar(slider));Add(Rule(level));
  var switches=new WrapPanel();
  switches.Children.Add(Toggle("Звук в других приложениях",P.ExternalSound,x=>P.ExternalSound=x));
  JournalSwitches(switches);
  var apps=JournalButton("Выбрать приложения  ›",()=>OpenSettings(false));
  apps.HorizontalAlignment=HorizontalAlignment.Left;Add(apps);
  sizePage=(small,low)=>{
   sounds.Padding=M(0,low?10:23);
   level.Margin=M(5,low?8:21);
   title.FontSize=small?20:26;
   volume.FontSize=small?19:25;volume.Width=small?66:85;
   apps.FontSize=small?17:20;apps.Padding=M(6,4);apps.Margin=new Thickness(0,low?10:20,0,0);
  };
 }
}

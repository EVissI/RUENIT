using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
partial class Journey {
 [StructLayout(LayoutKind.Sequential)] struct Bounds {public int left,top,right,bottom;}
 [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,uint msg,IntPtr wp,ref Bounds bounds);
 [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
 static void DpiCheck(){
  var handle=new WindowInteropHelper(home).Handle;
  void Press(int key){
   PostMessage(handle,256,key,1);PostMessage(handle,257,key,unchecked((int)0xc0000001));Pump();
  }
  var first=Find<Button>(home).Single(b=>b.Content as string=="Главная");
  first.Focus();Press(9);
  Check((Keyboard.FocusedElement as Button)?.Content as string=="Словарь","Tab next");
  ((UIElement)Keyboard.FocusedElement).MoveFocus(new TraversalRequest(FocusNavigationDirection.Previous));Pump();
  Check(first.IsKeyboardFocused,"reverse Tab traversal");
  Press(9);Press(13);Check(Find<Button>(home).Any(b=>b.Content as string=="+ Добавить"),"Enter opens dictionary");
  Click("+ Добавить");Check(Find<TextBox>(home).Count(x=>x.IsVisible)==2,"word form");
  Press(27);Check(Find<TextBox>(home).Count()==1,"Escape returns home");
  var toggle=Box("Пунктуация");toggle.Focus();Press(32);Check(toggle.IsChecked==false,"Space toggles setting");Press(32);
  foreach(int dpi in new[]{96,144,192,96}){
   var bounds=new Bounds{left=0,top=0,right=720*dpi/96,bottom=520*dpi/96};
   SendMessage(handle,0x02E0,(IntPtr)(dpi<<16|dpi),ref bounds);Pump();
   var scale=VisualTreeHelper.GetDpi(home).DpiScaleX;
   Console.WriteLine($"requested={dpi} actual={scale}");
   Check(Math.Abs(scale-dpi/96d)<0.01,"window DPI "+dpi);
   foreach(string tab in new[]{"Главная","Словарь","Настройки","Звук"}){
    Click(tab);
    var sizes=new[]{(640,480),(720,520),(1100,720)};
    if(tab!="Главная"&&dpi==96)sizes=sizes.Append((660,880)).Append((1280,560)).ToArray();
    foreach(var (width,height) in sizes){
     home.Width=width;home.Height=height;Pump();
     var root=(FrameworkElement)home.Content;
     bool Fits(FrameworkElement element){
      var p=element.TranslatePoint(new Point(),root);
      return p.X>=-1&&p.Y>=-1&&p.X+element.ActualWidth<=root.ActualWidth+1&&p.Y+element.ActualHeight<=root.ActualHeight+1;
     }
     if(tab=="Главная"){
      var field=Field();Check(Fits(field),"field visible "+width);
      if(string.IsNullOrWhiteSpace(AutomationProperties.GetName(field)))throw new Exception("field name");
     }
     var plate=Find<Border>(home).Single(x=>x.Background is ImageBrush);
     Check(Fits(plate)&&plate.ActualWidth>=200&&plate.ActualHeight>300,tab+" artwork "+width);
     if(tab!="Главная"){
      var picture=(ImageBrush)plate.Background;
      double ratio=plate.ActualWidth/plate.ActualHeight;
      Check(ratio>=.53&&ratio<=.73&&picture.Stretch==Stretch.UniformToFill&&picture.AlignmentY==AlignmentY.Bottom,
       tab+" keeps portrait proportions "+width);
     }
     foreach(var button in Find<Button>(home).Where(x=>x.IsVisible)){
      if(string.IsNullOrWhiteSpace(new ButtonAutomationPeer(button).GetName()))throw new Exception("button name");
      if(button.Content as string==tab&&!Fits(button))throw new Exception("navigation clipped");
     }
     var bitmap=new RenderTargetBitmap((int)(root.ActualWidth*scale),(int)(root.ActualHeight*scale),dpi,dpi,PixelFormats.Pbgra32);
     bitmap.Render(root);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
     using var file=File.Create($"artifacts/dpi-{dpi}-{width}-{tab}.png");png.Save(file);
    }
   }
  }
  Click("Выбрать приложения  ›");
  Check(Find<CheckBox>(home).Any(x=>x.Content as string=="Универсальный режим"),"open apps from sound");
  Click("‹ Основные");
  Click("Стандартный  ›");
  var scroll=Find<ScrollViewer>(home).First();
  var mode=Find<Button>(home).Single(x=>x.Content as string=="Стандартный");
  Check(scroll.VerticalOffset>0&&mode.TranslatePoint(new Point(),scroll).Y<scroll.ActualHeight,"quick correction mode");
  Click("Словарь");Click("Попробовать  →");
  Check(Find<TextBox>(home).Any(x=>x.Text=="спасибо")&&Store.P.Rules.Count==0,"example remains unsaved");
  if(string.IsNullOrEmpty(Store.Scope))throw new Exception("isolated profile required");
  var legacy=Store.FileOf("theme.ruenit");
  var bytes=File.ReadAllBytes("fixtures/ink-paper.ruenit");
  File.WriteAllBytes(legacy,bytes);
  var active=Theme.Current();
  Check((string)active.Root["id"]=="journal"&&active.Get("motion")=="normal"&&File.ReadAllBytes(legacy).SequenceEqual(bytes),"preserve legacy file and show journal");
  File.Delete(legacy);
 }
}

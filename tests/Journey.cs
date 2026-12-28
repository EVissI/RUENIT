using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Collections.Generic;
using System.Windows.Threading;
using F=System.Windows.Forms;

partial class Journey {
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern bool PostMessage(IntPtr hwnd,int message,int vk,int data);
 // Applies only to this test thread. Posted virtual keys assume Caps Lock is off.
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern bool SetKeyboardState(byte[] state);
 static Window home;
 static Assembly product=typeof(Editors).Assembly;
 static Type Part(string name)=>product.GetType(name,true);
 static void Check(bool ok,string tag){File.AppendAllText("artifacts/journey.txt",tag+(ok?" PASS":" FAIL")+Environment.NewLine);Console.WriteLine(tag+(ok?" PASS":" FAIL"));if(!ok)throw new Exception(tag);}
 static IEnumerable<T> Find<T>(DependencyObject node) where T:DependencyObject {
  if(node is T match)yield return match;
  for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++)
   foreach(var item in Find<T>(VisualTreeHelper.GetChild(node,i)))yield return item;
 }
 static void Pump(){home.UpdateLayout();home.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);home.UpdateLayout();}
 static void SettingsPage(){
  Click("Настройки");
  if(Find<Button>(home).Any(x=>x.Content as string=="Все настройки  ›"))Click("Все настройки  ›");
 }
 static void Click(string name){
  var b=Find<Button>(home).Single(x=>x.Content as string==name);
  b.BringIntoView();b.Focus();((IInvokeProvider)new ButtonAutomationPeer(b)).Invoke();Pump();
 }
 static CheckBox Box(string name)=>Find<CheckBox>(home).Single(b=>b.Content as string==name);
 static void Toggle(string name){var b=Box(name);b.BringIntoView();b.Focus();((IToggleProvider)new CheckBoxAutomationPeer(b)).Toggle();Pump();}
 static TextBox Field()=>Find<TextBox>(home).Single();
 static void Type(string text){var b=Field();b.Focus();foreach(char c in text)TextCompositionManager.StartComposition(new TextComposition(InputManager.Current,b,c.ToString()));Pump();}
 static bool Key(Key key){
  var b=Field();b.Focus();var e=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(b),Environment.TickCount,key){RoutedEvent=Keyboard.PreviewKeyDownEvent};b.RaiseEvent(e);Pump();return e.Handled;
 }
 static int[] Counts()=>(int[])Part("Meter").GetMethod("Update").Invoke(null,new object[]{0,0,0,false,-1L});
 [STAThread] static int Main(string[] args){
  var id=Guid.ParseExact(args[0],"N");int stage=int.Parse(args[1]);
  bool guestTiming=stage is 13 or 14;
  if(guestTiming&&(Environment.UserName!="KitTester"||!Store.Standard||System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable()))return 9;
  using var sockets=guestTiming?null:new SocketCheck("Journey");
  var dir=Path.Combine(Path.GetTempPath(),"Ruenit-journey-"+id);
  if(stage==6)SetThreadDpiAwarenessContext(new IntPtr(-4));var app=new Application();
  Part("Store").GetField("Scope").SetValue(null,id.ToString("N"));
  Part("Store").GetField("Root").SetValue(null,dir);
  if(stage==2||stage==3)Check((bool)Part("Store").GetMethod("Load").Invoke(null,null),"load");
  Part("Meter").GetMethod("Open").Invoke(null,null);
  if(stage==2)Part("Meter").GetMethod("Restore").Invoke(null,null);
  if(stage==10||guestTiming)Directory.CreateDirectory("artifacts/real0211");
  home=stage is 10 or 12||guestTiming?new Home(false,true):(Window)Activator.CreateInstance(Part("Home"),new object[]{false});home.Show();home.Activate();Pump();
  var language=F.InputLanguage.CurrentInputLanguage;
  var marker="probe"+id.ToString("N");
  void VerifyProfile(){
   foreach(var file in Directory.GetFiles(dir,"*",SearchOption.AllDirectories)){
    if(File.ReadAllText(file).Contains(marker,StringComparison.OrdinalIgnoreCase))throw new Exception("unexpected marker");
    if(file.EndsWith(".ruenit")){
     using var zip=System.IO.Compression.ZipFile.OpenRead(file);
     foreach(var entry in zip.Entries){
      using var reader=new StreamReader(entry.Open());
      if(reader.ReadToEnd().Contains(marker,StringComparison.OrdinalIgnoreCase))throw new Exception("theme marker");
     }
    }
   }
   Check(true,"profile and theme marker absent");
  }
  try{
   if(stage==12){GuestMotion();return 0;}
   if(stage==11){Story();return 0;}
   if(stage==10||guestTiming){LifeCheck(stage==14?50:19);return 0;}
   if(stage==9){
    var field=Field();field.Focus();Pump();
    const string input="Првиет helo не исправляеет keybaord ";
    const string target="Привет hello не исправляет keyboard ";
    var begin=System.Diagnostics.Stopwatch.StartNew();
    int index=0,modifiers=0;
    for(int repeat=0;repeat<6;repeat++){
     foreach(char ch in input){
      while(begin.ElapsedMilliseconds<index*85){Pump();System.Threading.Thread.Sleep(2);}
      while(Keyboard.Modifiers!=ModifierKeys.None){
       if(modifiers++>=3000)throw new TimeoutException("Wait for free modifiers");
       System.Threading.Thread.Sleep(10);Pump();
      }
      if(!field.IsKeyboardFocused)throw new InvalidOperationException("Focus");
      int pos=Engine.Ru.IndexOf(char.ToLowerInvariant(ch));
      var key=KeyInterop.KeyFromVirtualKey(char.ToUpperInvariant(pos>=0?Engine.En[pos]:ch));
      if(!Key(key))Type(ch.ToString());
      index++;
     }
     var expected=string.Concat(Enumerable.Repeat(target,repeat+1));
     int count=field.Text.Length;
     var diff=field.Text.Zip(expected,(u,v)=>u==v?0:1).Sum();
     Console.WriteLine($"pass {repeat+1} len={count} expected={expected.Length} diff={diff} modifierWaits={modifiers}");
     if(count!=expected.Length||diff!=0){
      int first=field.Text.Zip(expected,(u,v)=>u==v).TakeWhile(x=>x).Count();
      Console.WriteLine($"first difference {first}, expected {expected[first..].Split(' ')[0]}");
      throw new InvalidOperationException("Repeated text");
     }
    }
    return 0;
   }
   if(stage==8){SceneGallery();return 0;} if(stage==7){BunnyCheck(args.Length==3&&args[2]=="movie");return 0;} if(stage==6){DpiCheck();return 0;} if(stage==5){AudioCheck();return 0;} if(stage==4){
    foreach(F.InputLanguage lang in F.InputLanguage.InstalledInputLanguages)
     if(lang.Culture.TwoLetterISOLanguageName=="en"){F.InputLanguage.CurrentInputLanguage=lang;break;}
    var field=Field();field.Focus();Pump();
    Click("Клавиатура  +");
    Check(field.IsKeyboardFocused&&Find<Border>(home).Any(k=>k.Width==50&&k.IsVisible),"open keyboard and focus");
    Click("Клавиатура  −");Pump();
    Check(field.IsKeyboardFocused&&!Find<Border>(home).Any(k=>k.Width==50&&k.IsVisible),"close keyboard and focus");
    var handle=new System.Windows.Interop.WindowInteropHelper(home).Handle;
    Check(F.InputLanguage.CurrentInputLanguage.Culture.TwoLetterISOLanguageName=="en","EN active");
    bool Lit(char code){
     var keys=(System.Collections.Generic.Dictionary<char,Border>)home.GetType().GetField("keys",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(home);
     return keys.Count(x=>x.Value.Background==keys[code].Background)==1;
    }
    if(!SetKeyboardState(new byte[256]))throw new InvalidOperationException("Test thread state");
    var seen=new HashSet<int>();
    field.AddHandler(Keyboard.PreviewKeyDownEvent,new KeyEventHandler((sender,e)=>{
     int code=KeyInterop.VirtualKeyFromKey(e.Key);
     if((code==71||code==32)&&Lit((char)code))seen.Add(code);
    }),true);
    foreach(int vk in new[]{71,72,66,68,84,78,32,119}){
     PostMessage(handle,256,vk,1);PostMessage(handle,257,vk,unchecked((int)0xc0000001));
     System.Threading.Thread.Sleep(110);Pump();
     if(vk==71||vk==32)Check(seen.Contains(vk),"highlight "+vk);
     if(vk==32){
      Check(field.Text=="привет ","queued keys + Space");
      var view=(FrameworkElement)home.Content;
      var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)view.ActualWidth,(int)view.ActualHeight,96,96,PixelFormats.Pbgra32);
      bitmap.Render(view);var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
      png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
      Directory.CreateDirectory("artifacts/real0211");
      using var file=File.Create("artifacts/real0211/typed.png");png.Save(file);
     }
     if(vk==119)Check(field.Text=="ghbdtn ","queued F8");
    }
    System.Threading.Thread.Sleep(210);Pump();Check(!Lit((char)32),"highlight reset");
    field.Clear();
    Type("Првиет хочу исправлят sya hellp RUENIT исправляеет ");
    Check(field.Text=="Привет хочу исправлять say hello RUENIT исправляет ","bilingual streaming");
    Check(Key(System.Windows.Input.Key.F8)&&field.Text.EndsWith("RUENIT исправляеет "),"spelling F8");
    SettingsPage();Click("F9");Click("Главная");field=Field();field.Focus();Pump();
    for(int repeat=0;repeat<20;repeat++){
     field.Clear();
     foreach(int vk in new[]{71,72,66,68,84,78,32,120}){
      PostMessage(handle,256,vk,1);PostMessage(handle,257,vk,unchecked((int)0xc0000001));Pump();
      if(vk==32&&field.Text!="привет ")throw new Exception("F9 precondition");
     }
     if(field.Text!="ghbdtn "||F.InputLanguage.CurrentInputLanguage.Culture.TwoLetterISOLanguageName!="en")throw new Exception("F9 undo");
    }
    Check(true,"queued F9 x20");
    Click("RU");Check(Field().IsKeyboardFocused&&F.InputLanguage.CurrentInputLanguage.Culture.TwoLetterISOLanguageName=="ru","RU switch");
    Click("EN");Check(Field().IsKeyboardFocused&&F.InputLanguage.CurrentInputLanguage.Culture.TwoLetterISOLanguageName=="en","EN switch");
    field.Select(1,2);home.Width=720;Pump();field=Field();
    Check(field.Text=="ghbdtn "&&field.SelectionLength==2&&field.IsKeyboardFocused,"resize selection");
    Click("Пауза");Check(Field().Text=="ghbdtn ","pause retains sample");
    Field().Clear();Field().Focus();PostMessage(handle,256,71,1);PostMessage(handle,257,71,unchecked((int)0xc0000001));Pump();
    Check(!Lit('G'),"pause no highlight");
    Type("hbdtn ");Check(Field().Text=="ghbdtn ","pause bypass");
    Click("Возобновить");field=Field();field.Focus();Pump();
    foreach(var (codes,expected) in new[]{
     (new[]{219,69,81,32},"хуй "), (new[]{188,75,90,32},"бля "), (new[]{80,70,84,188,70,75,32},"заебал ")}){
     field.Clear();
     foreach(F.InputLanguage lang in F.InputLanguage.InstalledInputLanguages)
      if(lang.Culture.TwoLetterISOLanguageName=="en"){F.InputLanguage.CurrentInputLanguage=lang;break;}
     Pump();
     foreach(int vk in codes){
      PostMessage(handle,256,vk,1);PostMessage(handle,257,vk,unchecked((int)0xc0000001));Pump();
     }
     Check(field.Text==expected,"queued colloquial "+codes.Length);
    }
    SettingsPage();Click("Заяц");
    var scroll=Find<ScrollViewer>(home).First();
    var mouse=Box("Играть с зайцем мышью");
    double y=mouse.TranslatePoint(new Point(),scroll).Y;
    Check(scroll.VerticalOffset>0&&y>=0&&y<scroll.ActualHeight,"jump to desktop bunny");
    Click("Исправления");Click("Максимальный");
    Check(Find<ScrollViewer>(home).First().VerticalOffset>0,"mode change keeps settings scroll");
    Click("Главная");Field().Clear();
    Type("првт как дла howareyou ");
    Check(Field().Text=="привет как дела how are you ","advanced bilingual");
    Check(Key(System.Windows.Input.Key.F9)&&Field().Text.EndsWith("howareyou "),"multiword undo");
    Click("Словарь");Click("+ Добавить");Find<TextBox>(home).First().Text="Lunavo";Click("Добавить слово");
    Click("Главная");Field().Clear();Type("Lunvao ");
    Check(Field().Text=="Lunavo ","personal correction");
    Click("Словарь");Click("•••");Click("Убрать слово");SettingsPage();Click("Стандартный");
    return 0;
   }
   if(stage==1){
    Type(marker+" ");Click("Пауза");Click("Возобновить");Field().Clear();
    Click("Словарь");Click("+ Добавить");var fields=Find<TextBox>(home).Where(x=>x.IsVisible).ToArray();
    fields[0].Text=";demo";fields[1].Text="line1\r\nline2";Click("Сохранить");
    Click("Главная");Type(";demo ");Check(Field().Text=="line1\r\nline2 ","expand");
    Click("Словарь");
    var search=Find<TextBox>(home).Single(x=>x.IsVisible);
    search.Text="nothing";Pump();Check(!Find<Button>(home).Any(x=>x.Content as string==";demo"),"filter excludes");
    search.Text="LINE2";Pump();Click(";demo");Find<TextBox>(home).Last(x=>x.IsVisible).Text="updated";Click("Сохранить");
    SettingsPage();
    Check(Box("Учитывать тему текста").IsChecked==true,"topic default");
    Check(Box("Реакции зайчика на стиль и темп").IsChecked==true,"scenes default");
    Toggle("Реакции зайчика на стиль и темп");
    Toggle("Учитывать тему текста");Toggle("Note");Click("F9");Toggle("Статистика за сегодня");
    Click("Главная");Type("ghbdtn ");Check(Field().Text=="привет ","correct before F9");Check(Field().IsKeyboardFocused&&home.IsActive,"focused before F9");Check(Key(System.Windows.Input.Key.F9),"F9 handled");Check(Field().Text=="ghbdtn ","F9 restored");
    Check(Counts().Take(3).SequenceEqual(new[]{7,1,1}),"counts before restart");
    Check(!Find<Button>(home).Any(x=>x.Content as string=="Оформление"),"single style");
    SettingsPage();Click("Вид");Click("Плоские клавиши");Click("Правила ↑");
    Check(File.Exists(Path.Combine(dir,"journal.json"))&&!File.Exists(Path.Combine(dir,"theme.ruenit")),"journal preferences only");
   }else if(stage==2){
    VerifyProfile();
    Check(((SolidColorBrush)home.Background).Color==Color.FromRgb(252,242,230),"journal restored");
    Check(((Home)home).theme.Blocks.First()=="controls","controls restored");
    Click("Клавиатура  +");
    Check(Find<Border>(home).Any(x=>x.Width==50&&x.BorderThickness.Bottom==0),"flat keycaps restored");
    Check(Counts().Take(3).SequenceEqual(new[]{7,1,1}),"counts restored");
    Type(";demo ");Check(Field().Text=="updated ","edited rule restored");
    SettingsPage();
    Check(Box("Учитывать тему текста").IsChecked==false,"topic setting restored");
    Check(Box("Реакции зайчика на стиль и темп").IsChecked==false,"scenes setting restored");
    Toggle("Реакции зайчика на стиль и темп");
    Toggle("Учитывать тему текста");Check(Box("Note").IsChecked==true,"profile restored");Toggle("Статистика за сегодня");var saved=Counts()[0];
    Click("Главная");Type("hello ");Check(Counts()[0]==saved,"disabled");
    SettingsPage();Click("Сбросить счётчики");Toggle("Note");
    Click("Словарь");Click("•••");Click("Удалить");
    SettingsPage();Click("Сбросить вид");
    Check(((Home)home).theme.Blocks.First()=="preview"&&((Home)home).theme.Get("keycaps")=="raised","reset appearance");
   }else{
    VerifyProfile();Type(";demo ");Check(Field().Text==";demo ","deletion restored");
    SettingsPage();Check(Box("Note").IsChecked==false&&Box("Статистика за сегодня").IsChecked==false&&!File.Exists(Path.Combine(dir,"day.json")),"reset restored");
   }
   return 0;
  }catch(Exception e){Console.WriteLine(e.GetType().Name+" "+e.StackTrace);return 1;}
  finally{
   F.InputLanguage.CurrentInputLanguage=language;
   Part("Home").GetMethod("Finish").Invoke(home,null);
   if(stage<=3)VerifyProfile();
   if((stage>=3)&&Directory.Exists(dir))Directory.Delete(dir,true);
  }
 }
}




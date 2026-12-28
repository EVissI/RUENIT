using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Collections.Generic;
static class Review {
 static System.Collections.Generic.IEnumerable<T> Controls<T>(DependencyObject root) where T:DependencyObject{
  if(root is T item)yield return item;
  for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)
   foreach(var child in Controls<T>(VisualTreeHelper.GetChild(root,i)))yield return child;
 }
 static byte[] Render(FrameworkElement el,int w,int h,double scale=1){
  el.Measure(new Size(w,h));el.Arrange(new Rect(0,0,w,h));el.UpdateLayout();
  var bmp=new RenderTargetBitmap((int)(w*scale),(int)(h*scale),96*scale,96*scale,PixelFormats.Pbgra32);bmp.Render(el);
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));using var ms=new MemoryStream();encoder.Save(ms);return ms.ToArray();
 }
 static void Logo(){
  File.WriteAllText("artifacts/rabbit.svg",$"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 101 101\"><path fill-rule=\"evenodd\" d=\"{Home.Rabbit}\"/></svg>");
  int[] sizes={16,24,32,48,64,128,256};
  var images=sizes.Select(n=>Render(new System.Windows.Shapes.Path{Data=Geometry.Parse(Home.Rabbit),Stretch=Stretch.Uniform,Fill=Brushes.MediumSlateBlue},n,n)).ToArray();
  using var wr=new BinaryWriter(File.Create("artifacts/rabbit.ico"));wr.Write((short)0);wr.Write((short)1);wr.Write((short)sizes.Length);
  int offset=6+16*sizes.Length;
  for(int i=0;i<sizes.Length;i++){wr.Write((byte)sizes[i]);wr.Write((byte)sizes[i]);wr.Write((short)0);wr.Write((short)1);wr.Write((short)32);wr.Write(images[i].Length);wr.Write(offset);offset+=images[i].Length;}
  foreach(var img in images)wr.Write(img);
  var grid=new System.Windows.Controls.StackPanel();
  foreach(var bg in new[]{Brushes.White,Brushes.Black}){
   var row=new System.Windows.Controls.StackPanel{Orientation=System.Windows.Controls.Orientation.Horizontal,Background=bg};
   foreach(int n in sizes.Take(3))row.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(Home.Rabbit),Stretch=Stretch.Uniform,Fill=Brushes.MediumSlateBlue,Width=n,Height=n,Margin=new Thickness(8)});
   grid.Children.Add(row);
  }
  File.WriteAllBytes("artifacts/logo.png",Render(grid,120,96));
 }
 public static int Run(string[] args){
  if(args[0]=="--test")return Check.Run();
  if(args[0]=="--logo"){Logo();return 0;}
  var watch=Stopwatch.StartNew();
  Meter.Open();
  var win=new Home(args[0] is not ("--idle" or "--flow" or "--resources"),args[0]=="--resources");win.Show();win.UpdateLayout();
  if(args[0]=="--resources"){
   var proc=Process.GetCurrentProcess();
   var box=win.ResourceField;
   win.Activate();box.Focus();
   string input="Првиет helo не исправляеет keybaord ";
   string expected="Привет hello не исправляет keyboard ";
   var clock=Stopwatch.StartNew();
   var cpu=proc.TotalProcessorTime;
   string report=$"roaming={win.Walker!=null} window_ms={watch.ElapsedMilliseconds} processors={Environment.ProcessorCount} start_bytes={proc.WorkingSet64}\n";
   int index=0,fail=0,phase=0;
   var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
   void Record(string phase,double target){
    proc.Refresh();
    double ms=clock.Elapsed.TotalMilliseconds;
    double used=(proc.TotalProcessorTime-cpu).TotalMilliseconds;
    double percent=used*100/ms/Environment.ProcessorCount;
    report+=$"{phase} elapsed_ms={ms:F0} cpu_ms={used:F1} cpu_percent={percent:F3} ws_bytes={proc.WorkingSet64}\n";
    if(percent>target||proc.WorkingSet64>250000000)fail++;
   }
   timer.Tick+=(s,e)=>{
    if(phase==1){
     Record("settling",100);phase=2;clock.Restart();cpu=proc.TotalProcessorTime;
     timer.Interval=TimeSpan.FromSeconds(60);return;
    }
    if(phase==2){
     timer.Stop();Record("idle",.1);
     File.WriteAllText("artifacts/resources.txt",report+$"chars={index} failures={fail}");
     win.Finish();return;
    }
    if(index==0){
     win.Activate();box.Focus();
     timer.Interval=TimeSpan.FromMilliseconds(85);clock.Restart();cpu=proc.TotalProcessorTime;
    }
    if(!box.IsKeyboardFocused){fail++;report+="focus lost\n";}
    else if(index<input.Length*6){
     char c=input[index++%input.Length];
     int pos=Engine.Ru.IndexOf(char.ToLowerInvariant(c));
     int vk=char.ToUpperInvariant(pos>=0?Engine.En[pos]:c);
     var key=new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,PresentationSource.FromVisual(box),Environment.TickCount,System.Windows.Input.KeyInterop.KeyFromVirtualKey(vk)){
      RoutedEvent=System.Windows.Input.Keyboard.PreviewKeyDownEvent
     };
     box.RaiseEvent(key);
     if(!key.Handled)System.Windows.Input.TextCompositionManager.StartComposition(
      new System.Windows.Input.TextComposition(System.Windows.Input.InputManager.Current,box,c.ToString()));
     return;
    }
    Record("typing",2);
    if(box.Text!=string.Concat(Enumerable.Repeat(expected,6)))fail++;
    File.WriteAllText("artifacts/resources.txt",report+$"chars={index} failures={fail}");
    if(index!=input.Length*6){timer.Stop();win.Finish();return;}
    phase=1;clock.Restart();cpu=proc.TotalProcessorTime;timer.Interval=TimeSpan.FromSeconds(32);
   };
   timer.Start();Application.Current.Run();return fail;
  }
  if(args[0]=="--flow"){
   var file="artifacts/flow.txt";File.WriteAllText(file,"");
   if(!win.FieldCheck()){File.AppendAllText(file,"main field FAIL\n");win.Finish();return 5;}
   File.AppendAllText(file,"main field and consent PASS\n");
   win.TrayCheck();File.AppendAllText(file,"tray PASS\n");
   int failed=0;
   foreach(string id in new[]{"Note","Pad"}){
    foreach(bool allow in new[]{false,true}){
     Store.P.Note=Store.P.Pad=allow;Store.P.Stats=true;Store.P.Rules[";sig"]="one\r\ntwo";Store.Save();
     win.Sync();win.Hide();_ = BunnyTrip.Mood;BunnyTrip.Mood=1;
     var info=new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,id+".exe")){UseShellExecute=false};
     info.ArgumentList.Add("--probe");info.ArgumentList.Add(Store.Scope);info.ArgumentList.Add(allow?"yes":"no");
     using var child=Process.Start(info);
     if(!child.WaitForExit(15000)){child.Kill();failed++;continue;}
     File.AppendAllText(file,$"{id} allow={allow} exit={child.ExitCode}\n");if(child.ExitCode!=0)failed++;
    }
   }
   var counts=Meter.Update();File.AppendAllText(file,"counts "+string.Join(",",counts)+"\n");
   int topicKeys="кит и киты я увидел кта ".Length+"кит и киты я увидел кота ".Length;
   if(counts[0]!=2130+2*8+2*4+2*topicKeys||counts[1]!=16+2*2||counts[2]!=6+2*2)failed++;
   win.Finish();return failed;
  }
  if(args[0]=="--idle"){
   var proc=Process.GetCurrentProcess();var cpu=proc.TotalProcessorTime;
   string start=$"Window creation {watch.ElapsedMilliseconds} ms, initial WS {proc.WorkingSet64} bytes";
   var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(60)};
   timer.Tick+=(s,e)=>{timer.Stop();proc.Refresh();File.WriteAllText("artifacts/idle.txt",start+$", CPU {(proc.TotalProcessorTime-cpu).TotalMilliseconds} ms / 60s, WS {proc.WorkingSet64}");win.Finish();};
   timer.Start();Application.Current.Run();return 0;
  }
  var log=new List<string>();
  int failures=0;
  void Test(bool ok,string tag){log.Add(tag+(ok?" PASS":" FAIL"));if(!ok)failures++;File.WriteAllLines("artifacts/desktop.txt",log);}
  foreach(bool compact in new[]{false,true}){
   win.Width=compact?720:1100;win.Height=compact?520:720;win.UpdateLayout();win.theme=Theme.Journal();win.Draw(0);
   {
    var view=(FrameworkElement)win.Content;
    foreach(var (label,value) in new[]{("empty",""),("long","Это длинная строка для проверки переноса слов и прокрутки. Проверяем, как выглядит текст на русском и английском языках. The quick brown fox jumps over the lazy dog.")}){
     win.sample.Text=value;win.UpdateLayout();
     File.WriteAllBytes($"artifacts/journal-{label}-{(compact?"small":"wide")}.png",Render(view,(int)view.ActualWidth,(int)view.ActualHeight));
    }
   }
   win.sample.Text="Привет, мир!";win.UpdateLayout();
   var el=(FrameworkElement)win.Content;
   File.WriteAllBytes($"artifacts/theme0-{(compact?"small":"wide")}.png",Render(el,(int)el.ActualWidth,(int)el.ActualHeight));
   if(compact)foreach(double scale in new[]{1.5,2.0})
    File.WriteAllBytes($"artifacts/render-{scale*100}.png",Render(el,(int)el.ActualWidth,(int)el.ActualHeight,scale));
   foreach(int page in new[]{1,2,4}){
    if(page==1){
     win.Draw(page);win.UpdateLayout();
     File.WriteAllBytes("artifacts/empty-dict-"+(compact?"small":"wide")+".png",Render((FrameworkElement)win.Content,(int)el.ActualWidth,(int)el.ActualHeight));
    }
    if(page==1)foreach(var (a,b) in new[]{("спс","спасибо"),("пж","пожалуйста"),("щас","сейчас"),("мб","может быть")})Store.P.Rules[a]=b;
    win.Draw(page);win.UpdateLayout();
    if(page==1){
     File.WriteAllBytes("artifacts/words-"+(compact?"small":"wide")+".png",Render((FrameworkElement)win.Content,(int)el.ActualWidth,(int)el.ActualHeight));
     Store.P.Rules.Clear();
    }
    if(!compact)File.WriteAllBytes($"artifacts/page-{page}.png",Render((FrameworkElement)win.Content,(int)el.ActualWidth,(int)el.ActualHeight));
    if(compact)File.WriteAllBytes($"artifacts/page-{page}-small.png",Render((FrameworkElement)win.Content,(int)el.ActualWidth,(int)el.ActualHeight));
    if(page==1){
     Controls<System.Windows.Controls.Button>(win).Single(x=>x.Content as string=="+ Добавить").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));win.UpdateLayout();
     File.WriteAllBytes("artifacts/entry-"+(compact?"small":"wide")+".png",Render((FrameworkElement)win.Content,(int)el.ActualWidth,(int)el.ActualHeight));
    }
    if(page==4){
     Controls<System.Windows.Controls.Button>(win).Single(x=>x.Content as string=="Все настройки  ›").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));win.UpdateLayout();
     var panel=(System.Windows.Controls.DockPanel)win.Content;
     var scroll=panel.Children.OfType<System.Windows.Controls.ScrollViewer>().Single();
     var rows=(System.Windows.Controls.Panel)scroll.Content;
     scroll.ScrollToVerticalOffset(0);win.UpdateLayout();
     File.WriteAllBytes("artifacts/apps-"+(compact?"small":"wide")+".png",Render(panel,(int)el.ActualWidth,(int)el.ActualHeight));
     var toggle=Controls<System.Windows.Controls.CheckBox>(rows).Single(b=>b.Content as string=="Реакции зайчика на стиль и темп");
     scroll.ScrollToVerticalOffset(Math.Max(0,toggle.TranslatePoint(new Point(),rows).Y-145));win.UpdateLayout();
     File.WriteAllBytes("artifacts/topics-"+(compact?"small":"wide")+".png",Render(panel,(int)el.ActualWidth,(int)el.ActualHeight));
     Controls<System.Windows.Controls.Button>(win).Single(x=>x.Content as string=="Вид").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));win.UpdateLayout();
     File.WriteAllBytes("artifacts/view-"+(compact?"small":"wide")+".png",Render(panel,(int)el.ActualWidth,(int)el.ActualHeight));
    }
   }
  }
  Test(true,"render");
  // Exercise the real controls in review mode. No desktop adapter is started here.
  Store.P.EditorExclusions=new[]{"Example.exe"};
  win.Width=720;win.Height=520;win.theme=Theme.Journal();win.Draw(0);win.Draw(4);win.UpdateLayout();
  Controls<System.Windows.Controls.Button>(win).Single(x=>x.Content as string=="Все настройки  ›").RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));win.UpdateLayout();
  var settingsPanel=(System.Windows.Controls.DockPanel)win.Content;
  var settingsScroll=settingsPanel.Children.OfType<System.Windows.Controls.ScrollViewer>().Single();
  var settingsRows=(System.Windows.Controls.Panel)settingsScroll.Content;
  var universal=Controls<System.Windows.Controls.WrapPanel>(settingsRows)
   .SelectMany(row=>row.Children.OfType<System.Windows.Controls.CheckBox>())
   .Single(x=>x.Content as string=="Универсальный режим");
  universal.IsChecked=true;win.UpdateLayout();
  Test(Store.P.UniversalEditors&&Store.P.DesktopApps==0,"universal switch independent");
  File.WriteAllBytes("artifacts/universal.png",Render(settingsPanel,(int)settingsPanel.ActualWidth,(int)settingsPanel.ActualHeight));
  var remove=Controls<System.Windows.Controls.StackPanel>(settingsRows)
   .SelectMany(list=>list.Children.OfType<System.Windows.Controls.DockPanel>())
   .SelectMany(row=>row.Children.OfType<System.Windows.Controls.Button>()).Single(b=>b.Content as string=="Убрать");
  remove.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
  Test(Store.P.EditorExclusions.Length==0,"remove exception");
  universal.IsChecked=false;
  Test(!Store.P.UniversalEditors,"universal off again");
  Test(!Store.P.Stats&&!Store.P.Note&&!Store.P.Pad,"defaults");
  Meter.Update(reset:true,t:100);for(int i=0;i<50;i++)Meter.Update(1,t:100);
  Test(Meter.Update(0,1,1,t:159).SequenceEqual(new[]{50,1,1,10})&&Meter.Update(t:160)[3]==0,"counts");
  Test(Meter.Update(reset:true).Sum()==0,"reset");
  Test(!Feedback.Wave(1,30).SequenceEqual(Feedback.Wave(2,30)),"sounds");
  var quiet=Feedback.Wave(1,5);var loud=Feedback.Wave(1,30);
  int Peak(byte[] wav)=>Enumerable.Range(22,wav.Length/2-22).Max(i=>Math.Abs((int)BitConverter.ToInt16(wav,i*2)));
  Test(Peak(quiet)>0&&Peak(loud)>Peak(quiet)*5&&Peak(Feedback.Wave(1,0))==0,"volume");
  var audio=new Profile{Sound=1};
  Test(Feedback.ShouldPlay(audio,false,false)&&!Feedback.ShouldPlay(audio,false,true),"external audio off by default");
  audio.ExternalSound=true;Test(Feedback.ShouldPlay(audio,false,true),"external audio consent");
  audio.Pause=true;Test(!Feedback.ShouldPlay(audio,false,false)&&!Feedback.ShouldPlay(audio,false,true),"pause silent");
  audio.Pause=false;audio.Volume=0;Test(!Feedback.ShouldPlay(audio,false,false),"mute");
  Test(Peak(quiet[..(44+480*2)])>0,"attack in first 10 ms");
  Test(!KeyClips.Render(1,30,1).SequenceEqual(KeyClips.Render(1,30,1,true)),"space resonance");
  if(args[0]=="--sound"){
   using var mix=new KeyMixer();
   var wood=Feedback.Wave(2,5);
   for(int i=0;i<6;i++)mix.Play(i%2==0?quiet:wood,.4f);
   Test(mix.Playing==6,"six overlapping voices");
   System.Threading.Thread.Sleep(350);
   Test(mix.Playing==0,"voices drained");
   for(int i=0;i<32;i++)mix.Play(quiet,.03f);
   Test(mix.Playing is >0 and <=16,"bounded voice pool");
  }
  int opened=0;
  foreach(string url in new[]{Support.Address,"https://boosty.to.evil/test","https://boosty.to/test?ref=x","https://boosty.to/example"})Support.Click(url,x=>opened++);
  Test(opened==1&&!Support.Valid(Support.Address),"support");
  string marker=Guid.NewGuid().ToString("N");var p=Store.P;
  Store.Save();var normal=File.ReadAllBytes(Store.FileOf("settings.json"));
  Store.Save("settings.json",new byte[]{0xff});Test(!Store.Load(),"damaged settings");
  Store.Save("settings.json",normal);Test(Store.Load(),"recover settings");
  var legacy=System.Text.Json.Nodes.JsonNode.Parse(normal).AsObject();
  legacy.Remove("UniversalEditors");legacy.Remove("EditorExclusions");
  Store.Save("settings.json",System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(legacy));
  Test(Store.Load()&&!Store.P.UniversalEditors&&Store.P.EditorExclusions.Length==0,"legacy profile no new access");
  Store.P.UniversalEditors=true;Store.P.EditorExclusions=new[]{"Example.exe"};Store.Save();
  Test(Store.Load()&&Store.P.UniversalEditors&&Store.P.EditorExclusions.SequenceEqual(new[]{"Example.exe"}),"universal profile roundtrip");
  Store.Save("settings.json",normal);Test(Store.Load()&&!Store.P.UniversalEditors&&Store.P.EditorExclusions.Length==0,"restore compatible profile");
  var tmp=new Session(Store.Engine);
  foreach(char c in marker)tmp.Type(c,Store.P,0,true);
  try{throw new InvalidOperationException();}catch{tmp.Clear();}
  Test(tmp.Last==null,"context cleared");
  Store.P.Rules[";sig"]="one\r\ntwo";Store.Save();Test(Store.Load()&&Store.P.Rules[";sig"]=="one\r\ntwo","add");
  Store.P.Rules[";sig"]=marker;Store.Save();Test(Store.Load()&&Store.P.Rules[";sig"]==marker,"edit");
  Store.P.Rules.Clear();Store.Save();Test(Store.Load()&&Store.P.Rules.Count==0,"delete");
  Store.P.Personal.Add("Lunavo");Store.P.Strength=3;Store.Save();
  Store.P=new Profile();
  Test(Store.Load()&&Store.P.Personal.Contains("Lunavo")&&Store.P.Strength==3,"personal dictionary restored");
  Store.P.Personal.Clear();Store.P.Strength=1;Store.Save();
  Test(Store.Load()&&Store.P.Personal.Count==0&&Store.P.Strength==1,"personal dictionary cleared");
  var t=Theme.Import("fixtures/ink-paper.ruenit");Test(t.Get("mascot")=="ink","fixture theme");
  var path=Store.FileOf("round.ruenit");t.Export(path);Test(Theme.Import(path).Bytes.SequenceEqual(t.Bytes),"roundtrip");
  File.Delete(path);t.Sound=Feedback.Wave(1,20);t.Export(path);Test(Theme.Import(path).Sound.SequenceEqual(t.Sound),"wav");
  File.Delete(path);
  using(var zip=ZipFile.Open(path,ZipArchiveMode.Create)){
   using(var s=zip.CreateEntry("manifest.json").Open())s.Write(t.Bytes);
   using(var s=zip.CreateEntry("assets/mascot.png").Open())s.Write(Render(new System.Windows.Shapes.Rectangle{Fill=Brushes.Blue},32,32));
  }
  Test(Theme.Import(path).Skin.PixelWidth==32,"png");
  foreach(string slot in new[]{"assets/mascot.png","assets/key.wav"}){
   File.Delete(path);using(var z=ZipFile.Open(path,ZipArchiveMode.Create)){
    using(var s=z.CreateEntry("manifest.json").Open())s.Write(t.Bytes);
    using(var s=z.CreateEntry(slot).Open())s.Write(new byte[128]);
   }
   bool reject=false;try{Theme.Import(path);}catch{reject=true;}Test(reject,"invalid asset");
  }
  foreach(string key in new[]{"../bad","assets/a.exe","manifest.json","C:/bad","MANIFEST.JSON"}){
   File.Delete(path);using(var z=ZipFile.Open(path,ZipArchiveMode.Create)){z.CreateEntry("manifest.json");z.CreateEntry(key);}
   bool reject=false;try{Theme.Import(path);}catch{reject=true;}Test(reject,"archive");
  }
  foreach(string key in new[]{"schemaVersion","unknown","id","name","colors"}){
   var a=Theme.Journal();a.Root[key]="https://test.invalid";
   bool reject=false;try{Theme.Parse(a.Bytes);}catch{reject=true;}Test(reject,"manifest");
  }
  Test(Directory.GetFiles(Store.Root).All(f=>!File.ReadAllText(f).Contains(marker)),"marker");
  win.Close();return failures;
 }
}




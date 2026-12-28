using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Automation;
using System.Threading;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using F=System.Windows.Forms;
using Microsoft.Win32;

class App {
 [STAThread] static int Main(string[] args){
  using var sockets=args.Length>0&&args[0]!="--resources"?new SocketCheck("RUENIT"):null;
  using var audit=args.Length>0?new NetAudit():null;
  var app=new Application();
  if(args.Length>0){
   Store.Scope=Guid.NewGuid().ToString("N");Store.Root=Path.Combine(Path.GetTempPath(),"Ruenit-"+Store.Scope);
   Directory.CreateDirectory(Store.Root);Directory.CreateDirectory("artifacts");
   try{return Review.Run(args);}
   catch(Exception e){File.WriteAllText("artifacts/failure.txt",e.GetType().Name+" "+e.StackTrace);return 9;}
   finally{audit.Report(args[0] switch{"--idle"=>"idle","--flow"=>"flow","--test"=>"core","--review"=>"review",_=>"other"});Directory.Delete(Store.Root,true);}
  }
  using var single=new Mutex(true,Store.Gate("instance"),out bool first);
  if(!first){MessageBox.Show("RUENIT уже работает. Откройте окно через значок в трее.");return 0;}
  if(File.Exists(Store.FileOf("settings.json"))&&!Store.Load())MessageBox.Show("Настройки не прочитаны. Внешняя обработка отключена.");
  Meter.Open();if(Store.P.Stats)Meter.Restore();
  var window=new Home(false);app.Run(window);return 0;
 }
}
partial class Home:Window {
 public const string Rabbit="M 3,88 Q 8,81 16,73 C 1,70 9,44 28,59 Q 38,50 52,45 L 41,17 C 37,6 51,1 55,12 L 65,39 69,38 60,10 C 58,-1 72,-3 75,7 L 83,38 C 105,43 105,71 83,73 L 92,80 C 99,89 90,98 81,92 Q 48,68 14,97 C 6,104 -3,97 3,88 Z M 78,53 A 5,5 0 1 1 88,53 A 5,5 0 1 1 78,53 Z";
 public Theme theme;
 Profile P=>Store.P;
 readonly bool review;
 bool quit,compact;
 Action adapt;
 int page;
 static readonly System.Collections.Generic.Dictionary<int,string> pages=new(){[0]="Главная",[1]="Словарь",[4]="Настройки",[2]="Звук"};
 F.NotifyIcon icon;
 F.ToolStripMenuItem pause,walk;
 EventWaitHandle note,pad;
 StackPanel body;
 public TextBox sample;
 Bridge bridge;
 DesktopAccess desktop;
 DeskLife life;
 TextBlock metrics;
 Button en,ru;
 string currentLanguage;
 void RefreshLanguage(){
  if(en==null)return;
  string active=F.InputLanguage.CurrentInputLanguage.Culture.TwoLetterISOLanguageName;
  if(currentLanguage==active)return;
  currentLanguage=active;
  foreach(var cap in keys.Values)Legend(cap);
  foreach(var button in new[]{en,ru}){
   bool selected=button.Content.ToString()==active.ToUpperInvariant();
   button.Background=selected?rose:Brushes.Transparent;button.Foreground=fg;
  }
 }
 Button LanguageButton(string code){
  var layout=F.InputLanguage.InstalledInputLanguages.Cast<F.InputLanguage>().FirstOrDefault(x=>x.Culture.TwoLetterISOLanguageName==code);
  var b=Btn(code.ToUpperInvariant(),()=>{
   sample.Focus();bridge.Clear();F.InputLanguage.CurrentInputLanguage=layout;RefreshLanguage();
  });
  b.IsEnabled=layout!=null;b.Padding=M(12,4);b.MinHeight=30;b.FontSize=13;b.FontWeight=FontWeights.SemiBold;b.Margin=M(1,0);
  b.ToolTip=layout==null?"Раскладка не установлена":code=="en"?"Английская раскладка":"Русская раскладка";
  AutomationProperties.SetName(b,b.ToolTip.ToString());return b;
 }
 Button learn;
 TextBlock status;
 string candidate;
 long candidateExpiry;
 void ForgetCandidate(){
  candidate=null;
  if(learn==null)return;
  learn.Content="Добавить исключение";
  learn.Visibility=Visibility.Collapsed;
 }
 readonly System.Collections.Generic.Dictionary<char,Border> keys=new();
 Brush bg,fg,accent,on,paper,soft;
 readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(750)};
 readonly DispatcherTimer flash=new(){Interval=TimeSpan.FromMilliseconds(160)};
 int ticks;
 readonly bool allowWalk;
 internal DeskLife Walker=>life;
 public Home(bool test):this(test,Store.Scope==""){}
 internal Home(bool test,bool allowWalk){
  this.allowWalk=allowWalk;
  review=test;Title="RUENIT";Width=1100;Height=720;MinWidth=640;MinHeight=480;
  FontFamily=new FontFamily("Segoe UI");FontSize=15;UseLayoutRounding=true;
  WindowStartupLocation=WindowStartupLocation.CenterScreen;
  if(!test){
   var area=SystemParameters.WorkArea;
   if(area.Width<Width||area.Height<Height)WindowState=WindowState.Maximized;
   Loaded+=(s,e)=>{if(page==0)sample?.Focus();};
  }
  theme=Theme.Current();
  if(!test)Feedback.Custom=theme.Sound;
  if(!test){
   note=new(false,EventResetMode.ManualReset,Store.Gate("Note"));
   pad=new(false,EventResetMode.ManualReset,Store.Gate("Pad"));
   var menu=new F.ContextMenuStrip();
   menu.Items.Add("Открыть",null,(s,e)=>Open());
   pause=new();pause.Click+=(s,e)=>Pause();menu.Items.Add(pause);
   walk=new("Заяц на рабочем столе");
   walk.Click+=(s,e)=>{P.Roaming=!P.Roaming;Save();if(page==4)Draw(4);};
   menu.Items.Add(walk);
   menu.Items.Add("Выйти",null,(s,e)=>{quit=true;Close();});
   var ico=Path.Combine(AppContext.BaseDirectory,"rabbit.ico");
   icon=new F.NotifyIcon{Icon=File.Exists(ico)?new System.Drawing.Icon(ico):System.Drawing.SystemIcons.Application,Text="RUENIT",ContextMenuStrip=menu,Visible=true};
   icon.DoubleClick+=(s,e)=>Open();
   Closing+=(s,e)=>{
    if(!quit&&!Application.Current.Dispatcher.HasShutdownStarted){
     e.Cancel=true;if(!P.Explained){MessageBox.Show(this,"RUENIT продолжит работу в трее. Дважды щёлкните зайца, чтобы открыть окно. Для завершения выберите «Выйти».","RUENIT");P.Explained=true;Save();}
     sample?.Clear();ForgetCandidate();Hide();return;
    }
    life?.Dispose();life=null;desktop?.Dispose();note.Reset();pad.Reset();timer.Stop();icon.Visible=false;icon.Dispose();Feedback.Stop();Save(false);
    if(P.Stats)try{Meter.Flush();}catch{}
    SystemEvents.SessionSwitch-=Switch;
   };
   SystemEvents.SessionSwitch+=Switch;
   timer.Tick+=(s,e)=>Tick();timer.Start();Gates();
  }
  Deactivated+=(s,e)=>{bridge?.Clear();ForgetCandidate();ResetKeys();Feedback.Stop();};
  flash.Tick+=(s,e)=>{flash.Stop();ResetKeys();};
  SizeChanged+=(s,e)=>{if((ActualWidth<940)!=compact||(e.PreviousSize.Height<580)!=(ActualHeight<580)){
   compact=ActualWidth<940;adapt?.Invoke();
  }};
  PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape&&page!=0){e.Handled=true;Draw(0);}};
  Draw(0);
 }
 void Switch(object s,SessionSwitchEventArgs e){if(e.Reason==SessionSwitchReason.SessionLock)Dispatcher.Invoke(()=>{if(!P.Pause)Pause();sample?.Clear();});}
 public bool FieldCheck(){
  Draw(0);UpdateLayout();Activate();sample.Focus();
  if(!sample.IsKeyboardFocused)return false;
  void Type(string s){foreach(char c in s)TextCompositionManager.StartComposition(new TextComposition(InputManager.Current,sample,c.ToString()));}
  var lang=F.InputLanguage.CurrentInputLanguage;
  try{
   Type("ghbdtn ");if(sample.Text!="привет "||!bridge.Undo())return false;
   Type(" ");if(sample.Text!="ghbdtn  ")return false;
   sample.Clear();Type("ghbdtn ");if(!bridge.Undo())return false;
   Type("ghbdtn ");if(!bridge.Undo()||learn.Visibility!=Visibility.Visible||P.Rules.Count>0)return false;
   candidateExpiry=Environment.TickCount64-1;Tick();
   if(candidate!=null||learn.Visibility!=Visibility.Collapsed||P.Rules.Count>0)return false;
   Type("ghbdtn ");if(!bridge.Undo()||candidate==null)return false;
   learn.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
   if(!P.Rules.ContainsKey("ghbdtn"))return false;
   P.Rules.Clear();Save();Draw(0);UpdateLayout();sample.Focus();
   Type("првиет ");return sample.Text=="привет ";
  }finally{F.InputLanguage.CurrentInputLanguage=lang;}
 }
 internal TextBox ResourceField=>sample;
 public void Finish(){quit=true;Close();}
 public void TrayCheck(){
  P.Explained=true;Close();if(IsVisible)throw new InvalidOperationException();
  Open();pause.PerformClick();if(!P.Pause)throw new InvalidOperationException();
  pause.PerformClick();if(P.Pause)throw new InvalidOperationException();
  bool before=P.Roaming;
  walk.PerformClick();if(P.Roaming==before||walk.Checked!=P.Roaming)throw new InvalidOperationException();
  walk.PerformClick();if(P.Roaming!=before||walk.Checked!=before)throw new InvalidOperationException();
 }
 void Open(){Show();WindowState=WindowState.Normal;Activate();}
 public void Sync()=>Gates(); void Gates(){
  if(review)return;
  bool ok=!P.Pause&&Store.Standard;
  if(allowWalk&&DeskLife.Allowed(theme.Get("motion")=="normal"))life??=new DeskLife();
  else{life?.Dispose();life=null;}
  int enabled=ok?DesktopAccess.Permissions(P):0;
  if(enabled!=0)desktop??=new DesktopAccess(this);
  desktop?.Configure(enabled);
  if(ok&&P.Note)note.Set();else note.Reset();
  if(ok&&P.Pad)pad.Set();else pad.Reset();
  walk.Checked=P.Roaming;
  pause.Text=P.Pause?"Возобновить":"Приостановить";icon.Text=P.Pause?"RUENIT · Пауза":"RUENIT";
 }
 void Save(bool gates=true){
  try{Store.Save();if(gates)Gates();}
  catch{life?.Dispose();life=null;desktop?.Configure(0);note?.Reset();pad?.Reset();P.Pause=true;MessageBox.Show("Запись недоступна. Обработка остановлена.");}
 }
 void Pause(){P.Pause=!P.Pause;bridge?.Clear();Feedback.Stop();Save();Draw(page);}
 void Tick(){
  Feedback.Tick();if(desktop?.Current is null or 0)bridge?.Tick();RefreshLanguage();
  if(candidate!=null&&Environment.TickCount64>=candidateExpiry)ForgetCandidate();
  if(P.Stats){
   if(metrics!=null)Stats();
   if(++ticks%13==0)try{Meter.Flush();}catch{P.Stats=false;Save();Draw(page);}
  }
 }
 void Stats(){var a=Meter.Update();metrics.Text=$"Сегодня     {a[0]} нажатий      {a[1]} замен      {a[2]} отмен       {a[3]} WPM";}
 static Thickness M(double x=0,double y=0)=>new(x,y,x,y);
 StackPanel Row()=>new(){Orientation=Orientation.Horizontal};
 TextBlock Txt(string text,double size=15,bool bold=false)=>new(){Text=text,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Foreground=fg,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap,Margin=M(0,5)};
 Button Btn(string name,Action act,bool primary=false){
  var b=new Button{Content=name,Background=primary?accent:surface,Foreground=primary?on:fg,Padding=M(14,8),BorderThickness=M(),Margin=new Thickness(0,3,7,3),Cursor=Cursors.Hand,HorizontalContentAlignment=HorizontalAlignment.Center,MinHeight=36};
  var border=new FrameworkElementFactory(typeof(Border));border.SetValue(Border.CornerRadiusProperty,new CornerRadius(3));
  border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(BackgroundProperty));
  var cp=new FrameworkElementFactory(typeof(ContentPresenter));cp.SetValue(MarginProperty,new TemplateBindingExtension(PaddingProperty));cp.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);cp.SetValue(HorizontalAlignmentProperty,new TemplateBindingExtension(HorizontalContentAlignmentProperty));
  border.AppendChild(cp);var template=new ControlTemplate(typeof(Button)){VisualTree=border};
  var hover=new Trigger{Property=IsMouseOverProperty,Value=true};
  hover.Setters.Add(new Setter(OpacityProperty,.78));template.Triggers.Add(hover);
  var press=new Trigger{Property=Button.IsPressedProperty,Value=true};
  press.Setters.Add(new Setter(OpacityProperty,.58));template.Triggers.Add(press);b.Template=template;
  b.Click+=(s,e)=>act();return b;
 }
 TextBox Field(string hint,int h=42){
  var b=new TextBox{Height=h,Background=paper,Foreground=fg,CaretBrush=fg,Padding=M(10,6),BorderBrush=accent,BorderThickness=new Thickness(0,0,0,2),Margin=M(0,6),VerticalContentAlignment=VerticalAlignment.Center};
  AutomationProperties.SetName(b,hint);return b;
 }
 CheckBox Toggle(string name,bool value,Action<bool> set){
  var b=new CheckBox{IsChecked=value,Content=name,Foreground=fg,VerticalContentAlignment=VerticalAlignment.Center,Padding=M(7,0),Margin=new Thickness(0,9,20,9),Cursor=Cursors.Hand};
  if(theme.Get("switches")=="round"){
   var panel=new FrameworkElementFactory(typeof(StackPanel));panel.SetValue(StackPanel.OrientationProperty,Orientation.Horizontal);
   var pill=new FrameworkElementFactory(typeof(Border),"pill");pill.SetValue(Border.CornerRadiusProperty,new CornerRadius(12));pill.SetValue(WidthProperty,36d);pill.SetValue(HeightProperty,21d);pill.SetValue(BackgroundProperty,Brushes.Gray);
   var dot=new FrameworkElementFactory(typeof(Border),"dot");dot.SetValue(Border.CornerRadiusProperty,new CornerRadius(9));dot.SetValue(WidthProperty,15d);dot.SetValue(HeightProperty,15d);dot.SetValue(MarginProperty,M(3,0));dot.SetValue(BackgroundProperty,Brushes.White);dot.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Left);
   pill.AppendChild(dot);panel.AppendChild(pill);var cp=new FrameworkElementFactory(typeof(ContentPresenter));cp.SetValue(MarginProperty,M(8,0));panel.AppendChild(cp);
   var template=new ControlTemplate(typeof(CheckBox)){VisualTree=panel};var tr=new Trigger{Property=CheckBox.IsCheckedProperty,Value=true};tr.Setters.Add(new Setter(BackgroundProperty,mint,"pill"));tr.Setters.Add(new Setter(HorizontalAlignmentProperty,HorizontalAlignment.Right,"dot"));tr.Setters.Add(new Setter(BackgroundProperty,fg,"dot"));template.Triggers.Add(tr);b.Template=template;
  }
  void Changed(object sender,RoutedEventArgs e){set(b.IsChecked==true);Save();}
  b.Checked+=Changed;b.Unchecked+=Changed;return b;
 }
 void Add(UIElement el)=>(section??body).Children.Add(el);
 void Line(params UIElement[] items){var w=new WrapPanel{Margin=M(0,5)};foreach(var i in items)w.Children.Add(i);Add(w);}
 void Heading(string s)=>Group(s);
 public void Draw(int index){
  if(index!=page&&!changingDepth)details=false;
  double restore=page==index&&index==4?viewport.VerticalOffset:0;
  page=index;bridge?.Clear();bridge=null;metrics=null;en=ru=null;currentLanguage=null;keys.Clear();ForgetCandidate();learn=null;
  var old=sample;sample=null;
  bg=theme.Brush("background");fg=theme.Brush("foreground");accent=theme.Brush("accent");on=theme.Brush("onAccent");
  Background=bg;Foreground=fg;
  JournalShell();
  if(page==0){
   foreach(var block in theme.Blocks){
    if(block=="preview")Preview(old);
    if(block=="keyboard")KeyboardPanel();
    if(block=="controls"){Controls();JournalLanguages();}
    if(block=="stats"&&P.Stats){metrics=Txt("");Add(metrics);Stats();}
   }
   
  }else if(page==1)Rules();else if(page==2)Audio();else Settings();
  adapt();
  if(restore>0&&!changingDepth)viewport.ScrollToVerticalOffset(restore);
  changingDepth=false;
 }
 void Controls(){
  var controls=new WrapPanel();
  foreach(var item in new[]{Toggle("Раскладка",P.Layout,x=>P.Layout=x),Toggle("Опечатки",P.Spell,x=>P.Spell=x),Toggle("Заглавные",P.Caps,x=>P.Caps=x),Toggle("Пунктуация",P.Punctuation,x=>P.Punctuation=x)})controls.Children.Add(item);
  JournalSwitches(controls);
 }
 void Preview(TextBox old){
  var editor=JournalEditor();
  var b=sample=Field("Проверка ввода");b.FontSize=22;b.AcceptsReturn=true;b.TextWrapping=TextWrapping.Wrap;b.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
  if(old!=null){b.Text=old.Text;b.Select(old.SelectionStart,old.SelectionLength);}
  Bunny pet=null;
  if(P.BunnyHome&&!review&&!P.Pause){
   pet=Bunny.Bind(b,()=>IsActive&&b.IsKeyboardFocused&&!P.Pause&&P.BunnyHome,
    theme.Get("mascot")=="ink"?fg:accent,bg,theme.Get("motion")=="normal");
   b.VerticalContentAlignment=VerticalAlignment.Top;
  }
  b.BorderThickness=M();b.Margin=M();b.Padding=M(0,6);b.VerticalContentAlignment=VerticalAlignment.Top;
  b.Height=double.NaN;
  var input=inputArea=new Grid();
  input.Children.Add(pet!=null?Bunny.Wrap(b,pet):b);
  JournalInput(b,input);
  editor.Children.Add(input);
  learn=Btn("Добавить исключение",()=>{if(candidate!=null&&Environment.TickCount64<candidateExpiry){P.Rules[candidate]="";Save();Draw(1);}});learn.Visibility=Visibility.Collapsed;Add(learn);
  bridge=new Bridge{Pet=pet,Allowed=()=>b.IsKeyboardFocused&&!P.Pause&&IsActive,Activity=(c,a,u)=>{Feedback.Act(c,a,u,false);pet?.Input(c,a,u);},Learn=s=>{candidateExpiry=Environment.TickCount64+15000;candidate=s;learn.Content="Не исправлять «"+s+"»";learn.Visibility=Visibility.Visible;}};
  b.PreviewKeyDown+=(s,e)=>{
   if(P.Pause||!IsActive||!b.IsKeyboardFocused)return;
   if(e.Key is Key.Space or Key.Back or Key.Delete or Key.Enter)ForgetCandidate();
   Highlight((char)KeyInterop.VirtualKeyFromKey(e.Key));
  };
  bridge.Bind(b);
  b.LostKeyboardFocus+=(s,e)=>{ResetKeys();Feedback.Stop();};
  b.PreviewTextInput+=(s,e)=>ForgetCandidate();
 }
 Border litKey;
 void ResetKeys(){
  if(litKey==null)return;
  litKey.Background=keyFace;
  Legend(litKey);
  litKey.RenderTransform=Transform.Identity;
  litKey=null;
 }
 void Highlight(char key){
  ResetKeys();if(!keys.TryGetValue(key,out var cap))return;
  litKey=cap;cap.Background=accent;Legend(cap,true);
  if(P.Motion&&SystemParameters.ClientAreaAnimation&&theme.Get("motion")=="normal"){
   cap.RenderTransform=new TranslateTransform();
   cap.RenderTransform.BeginAnimation(TranslateTransform.YProperty,new System.Windows.Media.Animation.DoubleAnimation(3,0,TimeSpan.FromMilliseconds(140)));
  }
  flash.Stop();flash.Start();
 }
 void Legend(Border cap,bool flash=false){
  if(cap.Child is not TextBlock text)return;
  bool russian=currentLanguage=="ru";
  var first=text.Inlines.FirstInline;var last=text.Inlines.LastInline;
  first.FontSize=russian?12:16;last.FontSize=russian?16:12;
  first.Foreground=flash?on:russian?muted:fg;last.Foreground=flash?on:russian?fg:muted;
 }
 void KeyboardPanel(){
  var keyboard=new StackPanel{Margin=M(0,2)};
  string[] rows={"`QWERTYUIOP[]","ASDFGHJKL;'","ZXCVBNM,."};
  foreach(var row in rows){
   var r=Row();r.HorizontalAlignment=HorizontalAlignment.Center;
   foreach(var c in row){
    int i=Engine.En.IndexOf(char.ToLowerInvariant(c));
    var t=Txt(c.ToString(),16,true);t.HorizontalAlignment=HorizontalAlignment.Center;
    t.Inlines.Add(new System.Windows.Documents.Run("  "+char.ToUpperInvariant(Engine.Ru[i])){FontSize=12,Foreground=muted});
    var cap=new Border{Background=keyFace,Child=t,CornerRadius=new CornerRadius(8),Width=50,Height=46,Margin=M(3,3),BorderBrush=soft,BorderThickness=new Thickness(0,0,0,theme.Get("keycaps")=="flat"?0:4)};
    Legend(cap);keys[c switch{'`'=>(char)192,'['=>(char)219,']'=>(char)221,';'=>(char)186,'\''=>(char)222,','=>(char)188,'.'=>(char)190,_=>c}]=cap;r.Children.Add(cap);
   }
   keyboard.Children.Add(r);
  }
  var space=new Border{Background=keyFace,Width=292,Height=32,CornerRadius=new CornerRadius(8),Margin=M(0,4),BorderBrush=soft,BorderThickness=new Thickness(0,0,0,3)};
  keyboard.Children.Add(space);keys[' ']=space;
  var keyboardCase=new Border{Background=tray,CornerRadius=new CornerRadius(3),Padding=M(14,12),Margin=M(0,16),Child=boardView=new Viewbox{Child=keyboard,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,MaxHeight=compact?146:204}};
  JournalKeyboard(keyboardCase);
 }
 void Rules(){
  var formTitle=Group("Новая запись");
  var key=Field("Слово или сокращение");var val=Field("Замена",86);val.AcceptsReturn=true;val.TextWrapping=TextWrapping.Wrap;
  key.FontFamily=val.FontFamily=serif;key.FontSize=val.FontSize=19;
  var entry=new DockPanel();
  Add(Print("Слово или сокращение",19));Add(entry);
  Add(Print("Замена",19));Add(InputFrame(val));
  Add(Muted("Пустая замена сохраняет исключение. Регистр сокращения важен."));
  var preview=Txt("");Add(preview);string edit=null;
  void ShowRule(){preview.Text=key.Text+" → "+(val.Text==""?"оставить как есть":val.Text);}
  key.TextChanged+=(s,e)=>ShowRule();val.TextChanged+=(s,e)=>ShowRule();
  Line(Btn("Сохранить",()=>{
   if(!System.Text.RegularExpressions.Regex.IsMatch(key.Text,@"\A;?[\p{L}_-]{1,32}\z")||val.Text.Length>1024){preview.Text="Нужен один триггер до 32 букв и замена до 1024 знаков.";return;}
   if(edit!=key.Text&&P.Rules.ContainsKey(key.Text)){preview.Text="Такое правило уже есть. Выберите его в списке.";return;}
   if(edit!=null)P.Rules.Remove(edit);P.Rules[key.Text]=val.Text;Save();Draw(1);
  },true),Btn("Очистить",()=>Draw(1)));
  var addWord=Btn("Добавить слово",()=>{
   string term=key.Text.Trim();
   if(!System.Text.RegularExpressions.Regex.IsMatch(term,@"\A(?:[a-zA-Z]{2,32}|[а-яА-ЯёЁ]{2,32})\z")||val.Text!=""){
    preview.Text="Введите одно слово из 2-32 букв. Поле замены оставьте пустым.";return;
   }
   if(P.Personal.Concat(P.Rules.Keys).Any(x=>x.Equals(term,StringComparison.OrdinalIgnoreCase))){
    preview.Text="Такое слово или правило уже есть.";return;
   }
   P.Personal.Add(term);Save();Draw(1);
  });
  addWord.Margin=new Thickness(10,6,0,6);DockPanel.SetDock(addWord,Dock.Right);
  entry.Children.Add(addWord);entry.Children.Add(InputFrame(key));
  WordIndex(key,val,text=>{formTitle.Text="Изменить правило";edit=text;});
 }
 void Audio(){
  var names=theme.Sound==null?new[]{"Тишина","Щелчок","Дерево"}:new[]{"Тишина","Щелчок","Дерево","Из пресета"};
  void Play(int i){Feedback.Stop();P.Sound=i;Save();Feedback.Act('a',false,false,false,true);Draw(2);}
  SoundPage(names,Play);
 }
 string Applications()=>string.Join(", ",new[]{P.Note?"Note":"",P.Pad?"Pad":"",P.UniversalEditors?"WinForms и WPF":""}.Concat(DesktopAccess.Names(P.DesktopApps)).Where(x=>x!=""));
 void UpdatePermissions(){
  if(!P.Pause&&Store.Standard&&status!=null){
   string apps=Applications();
   status.Text=apps==""?"Только тестовое поле":"Тестовое поле и "+apps;
  }
 }
 void UniversalSettings(){
  var enable=Toggle("Универсальный режим",P.UniversalEditors,x=>{P.UniversalEditors=x;UpdatePermissions();});
  enable.IsEnabled=Store.Standard;
  var list=new StackPanel();
  var note=Txt("",14);
  void Refresh(){
   list.Children.Clear();
   note.Text=P.EditorExclusions.Length==0?"Нет исключений":"Исключения по имени файла для всех папок";
   foreach(var name in P.EditorExclusions){
    var row=new DockPanel();
    var remove=Btn("Убрать",()=>{
     P.EditorExclusions=P.EditorExclusions.Where(x=>!StringComparer.OrdinalIgnoreCase.Equals(x,name)).ToArray();
     Save();Refresh();
    });
    AutomationProperties.SetName(remove,"Убрать из исключений "+name);
    DockPanel.SetDock(remove,Dock.Right);
    row.Children.Add(remove);
    row.Children.Add(Txt(name,14));list.Children.Add(row);
   }
  }
  var choose=Btn("Исключить программу",()=>{
   var picker=new OpenFileDialog{Title="Исключить из универсального режима",Filter="Программы Windows (*.exe)|*.exe",
    CheckFileExists=true,Multiselect=true,RestoreDirectory=true};
   if(picker.ShowDialog(this)!=true)return;
   var names=picker.SafeFileNames;
   if(names.Any(x=>!x.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))){
    note.Text="Выберите исполняемый файл с расширением .exe.";return;
   }
   P.EditorExclusions=P.EditorExclusions.Concat(names).Distinct(StringComparer.OrdinalIgnoreCase)
    .OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray();
   Save();Refresh();
  });
  Line(enable,choose);
  Add(Txt("Разрешает обработку текста у курсора в стандартных полях других программ WinForms и WPF. Перед вводом секретов в обычное поле включите паузу.",14));
  Add(note);Add(list);Refresh();
 }
 void Settings(){
  if(!details){QuickSettings();return;}
  Heading("Приложения Windows");
  UniversalSettings();
  Heading("Индивидуальные разрешения");
  Add(Txt("Эти программы подключаются отдельно. Поля пароля, адресная строка браузера и выделенный текст пропускаются.",14));
  foreach(var pair in DesktopAccess.Apps){
   int id=pair.Key;
   var toggle=Toggle(pair.Value,(P.DesktopApps&id)!=0,x=>{P.DesktopApps=x?P.DesktopApps|id:P.DesktopApps&~id;UpdatePermissions();});
   toggle.IsEnabled=Store.Standard;toggle.Width=136;Line(toggle,Txt(DesktopAccess.Description(id),14));
  }
  Line(Toggle("Зайчик рядом с курсором",P.DesktopBunny,x=>P.DesktopBunny=x),Btn("Настроить звук",()=>Draw(2)));
  Add(Txt("Для щелчков выберите звук и разрешите его в редакторах. Внешние приложения могут ограничивать доступ к курсору.",14));
  Heading("Редакторы из комплекта");
  foreach(var id in new[]{"Note","Pad"}){
   bool n=id=="Note";
   Line(Toggle(id,n?P.Note:P.Pad,x=>{if(n)P.Note=x;else P.Pad=x;UpdatePermissions();}),Btn("Открыть "+id,()=>Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,id+".exe")){UseShellExecute=false})));
  }
  Heading("Отмена и статистика");
  Add(Txt("Backspace сразу после замены вернёт исходное слово без пробела или знака. Для отмены с сохранением разделителя выберите клавишу.",14));
  Line(Btn("F8",()=>{P.AltUndo=false;Save();Draw(4);},!P.AltUndo),Btn("F9",()=>{P.AltUndo=true;Save();Draw(4);},P.AltUndo),Txt("Отмена последней замены в течение 15 секунд"));
  Line(Toggle("Статистика за сегодня",P.Stats,x=>{P.Stats=x;if(!x)Meter.Flush();else Meter.Restore();Draw(4);}),Btn("Сбросить счётчики",()=>{Meter.Update(reset:true);File.Delete(Store.FileOf("day.json"));}));
  Heading("Режим исправления");
  for(int row=0;row<2;row++){
   Button Mode(int n)=>Btn(modes[n],()=>{P.Strength=n;Save();Draw(4);},P.Strength==n);
   Line(Mode(2*row),Mode(2*row+1));
  }
  Add(Txt(new[]{"Только уверенные исправления с одной или двумя ошибками.","Учитывает контекст и несколько ошибок в слове.","Также исправляет смешанные буквы, повторы и пробелы в знакомых фразах.","Также проверяет сдвиг рук на клавиатуре. Ошибочных замен может быть больше."}[P.Strength],14));
  var topics=Toggle("Учитывать тему текста",P.Topics,x=>{P.Topics=x;bridge?.Clear();});
  topics.IsEnabled=P.Strength==1;Add(topics);
  Add(Txt("В режиме «Стандартный» повторы и связанные слова помогают выбрать исправление. Счётчики сбрасываются при выходе из поля или через 15 секунд без ввода.",14));
  var scenes=Toggle("Реакции зайчика на стиль и темп",P.Scenarios,x=>{P.Scenarios=x;bridge?.Clear();});
  scenes.IsEnabled=P.Strength==1;Add(scenes);
  Add(Txt("В стандартном режиме заяц меняет образ при наборе. Отключение реакций сохраняет все исправления.",14));
  Heading("Подсказки");
  Add(Toggle("Предлагать спорные замены у зайца (Tab)",P.Hints,x=>P.Hints=x));
  Add(Txt("Tab принимает подсказку, пока она видна. Без подсказки Tab работает как обычно.",14));
  Add(Toggle("Учитывать мои подтверждения до выхода",P.Adapt,x=>P.Adapt=x));
  Add(Txt("Запоминаются только счётчики соседних клавиш в этом приложении. Выключение очищает их.",14));
  Heading("Заяц на рабочем столе");
  Add(Toggle("Разрешить прогулки",P.Roaming,x=>P.Roaming=x));
  Add(Txt("В перерывах заяц гуляет поверх окон. Начните печатать в разрешённом поле, и он прыгнет к строке. Пауза и отключение анимации останавливают прогулки.",14));
  Add(Toggle("Играть с зайцем мышью",P.BunnyMouse,x=>P.BunnyMouse=x));
  Add(Txt("Проведите по голове туда и обратно, чтобы погладить. Левый щелчок - прыжок, правый - морковка. Зажмите левую кнопку и перетащите зайца.",14));
  Heading("Заяц в поле ввода");
  Line(Toggle("В RUENIT",P.BunnyHome,x=>P.BunnyHome=x),Toggle("В Note",P.BunnyNote,x=>P.BunnyNote=x),Toggle("В Pad",P.BunnyPad,x=>P.BunnyPad=x));
  Add(Txt("В редакторах заяц появится только после разрешения обработки ввода.",14));
  Add(Toggle("Анимация клавиш и зайца",P.Motion,x=>P.Motion=x));
  LayoutSettings();
  Heading("О программе");Add(Txt($"RUENIT {typeof(Home).Assembly.GetName().Version!.ToString(3)}   ·   Локальная сборка"));
  if(Support.Valid(Support.Address))Add(Btn("Поддержать автора",()=>Support.Click(Support.Address,s=>Process.Start(new ProcessStartInfo(s){UseShellExecute=true}))));
 }
 void LayoutSettings(){
  Heading("Вид проверки");
  void Change(Action<Theme> change){
   try{
    var t=theme.Copy();change(t);
    Store.Save("journal.json",t.Bytes);
    theme=t;
    // The desktop pet and open editors reload motion settings on a profile update.
    Save();Draw(4);
   }catch{MessageBox.Show("Не удалось сохранить вид проверки.");}
  }
  var names=new System.Collections.Generic.Dictionary<string,string>{{"preview","Поле"},{"controls","Правила"},{"keyboard","Клавиши"},{"stats","Статистика"}};
  void Blocks(string[] v){Change(t=>t.Layout["blocks"]=JsonSerializer.SerializeToNode(v));}
  Add(Muted("Нажмите на название, чтобы поднять блок на одну строку."));
  var blocks=theme.Blocks;
  Line(blocks.Select((k,i)=>Btn(names[k]+" ↑",()=>{if(i>0){(blocks[i],blocks[i-1])=(blocks[i-1],blocks[i]);Blocks(blocks);}})).ToArray());
  Line(new[]{"keyboard","stats"}.Select(k=>Btn((blocks.Contains(k)?"Скрыть ":"Показать ")+(k=="keyboard"?"клавиши":"статистику"),()=>Blocks(blocks.Contains(k)?blocks.Except(new[]{k}).ToArray():blocks.Append(k).ToArray()))).ToArray());
  Button Variant(string k,string title,string a,string b)=>Btn(title,()=>Change(t=>t.Parts[k]=t.Get(k)==a?b:a),theme.Get(k)==b);
  Line(Variant("switches","Квадратные флажки","round","square"),Variant("keycaps","Плоские клавиши","raised","flat"),Variant("mascot","Монохромный заяц","accent","ink"),Variant("motion","Без анимации","normal","reduced"));
  Line(Btn("Сбросить вид",()=>Change(t=>t.Root=Theme.Journal().Root)));
 }
}

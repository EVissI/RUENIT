using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
using System.Windows.Input;

partial class Home {
 Button addEntry;
 void WordIndex(TextBox key,TextBox value,Action<string> edit){
  var form=(Border)section.Parent;
  form.Visibility=Visibility.Collapsed;
  section=null;
  var search=Field("Поиск по словарю",compact?42:55);search.FontSize=compact?23:29;search.FontFamily=serif;search.FontStyle=FontStyles.Italic;
  search.Padding=M(0,4);search.BorderThickness=M();search.Background=Brushes.Transparent;
  var placeholder=Print("Найти слово",compact?23:29,true);placeholder.Foreground=muted;placeholder.IsHitTestVisible=false;
  var box=new Grid();box.Children.Add(search);box.Children.Add(placeholder);
  var filter=Rule(box);filter.Margin=new Thickness(0,compact?0:8,0,compact?6:20);Add(filter);
  var rows=new StackPanel();Add(rows);
  void Open(string text){
   form.Visibility=Visibility.Visible;filter.Visibility=rows.Visibility=Visibility.Collapsed;
   addEntry.Content="К списку";
   if(text!=null){edit(text);key.Text=text;value.Text=P.Rules[text];}
   key.Focus();viewport.ScrollToTop();
  }
  addEntry.Click+=(s,e)=>{if(form.Visibility==Visibility.Visible)Draw(1);else Open(null);};
  Border activeMenu=null;
  void RowOf(UIElement word,UIElement replacement,UIElement remove){
   var row=new Grid{Margin=M(4,compact?6:13)};
   foreach(var weight in new[]{.38,.46,.16})row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(weight,GridUnitType.Star)});
   if(word is Button){
    var arrow=Print("→",29);arrow.HorizontalAlignment=HorizontalAlignment.Right;arrow.Margin=M(15,0);
    row.Children.Add(arrow);((Button)word).Margin=new Thickness(0,0,52,0);
   }
   row.Children.Add(word);Grid.SetColumn(replacement,1);row.Children.Add(replacement);
   if(remove==null){rows.Children.Add(Rule(row));return;}
   var actions=Row();actions.HorizontalAlignment=HorizontalAlignment.Right;
   var menu=new Border{Child=actions,Visibility=Visibility.Collapsed,Padding=M(0,6)};
   if(word is Button editWord)actions.Children.Add(JournalButton("Изменить",()=>Open((string)editWord.Content)));
   actions.Children.Add(remove);
   var more=JournalButton("•••",()=>{
    if(activeMenu!=null&&activeMenu!=menu)activeMenu.Visibility=Visibility.Collapsed;
    activeMenu=menu;menu.Visibility=menu.IsVisible?Visibility.Collapsed:Visibility.Visible;
    if(menu.IsVisible)menu.BringIntoView();
   });
   more.FontSize=16;more.Padding=M(6,0);more.HorizontalAlignment=HorizontalAlignment.Right;
   AutomationProperties.SetName(more,"Действия со словом "+(word is Button b?b.Content:((TextBlock)word).Text));
   Grid.SetColumn(more,2);row.Children.Add(more);
   var entry=new StackPanel();entry.Children.Add(row);entry.Children.Add(menu);rows.Children.Add(Rule(entry));
  }
  void Refresh(){
   activeMenu=null;
   placeholder.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
   rows.Children.Clear();
   var query=search.Text.Trim();
   bool Match(string text)=>text.Contains(query,StringComparison.OrdinalIgnoreCase);
   var a=Print("Ввод",compact?23:28);var b=Print("Замена",compact?23:28);a.FontWeight=b.FontWeight=FontWeights.Bold;RowOf(a,b,null);
   Button Remove(string name,Action action){
    var button=JournalButton(name,action);
    button.Foreground=accent;button.Padding=M(8,0);
    AutomationProperties.SetName(button,name);button.HorizontalAlignment=HorizontalAlignment.Right;return button;
   }
   foreach(var pair in P.Rules.Where(p=>Match(p.Key)||Match(p.Value)).OrderBy(p=>p.Key)){
    var word=JournalButton(pair.Key,()=>Open(pair.Key));word.FontStyle=FontStyles.Italic;word.FontSize=compact?24:31;
    word.HorizontalContentAlignment=HorizontalAlignment.Left;word.Padding=M(0,2);word.ToolTip="Изменить правило";
    var display=new FrameworkElementFactory(typeof(TextBlock));display.SetValue(TextBlock.TextProperty,pair.Key);
    display.SetValue(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis);word.ContentTemplate=new DataTemplate{VisualTree=display};
    var result=Print(pair.Value==""?"Без замены":pair.Value,compact?22:29);
    result.MaxHeight=75;result.TextTrimming=TextTrimming.CharacterEllipsis;result.ToolTip=pair.Value;
    RowOf(word,result,Remove("Удалить",()=>{P.Rules.Remove(pair.Key);Save();Refresh();}));
   }
   foreach(string term in P.Personal.Where(Match).OrderBy(x=>x))
    RowOf(Print(term,21,true),Muted("Личное слово"),Remove("Убрать слово",()=>{P.Personal.Remove(term);Save();Refresh();}));
   if(rows.Children.Count==1){
    rows.Children.Clear();
    if(query.Length>0){
     var empty=Print("Совпадений нет",26,true);empty.Margin=M(0,8);rows.Children.Add(empty);
    }else{
     var example=Print("спс → спасибо",60,true);
     var fit=new Viewbox{Child=example,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,compact?6:15,0,9)};
     rows.Children.Add(fit);
     var help=Print("Сохраните сокращение, и оно развернётся по пробелу.",compact?17:20);
     help.Foreground=muted;rows.Children.Add(help);
     var start=JournalButton("Попробовать  →",()=>{Open(null);key.Text="спс";value.Text="спасибо";value.Focus();value.SelectAll();},true);
     start.HorizontalAlignment=HorizontalAlignment.Left;start.Margin=M(0,compact?12:22);start.Padding=M(16,7);rows.Children.Add(start);
    }
   }
  }
  search.TextChanged+=(s,e)=>Refresh();Refresh();
 }
 static readonly FontFamily serif=new("Georgia");
 static readonly Brush rose=new SolidColorBrush(Color.FromRgb(251,184,190));
 static readonly Brush mint=new SolidColorBrush(Color.FromRgb(177,208,193));
 static readonly Brush pencil=new SolidColorBrush(Color.FromRgb(244,119,140));
 bool showBoard;
 DockPanel languageLine;
 StackPanel journalSwitches;
 TextBlock journalTitle;
 static readonly System.Collections.Generic.Dictionary<string,WeakReference<BitmapSource>> plates=new();
 // The first illustration is a crop of the approved sheet. All controls are live WPF elements.
 static Border Plate(string name,Int32Rect area,AlignmentX alignment=AlignmentX.Center,AlignmentY vertical=AlignmentY.Center){
  if(!plates.TryGetValue(name,out var cached)||!cached.TryGetTarget(out var source)){
   var image=new BitmapImage();
   image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
   image.UriSource=new Uri("pack://application:,,,/RUENIT;component/Journal/"+name+".png");
   if(area.IsEmpty)image.DecodePixelWidth=800;else image.SourceRect=area;
   image.EndInit();image.Freeze();
   source=image;plates[name]=new(source);
  }
  var art=new ImageBrush(source){Stretch=Stretch.UniformToFill,AlignmentX=alignment,AlignmentY=vertical};
  RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.HighQuality);
  return new Border{Background=art,IsHitTestVisible=false};
 }
 TextBlock Print(string text,double size,bool italic=false){
  var t=Txt(text,size);t.FontFamily=serif;t.FontStyle=italic?FontStyles.Italic:FontStyles.Normal;
  t.Margin=M();return t;
 }
 Border Rule(UIElement child,double bottom=1)=>new(){Child=child,BorderBrush=line,BorderThickness=new Thickness(0,0,0,bottom)};
 Button JournalButton(string name,Action action,bool selected=false){
  var b=Btn(name,action);b.FontFamily=serif;b.FontSize=19;b.Margin=M(1,0);b.Padding=M(14,4);
  b.Background=selected?rose:Brushes.Transparent;b.MinHeight=30;
  b.MouseEnter+=(s,e)=>b.Background=rose;
  b.MouseLeave+=(s,e)=>b.Background=selected?rose:Brushes.Transparent;
  return b;
 }
 void JournalShell(){
  section=null;boardView=null;shortcuts=null;inputArea=null;status=null;
  languageLine=null;journalSwitches=null;journalTitle=null;sizePage=null;correctionGroup=null;
  paper=bg;muted=Mix(bg,fg,.72);line=Mix(bg,fg,.74);surface=Mix(bg,fg,.075);
  keyFace=bg;tray=mint;soft=Mix(mint,fg,.17);tint=rose;
  var root=new DockPanel{Background=bg};Content=root;
  var bar=new DockPanel{LastChildFill=false,Background=mint};
  var header=Rule(bar);DockPanel.SetDock(header,Dock.Top);root.Children.Add(header);
  var logo=Print("RUENIT",29,true);logo.FontFamily=new FontFamily("Arial Black");logo.FontWeight=FontWeights.Black;logo.LayoutTransform=new SkewTransform(-13,0);
  var mark=new Border{Child=logo,BorderBrush=fg,BorderThickness=new Thickness(0,0,1,0),VerticalAlignment=VerticalAlignment.Center};
  bar.Children.Add(mark);
  var nav=Row();
  foreach(int i in pages.Keys){
   var tab=JournalButton(pages[i],()=>Draw(i),i==page);
   if(i==0){
    var label=new FrameworkElementFactory(typeof(TextBlock));label.SetValue(TextBlock.TextProperty,"Проверка");
    tab.ContentTemplate=new DataTemplate{VisualTree=label};AutomationProperties.SetName(tab,"Проверка");
   }
   nav.Children.Add(tab);
  }
  bar.Children.Add(nav);
  Border art=null;
  if(page==0){
   art=Plate("01-check",new Int32Rect(896,77,640,947),AlignmentX.Left);
   DockPanel.SetDock(art,Dock.Right);
  }else if(!details){
   art=Plate(page switch{1=>"book",2=>"record",_=>"mechanism"},Int32Rect.Empty,
     page==4?AlignmentX.Left:AlignmentX.Right,AlignmentY.Bottom);
   DockPanel.SetDock(art,page==4?Dock.Right:Dock.Left);
  }
  if(art!=null)root.Children.Add(art);
  body=new StackPanel{MaxWidth=980};
  viewport=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
  root.Children.Add(viewport);
  var headline=new DockPanel{Margin=new Thickness(0,0,0,page==0?0:14)};
  var pauseButton=JournalButton(P.Pause?"Возобновить":"Пауза",Pause,P.Pause);
  pauseButton.ToolTip="Приостановить или возобновить работу RUENIT";
  if(page==0){
   var state=Row();state.VerticalAlignment=VerticalAlignment.Center;
   state.Children.Add(new Border{Background=P.Pause?Brushes.DarkOrange:Brushes.OliveDrab,Width=12,Height=12,CornerRadius=new CornerRadius(6),Margin=new Thickness(0,0,10,0)});
   var message=Print(P.Pause?"На паузе":"Исправления включены",19);state.Children.Add(message);
   state.Children.Add(new Border{Width=1,Height=23,Background=fg,Margin=M(18,0)});
   state.Children.Add(pauseButton);headline.Children.Add(state);
   headline.Margin=new Thickness(0,0,0,12);Add(Rule(headline));
  }else{
   var right=page switch{
    1=>addEntry=JournalButton("+ Добавить",()=>{}),
    4=>JournalButton(details?"‹ Основные":"Все настройки  ›",ChangeDepth),
    _=>pauseButton
   };
   DockPanel.SetDock(right,Dock.Right);right.VerticalAlignment=VerticalAlignment.Center;
   if(page==1||page==4){
    var outline=new Border{Child=right,BorderBrush=fg,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(6),VerticalAlignment=VerticalAlignment.Center};
    DockPanel.SetDock(outline,Dock.Right);headline.Children.Add(outline);
   }else headline.Children.Add(right);
   var titleBlock=new StackPanel{HorizontalAlignment=HorizontalAlignment.Left};
   journalTitle=Print(pages[page],48,true);titleBlock.Children.Add(journalTitle);
   titleBlock.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M1 7 Q80 -2 209 3 L192 4 Q80 1 4 9Z"),Fill=pencil,Stretch=Stretch.Fill,Height=8,Width=194,HorizontalAlignment=HorizontalAlignment.Left});
   headline.Children.Add(titleBlock);Add(headline);
   if(page==4&&details){
    string apps=Applications();
    status=Muted(P.Pause?"На паузе":!Store.Standard?"Внешняя обработка недоступна с повышенными правами":apps==""?"Только тестовое поле":"Тестовое поле и "+apps);
    Add(status);
    shortcuts=new WrapPanel{Margin=new Thickness(0,0,0,10)};Add(shortcuts);
   }
  }
  void Layout(double w,double h){
   bool small=w<940,low=h<575;
   bar.Height=small?45:55;
   logo.FontSize=small?20:29;mark.Padding=M(small?12:26,0);mark.Margin=new Thickness(0,0,small?5:22,0);
   foreach(Button item in nav.Children){
    item.FontSize=w<750?14:small?16:21;
    item.Padding=M(w<750?10:small?15:21,small?6:7);
    item.Margin=M(small?1:4,small?4:6);
   }
   if(w<1||h<1)return;
   if(page==0)art.Width=Math.Round(w*(w<800?.34:.416));
   else if(art!=null){
    // Leave room for both the nose and the foreground object in very tall or wide windows.
    var height=Math.Max(0,h-bar.Height-1);
    art.Width=Math.Round(Math.Max(0,Math.Min(w-392,Math.Min(w*.411,height*.72))));
    art.Height=Math.Min(height,Math.Floor(art.Width*1.86));
    art.VerticalAlignment=VerticalAlignment.Top;
   }
   body.Margin=page==0?new Thickness(small?22:w*.068,low?12:30,small?20:w*.038,12):
     new Thickness(small?20:Math.Min(72,w*.05),low?16:Math.Clamp(h*.066,28,66),small?20:Math.Min(72,w*.05),20);
   if(inputArea!=null)inputArea.Height=low?114:Math.Clamp(h*.28,150,240);
   sizePage?.Invoke(small,low);
   if(journalTitle!=null)journalTitle.FontSize=page==4?(w<820?33:small?40:w<1040?46:52):small?41:62;
   if(page>0){
    var underline=(FrameworkElement)((StackPanel)journalTitle.Parent).Children[1];
    underline.Width=journalTitle.FontSize*(page switch{1=>4.35,2=>2.45,_=>5.28});
   }
   if(page==1||page==4){
    var action=(Button)((Border)headline.Children[0]).Child;
    action.FontSize=small?16:20;action.Padding=M(small?7:15,6);
   }
   if(journalSwitches!=null)foreach(Border row in journalSwitches.Children){
    row.Height=page==0?(low?35:Math.Clamp(h*.072,41,61)):(low?51:Math.Clamp(h*.113,60,88));
    ((CheckBox)row.Child).FontSize=page==0?(low?19:small?21:26):(page==2?(w<820?17:small?20:24):w<820?21:small?24:29);
   }
   if(languageLine!=null)languageLine.Margin=new Thickness(0,low?10:22,0,0);
   pauseButton.FontSize=small?15:19;pauseButton.Padding=M(small?6:12,3);
   if(page==0){
    var state=(StackPanel)headline.Children[0];
    ((TextBlock)state.Children[1]).FontSize=small?15:19;
    ((Border)state.Children[2]).Margin=M(small?8:18,0);
   }
  }
  root.SizeChanged+=(s,e)=>Layout(e.NewSize.Width,e.NewSize.Height);
  adapt=()=>Layout(root.ActualWidth>0?root.ActualWidth:Width,root.ActualHeight>0?root.ActualHeight:Height);
 }
 StackPanel JournalEditor(){
  var editor=new StackPanel();Add(editor);
  var tips=Row();
  void KeyHint(string key,string action,string tooltip){
   var keycap=Print(key,16);
   tips.Children.Add(new Border{Child=keycap,Padding=M(10,2),BorderBrush=fg,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(4)});
   var label=Print(action,18);label.Margin=new Thickness(10,0,30,0);label.ToolTip=tooltip;tips.Children.Add(label);
  }
  KeyHint("Tab","Принять","Принять подсказку зайца");
  KeyHint(P.AltUndo?"F9":"F8","Отменить","Backspace также возвращает исходное слово");
  var row=Rule(new Viewbox{Child=tips,StretchDirection=StretchDirection.DownOnly,HorizontalAlignment=HorizontalAlignment.Left});
  row.Padding=new Thickness(0,0,0,16);Add(row);
  return editor;
 }
 void JournalInput(TextBox b,Grid input){
  b.FontFamily=serif;b.FontStyle=FontStyles.Italic;b.FontSize=33;b.Background=Brushes.Transparent;
  var example=new StackPanel{Width=600};
  var pair=Print("ghbdtn → привет",69,true);
  var sampleRow=Row();sampleRow.HorizontalAlignment=HorizontalAlignment.Center;sampleRow.Children.Add(pair);
  var cursor=new Border{Width=3,Height=68,Margin=new Thickness(6,0,0,0)};
  sampleRow.Children.Add(cursor);example.Children.Add(sampleRow);
  b.IsKeyboardFocusedChanged+=(s,e)=>cursor.Background=b.IsKeyboardFocused?fg:null;
  var arrow=new System.Windows.Shapes.Path{
   Data=Geometry.Parse("M122 9 Q248 80 441 3 M411 5 L444 2 426 26 M126 12 Q260 77 440 5"),
   Stroke=pencil,StrokeThickness=4,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Height=54};
  example.Children.Add(arrow);
  var demo=new Viewbox{Child=example,IsHitTestVisible=false,Stretch=Stretch.Uniform};
  input.Children.Add(demo);
  void Adjust(){
   bool empty=b.Text.Length==0;
   demo.Visibility=empty?Visibility.Visible:Visibility.Collapsed;
   b.CaretBrush=empty?Brushes.Transparent:fg;
   double size=b.Text.Length>32?26:b.Text.Length>12||b.Text.Contains('\n')?30:Math.Clamp(input.ActualWidth/Math.Max(9,b.Text.Length*.82),29,input.ActualHeight<140?33:42);
   if(Math.Abs(b.FontSize-size)>.1)b.FontSize=size;
   b.VerticalContentAlignment=VerticalAlignment.Top;
  }
  b.TextChanged+=(s,e)=>Adjust();input.SizeChanged+=(s,e)=>Adjust();Adjust();
  ToolTipService.SetShowDuration(input,3000);
  input.ToolTip="В английской раскладке наберите ghbdtn и нажмите пробел";
  b.TextChanged+=(s,e)=>ToolTipService.SetIsEnabled(input,b.Text.Length==0);
 }
 void JournalSwitches(WrapPanel controls){
  journalSwitches=new StackPanel();
  while(controls.Children.Count>0){
   var toggle=(CheckBox)controls.Children[0];controls.Children.RemoveAt(0);
   toggle.Margin=M(6,0);toggle.VerticalAlignment=VerticalAlignment.Center;toggle.FontFamily=serif;toggle.FontSize=25;
   if(theme.Get("switches")=="round"){
    var grid=new FrameworkElementFactory(typeof(Grid));
    var text=new FrameworkElementFactory(typeof(ContentPresenter));text.SetValue(MarginProperty,new Thickness(0,0,58,0));text.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);grid.AppendChild(text);
    var pill=new FrameworkElementFactory(typeof(Border),"rail");pill.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Right);
    pill.SetValue(WidthProperty,52d);pill.SetValue(HeightProperty,27d);pill.SetValue(Border.CornerRadiusProperty,new CornerRadius(14));pill.SetValue(BackgroundProperty,page==0?soft:Mix(bg,fg,.19));
    var thumb=new FrameworkElementFactory(typeof(Border),"thumb");thumb.SetValue(WidthProperty,21d);thumb.SetValue(HeightProperty,21d);
    thumb.SetValue(MarginProperty,M(4,0));thumb.SetValue(BackgroundProperty,fg);thumb.SetValue(Border.CornerRadiusProperty,new CornerRadius(11));thumb.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Left);
    pill.AppendChild(thumb);grid.AppendChild(pill);
    var template=new ControlTemplate(typeof(CheckBox)){VisualTree=grid};
    var onState=new Trigger{Property=CheckBox.IsCheckedProperty,Value=true};
    onState.Setters.Add(new Setter(BackgroundProperty,new SolidColorBrush(Color.FromRgb(161,205,177)),"rail"));onState.Setters.Add(new Setter(HorizontalAlignmentProperty,HorizontalAlignment.Right,"thumb"));
    template.Triggers.Add(onState);toggle.Template=template;
   }
   journalSwitches.Children.Add(Rule(toggle));
  }
  Add(journalSwitches);
 }
 void JournalLanguages(){
  languageLine=new DockPanel{LastChildFill=false};var languages=Row();
  languages.Children.Add(en=LanguageButton("en"));languages.Children.Add(ru=LanguageButton("ru"));RefreshLanguage();
  foreach(Button lang in languages.Children){lang.Margin=M();lang.FontFamily=serif;lang.FontSize=16;lang.Padding=M(19,5);}
  languageLine.Children.Add(new Border{BorderBrush=fg,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(4),Child=languages});
  Add(languageLine);
 }
 void JournalKeyboard(Border board){
  var expand=JournalButton("",()=>{});
  void Show(){
   expand.Content=showBoard?"Клавиатура  −":"Клавиатура  +";
   board.Visibility=showBoard?Visibility.Visible:Visibility.Collapsed;
  }
  expand.FontSize=16;expand.Padding=M(6,2);DockPanel.SetDock(expand,Dock.Right);
  expand.Click+=(s,e)=>{
   showBoard=!showBoard;Show();sample?.Focus();
   if(showBoard)board.Dispatcher.InvokeAsync(()=>board.BringIntoView(),System.Windows.Threading.DispatcherPriority.Loaded);
  };
  Show();
  if(languageLine!=null)languageLine.Children.Add(expand);else Add(expand);
  Add(board);
 }
}

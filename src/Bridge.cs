using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Diagnostics;
using System.Linq;
using System.Globalization;
using System.Security.Principal;
using F=System.Windows.Forms;

static class Store {
 public static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Ruenit");
 public static string FileOf(string key)=>Path.Combine(Root,key);
 public static Engine Engine=new(Path.Combine(AppContext.BaseDirectory,"data"));
 public static Profile P=new();
 public static void Save(string key,byte[] bytes){
  Directory.CreateDirectory(Root);var file=FileOf(key);var temp=file+".new";
  try{File.WriteAllBytes(temp,bytes);File.Move(temp,file,true);}finally{File.Delete(temp);}
 }
 public static void Save()=>Save("settings.json",JsonSerializer.SerializeToUtf8Bytes(P));
 public static bool Load(){
  try{
   var p=JsonSerializer.Deserialize<Profile>(File.ReadAllBytes(FileOf("settings.json")));
   if(p.EditorExclusions==null||p.EditorExclusions.Any(x=>string.IsNullOrWhiteSpace(x)||x.Length>255||
      !x.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||x.IndexOfAny(Path.GetInvalidFileNameChars())>=0))return false;
   if(p.Version!=1||p.Personal==null||p.Strength is <0 or >3||p.Personal.Any(x=>string.IsNullOrEmpty(x)||x.Length>32||!x.All(char.IsLetter))||p.Rules==null||p.Rules.Any(x=>x.Value==null)||p.Sound is <0 or >3||p.Volume is <0 or >100)return false;
   P=p;return true;
  }catch{return false;}
 }
 public static string Scope="";
 public static string Gate(string id)=>@"Local\RUENIT.1."+WindowsIdentity.GetCurrent().User.Value+"."+Scope+id;
 public static bool Standard=>!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
}
class Bridge {
 readonly Session session=new(Store.Engine);
 public Func<bool> Allowed;
 public Func<int> Position;
 public Func<int,string,string,bool> Swap;
 public Action<char,bool,bool> Activity;
 public Action<string> Learn;
 public Bunny Pet;
 public FieldKind Field{set=>session.Field=value;}
 public WritingMode? Preset{set=>session.Preset=value;}
 void WordEnd(char c,string replacement=null){
  if(Pet?.Present==true&&(char.IsWhiteSpace(c)||".,!?;:".Contains(c)))Pet.Respond(session.Ending(replacement));
 }
 public Action<string> Language=lang=>{
  foreach(F.InputLanguage item in F.InputLanguage.InstalledInputLanguages)
   if(item.Culture.TwoLetterISOLanguageName==lang){F.InputLanguage.CurrentInputLanguage=item;break;}
 };
 public Func<string> Current=()=>F.InputLanguage.CurrentInputLanguage.Culture.TwoLetterISOLanguageName;
 int end=-1,undos,confirmation=-1;
 long expiry;
 bool linePending;
 void Enter(){
  if(Busy||!Allowed()||Store.P.Pause||end<0||Position()!=end||Environment.TickCount64>=expiry){Clear();return;}
  Pet?.Offer(null);
  long now=Environment.TickCount64;
  session.NewLine(Store.P,now,true);Pet?.Observe(session.Act);
  expiry=now+15000;confirmation=-1;undos=0;lastReverted="";
  linePending=true;
 }
 string previous="",target="",lastReverted="";
 public bool Busy;
 public void Clear(){if(Busy)return;linePending=false;Pet?.Offer(null);Pet?.ResetScene();session.Clear();confirmation=-1;end=-1;undos=0;lastReverted="";}
 public void Tick(){if(!Allowed()){Clear();Feedback.Stop();return;}if(Environment.TickCount64>=expiry)Clear();else {session.CheckTopics(Store.P,Environment.TickCount64);session.Expire(Environment.TickCount64);}if(session.Hint==null||!Store.P.Hints||!Store.P.Spell||Position()!=end)Pet?.Offer(null);}
 bool AcceptHint(){
  if(Busy||Pet?.Offering!=true||!Allowed()||Store.P.Pause||Position()!=end||Environment.TickCount64>=expiry)return false;
  var change=session.Accept(Store.P,Environment.TickCount64);
  Pet.Offer(null);
  if(change==null)return false;
  Busy=true;
  try{
   if(!Allowed()||!Swap(end,change.Before,change.After)){session.Clear();return false;}
   end=Position();expiry=Environment.TickCount64+15000;target="";confirmation=Store.P.Confirm(change);
   Activity?.Invoke('\0',true,false);Pet.Respond(WordMood.Smile);return true;
  }finally{Busy=false;}
 }
 bool Backspace(){
  Pet?.Offer(null);
  if(Busy||!Allowed()||Store.P.Pause||end<=0||Position()!=end||
     Environment.TickCount64>=expiry){Clear();return false;}
  if(Session.CanRevert(session.Last))return Undo(true);
  if(!session.Backspace()){Clear();return false;}
  // The control performs the edit. Input checks the resulting caret before reuse.
  Pet?.Observe(session.Act);end--;undos=0;lastReverted="";return false;
 }
 public bool Input(char ch){
  if(Busy||!Allowed()||Store.P.Pause||Position()<0){Clear();return false;}
  Pet?.Offer(null);
  int pos=Position();
  if(linePending){
   linePending=false;
   if(pos==end+1||pos==end+2)end=pos;
  }
  if(end!=pos||Environment.TickCount64>=expiry)Clear();expiry=Environment.TickCount64+15000;
  confirmation=-1;
  var change=session.Type(ch,Store.P,Environment.TickCount64,true);end=pos+1;
  if(Pet?.Present==true)Pet.Observe(session.Act);
  if(change!=null){
   if(!Allowed()||Position()!=pos){Clear();return false;}
   Busy=true;
   try{
    if(Swap(pos,change.Before[..^1],change.After)){
     end=Position();previous=Current();target=change.Language;
     if(target!="")Language(target);
     Activity?.Invoke(ch,true,false);WordEnd(ch,change.After);return true;
    }
   }finally{Busy=false;}
   Clear();
  }
  if(Allowed()){
   Activity?.Invoke(ch,false,false);WordEnd(ch);
   if(Pet?.Present==true&&Store.P.Hints&&" .,?!;:".Contains(ch)){
    session.Propose(Store.P,Environment.TickCount64);
    if(session.Hint!=null)Pet.Offer(session.Hint.After[..^1]);
   }
  }else Clear();
  return false;
 }
 public bool Undo()=>Undo(false);
 bool Undo(bool backspace){
  var last=session.Undo(Environment.TickCount64,Allowed()&&Position()==end&&!Store.P.Pause);
  if(last==null)return false;
  Busy=true;
  try{
   if(!Swap(end,last.After,backspace?last.Before[..^1]:last.Before))return false;
   Store.P.CancelConfirmation(confirmation);confirmation=-1;
   if(target!=""&&Current()==target)Language(previous);
   end=Position();Pet?.Observe(session.Act);Activity?.Invoke('\0',false,true);
   if(Learn!=null){
    var word=last.Before.TrimEnd();
    undos=word==lastReverted?undos+1:1;lastReverted=word;
    if(undos>=2)Learn(word);
   }
   return true;
  }finally{Busy=false;}
 }
 public void Bind(TextBox box){
  box.IsUndoEnabled=true;
  InputMethod.SetIsInputMethodEnabled(box,false);
  Position=()=>box.SelectionLength==0?box.CaretIndex:-1;
  Swap=(pos,old,value)=>{
   if(pos<old.Length)return false;
   box.Select(pos-old.Length,old.Length);
   if(!Allowed()||box.SelectedText!=old){box.Select(pos,0);return false;}
   box.SelectedText=value;box.Select(pos-old.Length+value.Length,0);return true;
  };
  box.PreviewTextInput+=(s,e)=>{if(linePending&&e.Text is "\r" or "\n" or "\r\n")return;if(e.Text.Length==1&&!char.IsControl(e.Text[0])&&Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift)e.Handled=Input(e.Text[0]);else Clear();};
  box.PreviewKeyDown+=(s,e)=>{
   if(e.Key==Key.Enter&&Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift){
    if(Pet?.Present==true&&Allowed()&&end==Position())Pet.Respond(session.Ending(enter:true));
    Enter();return;
   }
   // WPF handles Space as an editing command before PreviewTextInput.
   if(e.Key==Key.Space && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift){
    e.Handled=Input(' ');
    return;
   }
   if(e.Key==Key.Tab&&Keyboard.Modifiers==0&&AcceptHint()){e.Handled=true;return;}
   if(e.Key==(Store.P.AltUndo?Key.F9:Key.F8)&&Keyboard.Modifiers==0){e.Handled=Undo();return;}
   if(e.Key==Key.Back&&Keyboard.Modifiers==ModifierKeys.None){e.Handled=Backspace();return;}
   if(e.Key is Key.Left or Key.Right or Key.Up or Key.Down or Key.Delete or Key.Back or Key.Home or Key.End or Key.Enter or Key.Tab || (Keyboard.Modifiers&(ModifierKeys.Control|ModifierKeys.Alt))!=0)Clear();
  };
  box.PreviewMouseDown+=(s,e)=>Clear();box.LostKeyboardFocus+=(s,e)=>{Clear();Feedback.Stop();};
  DataObject.AddPastingHandler(box,(s,e)=>Clear());
 }
 public void Bind(F.TextBox box){
  Position=()=>box.SelectionLength==0?box.SelectionStart:-1;
  Swap=(pos,old,value)=>{
   if(pos<old.Length)return false;
   box.Select(pos-old.Length,old.Length);
   if(!Allowed()||box.SelectedText!=old){box.Select(pos,0);return false;}
   box.SelectedText=value;box.Select(pos-old.Length+value.Length,0);return true;
  };
  box.KeyPress+=(s,e)=>{
   if(e.KeyChar is '\r' or '\n'&&F.Control.ModifierKeys is F.Keys.None or F.Keys.Shift){
    if(!linePending)Enter();return;
   }
   if(e.KeyChar=='\b'&&F.Control.ModifierKeys==F.Keys.None){e.Handled=Backspace();return;}if(!char.IsControl(e.KeyChar)&&F.Control.ModifierKeys is F.Keys.None or F.Keys.Shift)e.Handled=Input(e.KeyChar);else Clear();};
  box.PreviewKeyDown+=(s,e)=>{
   if(e.KeyData==F.Keys.Tab&&Pet?.Offering==true&&Allowed()&&!Store.P.Pause&&Position()==end){
    session.Expire(Environment.TickCount64);
    e.IsInputKey=session.Hint!=null&&Store.P.Hints&&Store.P.Spell;
   }
  };
  box.KeyDown+=(s,e)=>{
   if(e.KeyCode==F.Keys.Enter){if(Pet?.Present==true&&Allowed()&&end==Position())Pet.Respond(session.Ending(enter:true));Enter();return;}
   if(e.KeyCode==F.Keys.Tab&&e.Modifiers==0){e.SuppressKeyPress=AcceptHint();return;}
   if(e.KeyCode==(Store.P.AltUndo?F.Keys.F9:F.Keys.F8)&&e.Modifiers==0)e.SuppressKeyPress=Undo();
   else if(e.KeyCode==F.Keys.Back&&e.Modifiers==F.Keys.None)return;
   else if(e.Control||e.Alt||e.KeyCode is F.Keys.Left or F.Keys.Right or F.Keys.Up or F.Keys.Down or F.Keys.Home or F.Keys.End or F.Keys.Delete or F.Keys.Back)Clear();
  };
  box.MouseDown+=(s,e)=>Clear();box.LostFocus+=(s,e)=>{Clear();Feedback.Stop();};
 }
}
public class Editors {
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern bool PostMessage(IntPtr hwnd,int message,int vk,int data);
 // Only the isolated --probe thread posts synthetic virtual keys.
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern bool SetKeyboardState(byte[] state);
 sealed class PadField:F.TextBox{
  public void Synthetic(char c){
   var msg=F.Message.Create(Handle,0x102,(IntPtr)c,(IntPtr)1);
   WndProc(ref msg);
  }
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]
 static extern bool GetCaretPos(out System.Drawing.Point pos);
 public static int Run(bool pad,string[] args){
  bool test=args.SequenceEqual(new[]{"--check"});
  DeskLife.Editor=!test&&args.Length==0;
  bool probe=args.Length==3&&args[0]=="--probe"&&Guid.TryParseExact(args[1],"N",out _);
  using var sockets=probe?new SocketCheck(pad?"Pad":"Note"):null;
  using var audit=probe?new NetAudit():null;
  if(probe){Store.Scope=args[1];Store.Root=Path.Combine(Path.GetTempPath(),"Ruenit-"+Store.Scope);}
  string id=pad?"Pad":"Note";
  var bridge=new Bridge();bridge.Field=pad?FieldKind.Pad:FieldKind.Note;bool active=true;
  Func<bool> focus=null;
  Bunny pet=null;
  bool permitted=false,motion=true;
  Action<bool> reserve=null;
  bool Enabled()=>permitted&&!Store.P.Pause&&(pad?Store.P.BunnyPad:Store.P.BunnyNote);
  bool Active()=>Enabled()&&focus();

  void RefreshPet(){
   if(test)return;
   if(!focus()){permitted=false;pet.HidePet();return;}
   permitted=Allow();
   reserve(Enabled());
   if(Enabled())pet.Refresh();else pet.HidePet();
  }
  DateTime loaded=DateTime.MinValue;
  bool Allow(){
   if(test)return active&&!Store.P.Pause;
   try{
    if(!focus()||!Store.Standard)return false;
    using var gate=EventWaitHandle.OpenExisting(Store.Gate(id));
    if(!gate.WaitOne(0))return false;
    var time=File.GetLastWriteTimeUtc(Store.FileOf("settings.json"));
    if(time==DateTime.MinValue)return false;
    if(loaded!=time){if(!Store.Load())return false;
     Feedback.Stop();var style=Theme.Current();Feedback.Custom=Store.P.Sound==3?style.Sound:null;
     motion=style.Get("motion")=="normal";if(pet!=null)pet.Motion=motion;loaded=time;}
    return !Store.P.Pause&&(pad?Store.P.Pad:Store.P.Note);
   }catch{return false;}
  }
  bridge.Allowed=Allow;
  Func<IntPtr> ownHandle;Func<string> read;Action<char> insert,synthetic;Action run,show,lose;Action<string> fixture;
  if(pad){
   var f=new F.Form{Text="Pad · RUENIT",Width=680,Height=480};
   var b=new PadField{Dock=F.DockStyle.Fill,Multiline=true,AcceptsReturn=true,ScrollBars=F.ScrollBars.Vertical,MaxLength=0,Font=new System.Drawing.Font("Segoe UI",15)};
   bool activated=false;
   f.Activated+=(s,e)=>activated=true;f.Deactivate+=(s,e)=>{activated=false;bridge.Clear();Feedback.Stop();};
   f.Controls.Add(b);focus=()=>b.Focused&&!b.ReadOnly&&!b.UseSystemPasswordChar&&b.PasswordChar==0&&activated&&f.ContainsFocus;
   if(!test){
    bool room=false;
    void ArrangePad(){
     double scale=b.DeviceDpi/96d;
     int left=room?(int)(Bunny.Gutter*scale):0;
     int max=Math.Max(1,f.ClientSize.Height-(room?(int)(Bunny.Room*scale):0));
     int w=Math.Max(1,f.ClientSize.Width-left);
     if(b.Width!=w)b.Width=w;
     int lines=room?1+b.GetLineFromCharIndex(b.TextLength):0;
     int h=room?Math.Min(max,Math.Max(1,lines)*b.Font.Height+10):max;
     if(b.Left!=left||b.Height!=h)b.SetBounds(left,0,w,h);
    }
    pet=new Bunny(Active,()=>{
     if(!GetCaretPos(out var pos)||pos.Y<0||pos.Y>=b.Height)return new Point(double.NaN,0);
     double scale=b.DeviceDpi/96d;
     bool tail=b.GetLineFromCharIndex(b.SelectionStart)==b.GetLineFromCharIndex(b.TextLength);
     return tail?new Point((b.Left+pos.X)/scale,b.Bottom/scale+Bunny.Room-4)
                :new Point(Bunny.Gutter/2,(pos.Y+b.Font.Height)/scale);
    },new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(73,55,201)),System.Windows.Media.Brushes.White,motion);
    b.Dock=F.DockStyle.None;b.BorderStyle=F.BorderStyle.None;f.BackColor=System.Drawing.Color.White;
    var host=new System.Windows.Forms.Integration.ElementHost{Dock=F.DockStyle.Fill,TabStop=false,BackColor=System.Drawing.Color.White,Child=pet,Enabled=false};
    f.Controls.Add(host);host.SendToBack();f.MouseDown+=(s,e)=>b.Focus();
    reserve=on=>{if(room!=on){room=on;ArrangePad();}};
    f.ClientSizeChanged+=(s,e)=>ArrangePad();b.TextChanged+=(s,e)=>{if(room)ArrangePad();};
    ArrangePad();
    b.GotFocus+=(s,e)=>RefreshPet();f.Activated+=(s,e)=>RefreshPet();
    b.LostFocus+=(s,e)=>pet.HidePet();f.Deactivate+=(s,e)=>pet.HidePet();
    b.KeyDown+=(s,e)=>{if(!pet.Present)return;if(e.KeyCode is F.Keys.Back or F.Keys.Delete)pet.Delete(b.SelectionLength>1);else if(e.KeyCode==F.Keys.Enter)pet.Jump();};
   }
   show=()=>{f.Show();F.Application.DoEvents();f.Activate();b.Focus();F.Application.DoEvents();
    if(probe)File.AppendAllText("artifacts/flow.txt",$"focus={b.Focused} active={activated} readonly={b.ReadOnly} password={b.UseSystemPasswordChar||b.PasswordChar!=0}\n");};
   lose=()=>{var dummy=new F.TextBox{UseSystemPasswordChar=true};f.Controls.Add(dummy);dummy.BringToFront();dummy.Focus();F.Application.DoEvents();if(focus()||pet.Present)throw new InvalidOperationException();b.Focus();};
   ownHandle=()=>b.Handle;
   fixture=text=>{b.Text=text;b.Select(b.TextLength,0);b.ScrollToCaret();F.Application.DoEvents();};
   synthetic=b.Synthetic;bridge.Bind(b);read=()=>b.Text;insert=c=>b.SelectedText=c.ToString();run=()=>F.Application.Run(f);
  }else{
   var b=new TextBox{AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,FontSize=21,Padding=new Thickness(18),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
   var f=new Window{Title="Note · RUENIT",Width=680,Height=480,Content=b};
   f.Loaded+=(s,e)=>b.Focus();focus=()=>f.IsActive&&b.IsKeyboardFocused&&!b.IsReadOnly;
   if(!test){

    pet=Bunny.Bind(b,Active,new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(73,55,201)),System.Windows.Media.Brushes.White,motion);
    f.Content=null;f.Content=Bunny.Wrap(b,pet);
    reserve=on=>pet.Visibility=on?Visibility.Visible:Visibility.Collapsed;
    reserve(false);
    b.GotKeyboardFocus+=(s,e)=>RefreshPet();f.Activated+=(s,e)=>RefreshPet();
    f.Deactivated+=(s,e)=>pet.HidePet();
   }
   show=()=>{f.Show();f.Activate();b.Focus();f.UpdateLayout();F.Application.DoEvents();};
   lose=()=>{var dummy=new PasswordBox();var saved=f.Content;f.Content=dummy;f.UpdateLayout();dummy.Focus();if(focus()||pet.Present)throw new InvalidOperationException();f.Content=saved;f.UpdateLayout();b.Focus();};
   ownHandle=()=>new System.Windows.Interop.WindowInteropHelper(f).Handle;
   fixture=text=>{b.Text=text;b.CaretIndex=text.Length;b.ScrollToEnd();f.UpdateLayout();F.Application.DoEvents();};
   synthetic=c=>TextCompositionManager.StartComposition(new TextComposition(InputManager.Current,b,c.ToString()));
   bridge.Bind(b);read=()=>b.Text;insert=c=>{b.SelectedText=c.ToString();b.Select(b.SelectionStart+b.SelectionLength,0);};run=()=>new Application().Run(f);
  }
  if(test){
   string language="en";bridge.Current=()=>language;bridge.Language=l=>language=l;
   void Type(string str){foreach(char c in str)if(!bridge.Input(c))insert(c);}
   Type("ghbdtn ");if(read()!="привет "||language!="ru"||!bridge.Undo()||read()!="ghbdtn ")return 1;
   Type(" ");active=false;Type("ghbdtn ");active=true;Store.P.Pause=true;Type("ghbdtn ");Store.P.Pause=false;
   Type("руддщ ");bridge.Clear();if(bridge.Undo()||read()!="ghbdtn  ghbdtn ghbdtn hello ")return 2;
   Type("Првиет не испрвлят helo autocorrceiton ");
   if(!read().EndsWith("Привет не исправляет hello autocorrection ")||!bridge.Undo()||
      !read().EndsWith("hello autocorrceiton "))return 3;
   Store.P.Strength=3;
   Type("првт как дла howareyou ");
   if(!read().EndsWith("привет как дела how are you ")||!bridge.Undo()||
      !read().EndsWith("привет как дела howareyou "))return 4;
   return 0;
  }
  Meter.Open();
  bridge.Pet=pet;
  bridge.Activity=(c,a,u)=>{Feedback.Act(c,a,u,true);pet?.Input(c,a,u);};
  if(probe){
   bool yes=args[2]=="yes";show();for(int i=0;i<20&&!focus();i++){F.Application.DoEvents();Thread.Sleep(10);}if(!focus())return 10;
   if(Allow()!=yes)return 11;
   RefreshPet();F.Application.DoEvents();
   File.AppendAllText("artifacts/flow.txt",$"{id} mascot visible={pet.Present} mood={pet.Mood} animation={SystemParameters.ClientAreaAnimation}\n");
   if(pet.Present!=yes||yes&&SystemParameters.ClientAreaAnimation&&pet.Mood!=1)return 25;
   if(yes){
    fixture("a");var firstRow=pet.Anchor();
    fixture("a\r\nb");var secondRow=pet.Anchor();
    fixture(new string('m',110));var wrapped=pet.Anchor();
    fixture(string.Concat(Enumerable.Repeat("sample\r\n",45))+"end");var scrolled=pet.Anchor();
    File.AppendAllText("artifacts/flow.txt",$"{id} synthetic rows {firstRow.Y} {secondRow.Y} {wrapped.Y} {scrolled.Y} bounds={pet.ActualHeight}\n");
    if(!double.IsFinite(firstRow.X+secondRow.X+wrapped.X+scrolled.X)||secondRow.Y<=firstRow.Y||wrapped.Y<=firstRow.Y||scrolled.Y>pet.ActualHeight+1)return 27;
    fixture("");bridge.Clear();
   }
   var original=F.InputLanguage.CurrentInputLanguage;
   try{
   if(yes)bridge.Language("en");
   string initial=bridge.Current();
   void Type(string str){foreach(char c in str)synthetic(c);}
   var visible=Stopwatch.StartNew();Type("ghbdtn ");F.Application.DoEvents();visible.Stop();if(!yes)return read()=="ghbdtn "?0:12;
   File.AppendAllText("artifacts/flow.txt",$"dispatch including paint pump {visible.Elapsed.TotalMilliseconds} ms\n");
   string first=bridge.Current();
   if(read()!="привет "||!bridge.Undo())return 13;
   string restored=bridge.Current();
   Type("руддщ ");if(read()!="ghbdtn hello ")return 14;
   string second=bridge.Current();
   File.AppendAllText("artifacts/flow.txt",$"layout start={initial} after={first} undo={restored} second={second}\\n".Replace("\\n",Environment.NewLine));
   Type(";sig ");if(read()!="ghbdtn hello one\r\ntwo ")return 15;
   if(initial!="en"||first!="ru"||restored!="en"||second!="en")return 19;
   void Keys(string keys){
    foreach(char vk in keys){
     if(!focus())throw new InvalidOperationException();
     PostMessage(ownHandle(),256,vk,1);
     PostMessage(ownHandle(),257,vk,unchecked((int)0xc0000001));
     if(pad)F.Application.DoEvents();
     else System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }
   }
   if(!SetKeyboardState(new byte[256]))return 44;
   Keys("GHBDTN VBH ");
   if(!read().EndsWith("привет мир "))return 20;
   Keys("HELLO WORLD ");
   if(!read().EndsWith("hello world "))return 21;
   Keys("CX\bOUNTS ");
   if(!read().EndsWith("counts "))return 28;
   File.AppendAllText("artifacts/flow.txt","in-word Backspace PASS\n");
   Type("Ghbdtn!");if(!read().EndsWith("Привет!"))return 22;
   Keys("\u0077");if(!read().EndsWith("Ghbdtn!"))return 23;
   Type(" ");bridge.Language("en");
   File.AppendAllText("artifacts/flow.txt","next words RU and EN, case, punctuation, F8 PASS\n");
   fixture("");bridge.Clear();
   Type("tht ");if(!pet.Offering||read()!="tht ")return 29;
   Keys("\t");if(read()!="that ")return 30;
   Keys("\u0077");if(read()!="tht ")return 31;
   File.AppendAllText("artifacts/flow.txt","Bunny Tab and undo PASS\n");
   fixture("");bridge.Clear();
   Type("кит и киты я увидел кта ");if(!read().EndsWith("кита "))return 32;
   Keys("\u0077");if(!read().EndsWith("кта "))return 33;
   fixture("");bridge.Clear();
   Type("кит и киты я увидел кота ");if(!pet.Offering||!read().EndsWith("кота "))return 34;
   Keys("\t");if(!read().EndsWith("кита "))return 35;
   Keys("\u0077");if(!read().EndsWith("кота "))return 36;
   File.AppendAllText("artifacts/flow.txt","Topic correction, suggestion and undo PASS\n");
   bool stats=Store.P.Stats;
   Store.P.Stats=false;
   try{
    fixture("");bridge.Clear();Type("ghbdtn ");
    Keys("\b");if(read()!="ghbdtn"||bridge.Current()!="en"||bridge.Undo())return 48;
    Keys("\b");if(read()!="ghbdt")return 49;
    fixture("");bridge.Clear();Type("пишу сообение ");
    Keys("\b");if(read()!="пишу сообение")return 50;
    Type(" ");if(read()!="пишу сообение ")return 51;
    fixture("");bridge.Clear();Type("I use a keybod!");
    if(read()!="I use a keyboard!")return 52;
    Keys("\b");if(read()!="I use a keybod")return 53;
    fixture("");bridge.Clear();Type("tht ");Keys("\t\b");
    if(read()!="tht")return 54;
    File.AppendAllText("artifacts/flow.txt","Backspace undo, next deletion, RU EN, Tab PASS\n");
    fixture("");bridge.Clear();Type("I want too buy ");
    if(read()!="I want to buy "||!bridge.Undo()||read()!="I want too buy ")return 37;
    fixture("");bridge.Clear();Type("git checkout featre ");
    if(read()!="git checkout featre ")return 38;
    fixture("");bridge.Clear();Type("пишу сообение ");
    if(read()!="пишу сообщение "||!bridge.Undo()||read()!="пишу сообение ")return 45;
    fixture("");bridge.Clear();Type("I use a keybod ");
    if(read()!="I use a keyboard "||!bridge.Undo()||read()!="I use a keybod ")return 46;
    fixture("");bridge.Clear();Type("I have a apple ");
    if(read()!="I have an apple "||!bridge.Undo()||read()!="I have a apple ")return 47;
    File.AppendAllText("artifacts/flow.txt","Union RU EN, article and undo PASS"+Environment.NewLine);
    fixture("");bridge.Clear();Type("OMG!!! ");
    if(SystemParameters.ClientAreaAnimation&&Store.P.Motion){
     var clock=Stopwatch.StartNew();
     while(pet.Outfit!=RabbitAct.Nerves&&clock.ElapsedMilliseconds<2000){
      F.Application.DoEvents();Thread.Sleep(16);
     }
     if(pet.Outfit!=RabbitAct.Nerves)return 39;
    }
    bridge.Clear();
    if(pet.Outfit!=RabbitAct.Normal)return 40;
    File.AppendAllText("artifacts/flow.txt","scenario, delayed undo, literal and reset PASS\n");
    fixture("");
   }finally{Store.P.Stats=stats;}
   var sw=Stopwatch.StartNew();
   Type(string.Concat(Enumerable.Repeat("123 ",250)));
   if(!read().EndsWith(string.Concat(Enumerable.Repeat("123 ",250))))return 16;
   File.AppendAllText("artifacts/flow.txt",$"stress 1000 PASS {sw.ElapsedMilliseconds} ms\n");
   Type("ghbdtn ");lose();if(bridge.Undo()||!focus())return 17;
   var prior=read();
   var calls=0;
   var real=bridge.Allowed;
   // Simulate loss of permission between decision and commit on a real field.
   Type("ghbdtn");
   bridge.Allowed=()=>{if(++calls==2)lose();return calls<2&&real();};
   Type(" ");bridge.Allowed=real;
   if(read()!=prior+"ghbdtn "||bridge.Undo())return 24;
   File.AppendAllText("artifacts/flow.txt","focus changed during decision PASS\n");
   Type("ghb");
   using var gate=EventWaitHandle.OpenExisting(Store.Gate(id));
   gate.Reset();RefreshPet();if(pet.Present)return 26;var before=Meter.Update();Type("dtn ");if(!read().EndsWith("ghbdtn ")||Meter.Update()[0]!=before[0])return 18;
   File.AppendAllText("artifacts/flow.txt","focus loss and revoke PASS\n");
   return 0;
   }finally{audit.Report(id);if(yes)F.InputLanguage.CurrentInputLanguage=original;}
  }
  using var timer=new F.Timer{Interval=250};
  timer.Tick+=(s,e)=>{bridge.Tick();Feedback.Tick();RefreshPet();if(pet.Present)DeskLife.GuestTick();};timer.Start();try{run();return 0;}finally{Feedback.Stop();}
 }
}











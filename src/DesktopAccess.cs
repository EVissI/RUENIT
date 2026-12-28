using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using F=System.Windows.Forms;
using static DesktopApi;

internal sealed class DesktopAccess:IDisposable {
 internal static readonly Dictionary<int,string> Apps=new(){
  [Telegram]="Telegram",[Discord]="Discord",[Chrome]="Chrome",[Word]="Word",[Notepad]="Блокнот"
 };
 internal static string Description(int id)=>id switch{
  Telegram=>"Строка сообщения в Telegram Desktop",Discord=>"Редактор сообщения в канале или чате",
  Chrome=>"Текстовые поля на страницах",Word=>"Текст открытого документа",_=>"Основное поле документа"
 };
 internal static IEnumerable<string> Names(int mask)=>Apps.Where(x=>(x.Key&mask)!=0).Select(x=>x.Value);
 internal static int Permissions(Profile p)=>(p.DesktopApps&31)|(p.UniversalEditors?Universal:0);
 readonly int onlyProcess;
 string[] ignored;
 readonly Window owner;
 readonly DispatcherTimer timer=new(DispatcherPriority.Background);
 readonly Session session=new(Store.Engine);
 DeskField last;
 Window layer;
 Bunny pet;
 Point anchor;
 HwndSource source;
 nint handle,cached,priorLanguage,switched;
 int process,app,request;
 volatile int mask,revision;
 long idle,refresh,skipUntil;
 bool running,disposed,undoKey,hintKey;
 int undoCode;
 internal int Changes,Keys,Undos;
 internal bool Showing=>layer?.IsVisible==true&&pet.Present;
 internal bool UndoRegistered=>undoKey;
 internal bool HintRegistered=>hintKey&&pet?.Offering==true;
 internal int Current=>last?.App??0;
 internal Action<string> Diagnostic{get;set;}
 const int UndoId=13461,HintId=13462;
 internal DesktopAccess(Window home,int restrictToProcess=0){
  onlyProcess=restrictToProcess;
  owner=home;
  handle=new WindowInteropHelper(owner).EnsureHandle();
  source=HwndSource.FromHwnd(handle);
  source.AddHook(Hot);
  timer.Interval=TimeSpan.FromMilliseconds(50);timer.Tick+=Poll;
 }
 internal void Configure(int enabled){
  revision++;mask=enabled&63;Forget();cached=0;app=0;
  ignored=(mask&Universal)!=0?Store.P.EditorExclusions?.ToArray():null;
  if(mask==0)timer.Stop();else timer.Start();
 }
 void Unbind(){
  if(undoKey)UnregisterHotKey(handle,UndoId);
  if(hintKey)UnregisterHotKey(handle,HintId);
  undoKey=hintKey=false;request=0;
 }
 void Bind(){
  int code=Store.P.AltUndo?0x78:0x77;
  bool undo=session.Last!=null;
  if(undoKey&&(!undo||undoCode!=code)){UnregisterHotKey(handle,UndoId);undoKey=false;}
  if(undo&&!undoKey){undoCode=code;undoKey=RegisterHotKey(handle,UndoId,0x4000,(uint)code);}
  bool hint=session.Hint!=null&&Store.P.Hints&&Store.P.Spell&&Showing;
  pet?.Offer(hint?session.Hint.After.TrimEnd():null);
  hint=hint&&pet.Offering;
  if(hintKey&&!hint){UnregisterHotKey(handle,HintId);hintKey=false;}
  if(hint&&!hintKey)hintKey=RegisterHotKey(handle,HintId,0x4000,0x09);
  if(!hintKey)pet?.Offer(null);
 }
 nint Hot(nint h,int msg,nint wp,nint lp,ref bool done){
  if(msg==0x312&&((wp==UndoId&&undoKey)||(wp==HintId&&hintKey))&&last?.Active()==true&&!Store.P.Pause){
   request=(int)wp;done=true;
  }
  return 0;
 }
 void Forget(){
  if(last!=null)Feedback.Stop();
  last=null;idle=skipUntil=0;priorLanguage=switched=0;
  session.Clear();Unbind();pet?.HidePet();layer?.Hide();
 }
 [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]static extern nint Style(nint w,int i);
 [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")]static extern nint Style(nint w,int i,nint value);
 void Follow(DeskField f){
  if(!Store.P.DesktopBunny){layer?.Hide();return;}
  if(layer==null){
   pet=new Bunny(()=>last?.Active()==true&&!Store.P.Pause&&Store.P.DesktopBunny,
    ()=>anchor,Brushes.MediumSlateBlue,Brushes.White,true);
   layer=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,ShowInTaskbar=false,ShowActivated=false,
     IsHitTestVisible=false,Focusable=false,Topmost=true,ResizeMode=ResizeMode.NoResize,Background=Brushes.Transparent,
     Width=340,Height=88,Content=pet,Title="RUENIT · зайчик"};
   var h=new WindowInteropHelper(layer).EnsureHandle();
   Style(h,-20,Style(h,-20)|0x080000a0);
  }
  var p=f.Place;
  var dpi=VisualTreeHelper.GetDpi(layer);
  var area=F.Screen.FromPoint(new((int)p.Left,(int)p.Top)).WorkingArea;
  double x=p.Left/dpi.DpiScaleX,y=p.Top/dpi.DpiScaleY;
  double left=Math.Clamp(x-170,area.Left/dpi.DpiScaleX,Math.Max(area.Left/dpi.DpiScaleX,area.Right/dpi.DpiScaleX-340));
  double top=y-85;
  if(top<area.Top/dpi.DpiScaleY)top=p.Bottom/dpi.DpiScaleY+3;
  double oldLeft=layer.Left;
  if(!layer.IsVisible||x-layer.Left<43||x-layer.Left>297)layer.Left=left;
  if(layer.IsVisible&&oldLeft!=layer.Left&&double.IsFinite(oldLeft))pet.Shift(oldLeft-layer.Left,0);
  anchor=new(x-layer.Left,81);
  if(!layer.IsVisible||Math.Abs(layer.Top-top)>1)layer.Top=top;
  if(!layer.IsVisible)layer.Show();
  pet.Refresh();
 }
 internal static string Added(string old,string value){
  for(int n=1;n<=6&&n<=value.Length;n++){
   int retained=value.Length-n;
   if(old.Length<retained||old.Length!=retained&&value.Length!=DeskField.Limit)continue;
   if(old.AsSpan(old.Length-retained).SequenceEqual(value.AsSpan(0,retained)))return value[^n..];
  }
  return null;
 }
 internal static bool RemovedOne(string old,string current){
  if(old.Length==0)return false;
  return (current.Length==old.Length-1||old.Length==DeskField.Limit&&current.Length==old.Length)
    &&current.EndsWith(old[..^1],StringComparison.Ordinal);
 }
 // Visual feedback only. Never infer undo or a replacement from a batch.
 internal static bool RemovedBatch(string old,string current){
  if(old.Length<2||old==current)return false;
  if(current.Length<=old.Length-2&&old.StartsWith(current,StringComparison.Ordinal))return true;
  if(old.Length<DeskField.Limit)return false;
  for(int n=2;n<=12;n++){
   int keep=old.Length-n;
   if(current.Length>=keep&&current.AsSpan(current.Length-keep).SequenceEqual(old.AsSpan(0,keep)))return true;
  }
  return false;
 }
 internal static Change RevertAfterDelete(Change item,string old,string current,bool word){
  if(!Session.CanRevert(item)||!RemovedOne(old,current))return null;
  if(!old.EndsWith(item.After,word?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal))return null;
  return new Change(current[^(item.After.Length-1)..],item.Before[..^1]);
 }
 // Word can capitalize the first letter while committing the last letters and delimiter.
 internal static int? Capitalized(string prior,string value){
  if(prior.Length==0||value.Length<prior.Length||value.Length-prior.Length>6||
     !char.IsLower(prior[0])||char.ToUpperInvariant(prior[0])!=value[0]||
     !value.AsSpan(1,prior.Length-1).SequenceEqual(prior.AsSpan(1))||
     prior.Length>32||!prior.All(char.IsLetter))return null;
  return prior.Length;
 }
 async void Poll(object sender,EventArgs e){
  if(disposed||mask==0||Store.P.Pause){Forget();return;}
  var w=GetForegroundWindow();GetWindowThreadProcessId(w,out int pid);
  if(last!=null&&(w!=last.Window||pid!=last.Pid||!last.Active())){revision++;Forget();}
  if(running||Environment.TickCount64<skipUntil)return;
  running=true;int version=revision;
  try{
   long now=Environment.TickCount64;
   if(w==0||pid==Environment.ProcessId||pid==0||onlyProcess!=0&&pid!=onlyProcess)return;
   if(w!=cached||pid!=process||now>=refresh){
    var exclusions=ignored;
    int found=await Task.Run(()=>Identify(w,pid,exclusions));
    if(disposed||revision!=version||w!=GetForegroundWindow())return;
    cached=w;process=pid;app=found;refresh=now+3000;
   }
   if((mask&app)==0){if(last!=null)Forget();return;}
   var prev=last;
   var f=await Task.Run(()=>DeskField.ReadStable(w,pid,app,prev,()=>revision==version&&!Store.P.Pause));
   if(disposed||version!=revision||mask==0||Store.P.Pause)return;
   if(f==null||!f.Active()){Forget();return;}
   now=Environment.TickCount64;
   if(!f.Same(prev)){
    Forget();last=f;Follow(f);idle=now;Diagnostic?.Invoke("ready");return;
   }
   if(skipUntil!=0){
    // After shortening a suffix, the next bounded snapshot can regain a left prefix.
    if(f.Left.Length==DeskField.Limit&&prev.Left.Length<DeskField.Limit&&
       f.Left.EndsWith(prev.Left,StringComparison.Ordinal))prev.Left=f.Left;
    skipUntil=0;
    if(f.Left!=prev.Left&&app==Word&&prev.Left.Equals(f.Left,StringComparison.OrdinalIgnoreCase)){
     prev.Left=f.Left;
    }
   }
   if(now-idle>15000){session.Clear();Unbind();idle=now;}
   last=f;Follow(f);session.Expire(now);
   if(prev.Right!=f.Right&&!(app==Chrome&&prev.Left==""&&f.Right=="")){
    session.Clear();Unbind();return;
   }
   string added=prev.Left==f.Left?"":Added(prev.Left,f.Left);
   if(app==Word&&added==null&&Capitalized(prev.Left,f.Left) is int prefix){
    session.Clear();
    foreach(char letter in f.Left[..prefix])session.Type(letter,Store.P,now,true);
    added=f.Left[prefix..];
   }
   Change change=null;
   bool undo=false;
   if(added==null){
    change=RevertAfterDelete(session.Last,prev.Left,f.Left,app==Word);
    if(change==null){
     if(RemovedOne(prev.Left,f.Left)){
      session.Backspace();pet?.Observe(session.Act);pet?.Delete(false);
     }else{
      session.Clear();
      if(RemovedBatch(prev.Left,f.Left))pet?.Delete(true);
     }
     Unbind();Diagnostic?.Invoke("reposition");return;
    }
    undo=session.Undo(now,true)!=null;
    if(!undo){Unbind();return;}
   }else if(added.Length>0){
    request=0;idle=now;priorLanguage=switched=0;
    foreach(char c in added){
     if(c is '\r' or '\n'){session.NewLine(Store.P,now,true);pet?.Observe(session.Act);pet?.Jump();change=null;continue;}
     if(char.IsControl(c)||char.IsSurrogate(c)){session.Clear();change=null;continue;}
     if(change!=null)session.Clear();
     change=session.Type(c,Store.P,now,true);
     Feedback.Act(c,false,false,true);Keys++;
     pet?.Observe(session.Act);pet?.Input(c,false,false);
     if(" .,?!;:".Contains(c))pet?.Respond(session.Ending(change?.After));
    }
    if(change==null&&Store.P.Hints&&" .,?!;:".Contains(added[^1]))session.Propose(Store.P,now);
   }else if(request==UndoId){
    var old=session.Undo(now,true);undo=true;
    if(old!=null){
     var actual=old.After;
     if(app==Word&&f.Left.EndsWith(old.After,StringComparison.OrdinalIgnoreCase))actual=f.Left[^old.After.Length..];
     change=new Change(actual,old.Before);
    }
   }else if(request==HintId)change=session.Accept(Store.P,now);
   request=0;
   if(change!=null){
    Unbind();
    var before=change.Before;var after=change.After;
    bool ok=await Task.Run(()=>f.Replace(before,after,()=>revision==version&&(mask&f.App)!=0&&!Store.P.Pause));
    if(disposed||version!=revision)return;
    if(!ok||!f.Active()){Diagnostic?.Invoke("refused");Forget();return;}
    string expected=f.Left[..^before.Length]+after;
    f.Left=expected.Length>DeskField.Limit?expected[^DeskField.Limit..]:expected;
    skipUntil=Environment.TickCount64+(app is Discord or Chrome?165:app==Word?130:55);
    if(undo){
     if(switched!=0&&GetKeyboardLayout(f.Thread)==switched)f.Language(priorLanguage);
     Undos++;priorLanguage=switched=0;
    }else{
     Changes++;
     if(!string.IsNullOrEmpty(change.Language)){
      priorLanguage=GetKeyboardLayout(f.Thread);
      switched=F.InputLanguage.InstalledInputLanguages.Cast<F.InputLanguage>().FirstOrDefault(x=>x.Culture.TwoLetterISOLanguageName==change.Language)?.Handle??0;
      if(priorLanguage!=switched)f.Language(switched);
     }
    }
    if(Store.P.Stats)Meter.Update(0,undo?0:1,undo?1:0);
    pet?.Observe(session.Act);pet?.Input('\0',!undo,undo);Diagnostic?.Invoke(undo?"undo":"changed");
   }
   Bind();
  }catch(Exception err){Diagnostic?.Invoke(err.GetType().Name);Forget();cached=0;}
  finally{
   running=false;
   if(!disposed)timer.Interval=TimeSpan.FromMilliseconds(last!=null?24:(mask&app)!=0?85:150);
  }
 }
 public void Dispose(){
  if(disposed)return;
  disposed=true;Configure(0);source?.RemoveHook(Hot);timer.Tick-=Poll;layer?.Close();
 }
}

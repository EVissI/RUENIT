using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Windows.Forms;
using A=System.Windows.Automation.AutomationElement;
using static System.Windows.Automation.Text.TextPatternRangeEndpoint;
using static DesktopApi;

internal static class DesktopApi {
 internal const int Telegram=1,Discord=2,Chrome=4,Word=8,Notepad=16,Universal=32;
 [DllImport("user32.dll")]internal static extern nint GetForegroundWindow();
 [DllImport("user32.dll")]internal static extern uint GetWindowThreadProcessId(nint w,out int pid);
 [DllImport("user32.dll")]internal static extern nint GetAncestor(nint w,int type);
 [DllImport("user32.dll")]internal static extern bool IsIconic(nint w);
 [DllImport("user32.dll")]internal static extern bool IsWindowEnabled(nint w);
 [DllImport("user32.dll")]internal static extern bool GetWindowRect(nint w,out Box r);
 [DllImport("user32.dll")]internal static extern bool GetGUIThreadInfo(uint t,ref Gui g);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(nint w,StringBuilder s,int n);
 [DllImport("user32.dll")]internal static extern nint GetKeyboardLayout(uint t);
 [DllImport("user32.dll")]internal static extern bool PostMessage(nint w,int m,nint wp,nint lp);
 [DllImport("user32.dll")]internal static extern bool RegisterHotKey(nint w,int id,uint mod,uint key);
 [DllImport("user32.dll")]internal static extern bool UnregisterHotKey(nint w,int id);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")]static extern uint SendInput(uint count,Key[] input,int size);
 [DllImport("user32.dll")]internal static extern bool ClientToScreen(nint w,ref Pt p);
 [DllImport("kernel32.dll")]static extern nint OpenProcess(uint a,bool inherit,int id);
 [DllImport("advapi32.dll")]static extern bool OpenProcessToken(nint proc,uint access,out nint tok);
 [DllImport("advapi32.dll")]static extern bool GetTokenInformation(nint tok,int info,out int value,int len,out int used);
 [DllImport("kernel32.dll")]static extern bool CloseHandle(nint handle);
 [StructLayout(LayoutKind.Sequential)]internal struct Box{public int left,top,right,bottom;}
 [StructLayout(LayoutKind.Sequential)]internal struct Pt{public int x,y;}
 [StructLayout(LayoutKind.Sequential)]internal struct Gui{public int size,flags;public nint active,focus,capture,owner,move,caret;public Box rect;}
 [StructLayout(LayoutKind.Explicit,Size=40)]struct Key{
  [FieldOffset(0)]public uint type;
  [FieldOffset(8)]public ushort vk;
  [FieldOffset(10)]public ushort code;
  [FieldOffset(12)]public uint flags;
 }
 internal static bool Standard(int id){
  nint p=OpenProcess(0x1000,false,id),t=0;
  try{return p!=0&&OpenProcessToken(p,8,out t)&&GetTokenInformation(t,20,out int elevated,4,out _)&&elevated==0;}
  finally{if(t!=0)CloseHandle(t);if(p!=0)CloseHandle(p);}
 }
 internal static string Class(nint w){var b=new StringBuilder(160);GetClassName(w,b,b.Capacity);return b.ToString();}
 internal static bool Ready()=>GetAsyncKeyState(1)>=0&&GetAsyncKeyState(16)>=0&&GetAsyncKeyState(17)>=0&&GetAsyncKeyState(18)>=0&&GetAsyncKeyState(91)>=0&&GetAsyncKeyState(92)>=0;
 internal static bool Printable(string s)=>s is {Length:>0 and <=96}&&s.All(c=>!char.IsControl(c)&&!char.IsSurrogate(c)&&c!='\u2028'&&c!='\u2029');
 // One batch of printable Unicode only. No clipboard or per-key hook.
 internal static bool Insert(string text,Func<bool> valid,int select=0){
  if(!Printable(text))return false;
  if(select is <0 or >96)return false;
  var batch=new Key[text.Length*2+(select>0?2*select+2:0)];
  int i=0;
  if(select>0){
   batch[i++]=new(){type=1,vk=16};
   for(int k=0;k<select;k++){
    batch[i++]=new(){type=1,vk=37,flags=1};
    batch[i++]=new(){type=1,vk=37,flags=3};
   }
   batch[i++]=new(){type=1,vk=16,flags=2};
  }
  foreach(char c in text){batch[i++]=new(){type=1,code=c,flags=4};batch[i++]=new(){type=1,code=c,flags=6};}
  return valid()&&Ready()&&SendInput((uint)i,batch,40)==i;
 }
 internal static bool FormsHost(string cls)=>cls.StartsWith("WindowsForms10.Window.",StringComparison.OrdinalIgnoreCase);
 internal static bool WpfHost(string cls)=>cls.StartsWith("HwndWrapper[",StringComparison.Ordinal);
 internal static bool GenericHost(string name,string cls,string[] exclusions){
  if(exclusions==null||string.IsNullOrEmpty(name)||!name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)||
     !(FormsHost(cls)||WpfHost(cls))||exclusions.Contains(name,StringComparer.OrdinalIgnoreCase))return false;
  // Never recover a disabled dedicated editor via the generic path.
  return name.ToLowerInvariant() is not ("telegram.exe" or "discord.exe" or "chrome.exe" or "winword.exe" or
   "notepad.exe" or "ruenit.exe" or "note.exe" or "pad.exe" or "keepass.exe" or "keepassxc.exe" or
   "1password.exe" or "bitwarden.exe" or "credentialuibroker.exe" or "logonui.exe" or "consent.exe");
 }
 internal static int Identify(nint w,int id,string[] exclusions=null){
  if(id==Environment.ProcessId||!Standard(id))return 0;
  using var p=Process.GetProcessById(id);
  string file=p.MainModule?.FileName;
  if(string.IsNullOrEmpty(file))return 0;
  var c=Class(w);
  var name=Path.GetFileName(file).ToLowerInvariant();
  if(name is not ("telegram.exe" or "discord.exe" or "chrome.exe" or "winword.exe" or "notepad.exe"))
   return GenericHost(name,c,exclusions)?Universal:0;
  var company=FileVersionInfo.GetVersionInfo(file).CompanyName??"";
  return name switch{
   "notepad.exe" when c=="Notepad"&&company.Contains("Microsoft")=>Notepad,
   "winword.exe" when c=="OpusApp"&&company.Contains("Microsoft")=>Word,
   "telegram.exe" when (c.EndsWith("MainWindow")||c.StartsWith("Qt")&&c.EndsWith("QWindowIcon"))&&company.Contains("Telegram",StringComparison.OrdinalIgnoreCase)=>Telegram,
   "discord.exe" when c=="Chrome_WidgetWin_1"&&company.Contains("Discord",StringComparison.OrdinalIgnoreCase)=>Discord,
   "chrome.exe" when c=="Chrome_WidgetWin_1"&&company.Contains("Google")=>Chrome,
   _=>0};
 }
}

internal sealed class DeskField {
 internal int App,Pid;
 internal nint Window,Focus;
 internal uint Thread;
 internal A Element;
 internal TextPattern Pattern;
 internal TextPatternRange Caret;
 internal string Left,Right;
 internal Rect Place;
 internal const int Limit=96;
 internal bool Same(DeskField f)=>f!=null&&App==f.App&&Pid==f.Pid&&Window==f.Window&&Focus==f.Focus&&Automation.Compare(Element,f.Element);
 internal bool Active(){
  if(Window==0||Window!=GetForegroundWindow()||GetWindowThreadProcessId(Window,out int pid)!=Thread||pid!=Pid||IsIconic(Window)||!IsWindowEnabled(Window))return false;
  var g=new Gui{size=Marshal.SizeOf<Gui>()};
  return GetGUIThreadInfo(Thread,ref g)&&g.focus==Focus&&g.active==Window;
 }
 static bool WebDocument(A e){
  for(int i=0;i<18;i++){
   e=TreeWalker.ControlViewWalker.GetParent(e);
   if(e==null||e.Current.ControlType==ControlType.Window)return false;
   if(e.Current.ControlType==ControlType.Document)return true;
  }
  return false;
 }
 internal static bool Recognized(int id,ControlType role,string framework,string cls,Rect r,Rect window){
  if(r.IsEmpty||r.Width<12||r.Height<9||!window.IntersectsWith(r))return false;
  if(id==Universal){
   if(framework=="WPF")return role==ControlType.Edit&&cls=="TextBox"||role==ControlType.Document&&cls=="RichTextBox";
   if(framework is not ("WinForm" or "Win32"))return false;
   return role==ControlType.Edit&&cls.StartsWith("WindowsForms10.Edit.",StringComparison.OrdinalIgnoreCase)||
    role==ControlType.Document&&cls.StartsWith("WindowsForms10.RichEdit50W.",StringComparison.OrdinalIgnoreCase);
  }
  if(id==Notepad)return (role==ControlType.Document||role==ControlType.Edit)&&cls is "Edit" or "RichEditD2DPT" or "RichEditD2D" or "RichEdit50W" or "RICHEDIT50W";
  if(id==Word)return role==ControlType.Document&&cls=="_WwG";
  if(role!=ControlType.Edit)return false;
  if(id==Telegram)return framework=="Qt"&&cls.EndsWith("Ui::InputField::Inner",StringComparison.Ordinal)&&r.Bottom>=window.Top+.8*window.Height&&r.Width>=window.Width*.22;
  if(framework!="Chrome")return false;
  if(id==Discord)return cls.Contains("slateTextArea",StringComparison.OrdinalIgnoreCase)&&r.Bottom>window.Top+.55*window.Height;
  return id==Chrome&&cls!="OmniboxViewViews"&&!cls.EndsWith("Views",StringComparison.Ordinal);
 }
 // Chromium and Word can publish the text and the caret in separate updates.
 // Recheck an inconsistent frame once before feeding it to the session.
 internal static DeskField ReadStable(nint w,int pid,int app,DeskField last,Func<bool> allowed){
  var f=Capture(w,pid,app,last);
  if(f==null||last==null||app is not (Word or Discord or Chrome)||!last.Same(f))return f;
  if(last.Right==f.Right&&(last.Left==f.Left||DesktopAccess.Added(last.Left,f.Left)!=null||DesktopAccess.RemovedOne(last.Left,f.Left)))return f;
  System.Threading.Thread.Sleep(22);
  if(!allowed()||!last.Active())return null;
  return Capture(w,pid,app,last);
 }
 internal static DeskField Capture(nint w,int pid,int app,DeskField last=null){
  if(w==0||app==0||GetForegroundWindow()!=w||!GetWindowRect(w,out var bounds))return null;
  var t=GetWindowThreadProcessId(w,out int owner);
  var g=new Gui{size=Marshal.SizeOf<Gui>()};
  if(pid!=owner||!GetGUIThreadInfo(t,ref g)||g.focus==0||g.active!=w||GetAncestor(g.focus,2)!=w)return null;
  var e=A.FocusedElement;
  if(e==null)return null;
  var s=e.Current;
  if(s.ProcessId!=pid||s.IsPassword||!s.IsEnabled||!s.HasKeyboardFocus||s.IsOffscreen)return null;
  var r=s.BoundingRectangle;
  if(!Recognized(app,s.ControlType,s.FrameworkId,s.ClassName,r,new Rect(bounds.left,bounds.top,bounds.right-bounds.left,bounds.bottom-bounds.top)))return null;
  if(app==Universal){
   if(s.FrameworkId=="WPF"){
    if(!WpfHost(Class(w))||g.focus!=w)return null;
   }else if(!FormsHost(Class(w))||g.focus!=s.NativeWindowHandle||Class(g.focus)!=s.ClassName)return null;
  }
  var f=new DeskField{App=app,Pid=pid,Window=w,Thread=t,Focus=g.focus,Element=e};
  if(app==Chrome&&!f.Same(last)&&!WebDocument(e))return null;
  if(!e.TryGetCurrentPattern(TextPattern.Pattern,out var pat))return null;
  f.Pattern=(TextPattern)pat;
  var selection=f.Pattern.GetSelection();
  if(selection.Length!=1)return null;
  var caret=f.Caret=selection[0];
  if(caret.CompareEndpoints(Start,caret,End)!=0)return null;
  object ro=caret.GetAttributeValue(TextPattern.IsReadOnlyAttribute);
  if(ro is not false&&(!e.TryGetCurrentPattern(ValuePattern.Pattern,out var val)||((ValuePattern)val).Current.IsReadOnly))return null;
  if(!f.Active())return null;
  // Chromium may expose a virtual trailing line break beyond the editor.
  // Never read a range beyond the document of the focused control.
  var doc=f.Pattern.DocumentRange;
  var pos=caret.GetBoundingRectangles().LastOrDefault();
  if(caret.CompareEndpoints(Start,doc,Start)<0)return null;
  if(caret.CompareEndpoints(End,doc,End)>0){
   if(app is not (Discord or Chrome)||pos.Height<=0||!r.IntersectsWith(pos))return null;
   caret=f.Caret=doc.Clone();
   caret.MoveEndpointByRange(Start,doc,End);
  }
  var back=caret.Clone();back.MoveEndpointByUnit(Start,TextUnit.Character,-Limit);
  var front=caret.Clone();front.MoveEndpointByUnit(End,TextUnit.Character,5);
  if(back.CompareEndpoints(Start,doc,Start)<0)back.MoveEndpointByRange(Start,doc,Start);
  if(front.CompareEndpoints(End,doc,End)>0)front.MoveEndpointByRange(End,doc,End);
  f.Left=Normal(back.GetText(Limit));f.Right=Normal(front.GetText(5));
  if(app is Discord or Chrome){
   f.Left=f.Left.TrimStart('\uFEFF','\u200b');
   f.Right=f.Right.TrimEnd('\r','\n','\uFEFF','\u200b');
  }
  if(app==Word||app==Universal&&s.ControlType==ControlType.Document)f.Right=f.Right.TrimEnd('\r','\n');
  if(pos.Height<=0&&g.caret!=0){
   var pt=new Pt{x=g.rect.left,y=g.rect.top};
   if(ClientToScreen(g.caret,ref pt))pos=new Rect(pt.x,pt.y,1,Math.Max(12,g.rect.bottom-g.rect.top));
  }
  if(pos.Height<=0&&f.Left.Length!=0){
   var prev=caret.Clone();prev.MoveEndpointByUnit(Start,TextUnit.Character,-1);
   var x=prev.GetBoundingRectangles().LastOrDefault();
   if(x.Height>0)pos=new Rect(x.Right,x.Top,1,x.Height);
  }
  f.Place=pos.Height>0&&r.IntersectsWith(pos)?pos:new Rect(r.Left+12,r.Top+2,1,16);
  return f.Active()?f:null;
 }
 internal static string Normal(string text)=>text.Replace('\u00a0',' ');
 internal bool Replace(string before,string after,Func<bool> allowed){
  if(!Printable(before)||!Printable(after)||!allowed()||!Active()||!Ready())return false;
  var fresh=Capture(Window,Pid,App);
  if(!Same(fresh)||fresh.Left!=Left||fresh.Right!=Right||!Left.EndsWith(before,StringComparison.Ordinal))return false;
  var span=fresh.Caret.Clone();
  if(span.MoveEndpointByUnit(Start,TextUnit.Character,-before.Length)!=-before.Length||
     Normal(span.GetText(before.Length+1))!=before||!allowed()||!Active()||!Ready())return false;
  if(App==Discord||App==Chrome){
   // Slate and Chromium can ignore TextRange.Select. Extend only the
   // just-verified simple LTR suffix and replace it in one input batch.
   if(!before.All(c=>c is >= ' ' and <= '~' or >= 'А' and <= 'я' or 'ё' or 'Ё'))return false;
   if(!Automation.Compare(Element,A.FocusedElement)||Element.Current.IsPassword)return false;
   return Insert(after,()=>allowed()&&Active(),before.Length);
  }
  span.Select();
  bool sent=false;
  try{
   var selected=fresh.Pattern.GetSelection();
   if(selected.Length!=1||Normal(selected[0].GetText(before.Length+1))!=before||
      selected[0].CompareEndpoints(Start,span,Start)!=0||selected[0].CompareEndpoints(End,span,End)!=0||
      !Automation.Compare(Element,A.FocusedElement)||Element.Current.IsPassword)return false;
   sent=Insert(after,()=>allowed()&&Active());return sent;
  }finally{if(!sent&&Active()&&Automation.Compare(Element,A.FocusedElement))fresh.Caret.Select();}
 }
 internal void Language(nint layout){
  if(layout!=0&&Active())PostMessage(Focus,0x0050,0,layout);
 }
}

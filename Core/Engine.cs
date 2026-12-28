using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;

public partial class Profile {
 public bool Layout{get;set;}=true;
 public int Strength{get;set;}=1;
 public HashSet<string> Personal{get;set;}=new();
 public bool Topics{get;set;}=true;
 public bool Spell{get;set;}=true;
 public bool Caps{get;set;}=true;
 public bool Punctuation{get;set;}=true;
 public Dictionary<string,string> Rules{get;set;}=new();
 public bool Note{get;set;}
 public bool Pad{get;set;}
 public int DesktopApps{get;set;}
 public bool UniversalEditors{get;set;}
 public string[] EditorExclusions{get;set;}=Array.Empty<string>();
 public bool BunnyMouse{get;set;}=true;
 public bool Roaming{get;set;}=true;
 public bool DesktopBunny{get;set;}=true;
 public bool Pause{get;set;}
 public bool Stats{get;set;}
 public bool ExternalSound{get;set;}
 public int Volume{get;set;}=30;
 public int Sound{get;set;}
 public bool AltUndo{get;set;}
 public bool Explained{get;set;}
 public bool SystemTheme{get;set;}
 public bool BunnyHome{get;set;}=true;
 public bool BunnyNote{get;set;}=true;
 public bool BunnyPad{get;set;}=true;
 public bool Motion{get;set;}=true;
 public int Version{get;set;}=1;
}
public record Change(string Before,string After,string Language="");
public partial class Engine {
 public const string En="qwertyuiop[]asdfghjkl;'zxcvbnm,.`";
 public const string Ru="йцукенгшщзхъфывапролджэячсмитьбюё";
 readonly Lexicon words;
 readonly HashSet<string> colloquial,technical;
 readonly Repairs repairs;
 readonly Language corpus;
 readonly Spelling spelling;
 readonly Phrases model;
 public int Count=>words.Count;
 public bool IsStrongWord(string word)=>word.Length is >0 and <=32&&colloquial.Contains(word.ToLowerInvariant());
 public Engine(string dir){
  words=new(Path.Combine(dir,"lex.bin"));
  colloquial=new(File.ReadLines(Path.Combine(dir,"colloquial.txt")));
  technical=new(File.ReadLines(Path.Combine(dir,"technical.txt")),StringComparer.OrdinalIgnoreCase);
  model=new(File.ReadLines(Path.Combine(dir,"phrases.txt")));
  corpus=new(dir);
  repairs=new(dir,corpus,words);
  spelling=new(repairs,corpus,words,File.ReadLines(Path.Combine(dir,"context.txt")),model);
 }
 string Translate(string w,bool prefix=false){
  bool ru=Ru.Contains(w[0]); string from=ru?Ru:En,to=ru?En:Ru;
  if(!w.All(from.Contains))return null;
  var other=new string(w.Select(c=>to[from.IndexOf(c)]).ToArray());
  if(prefix)return words.Lookup(other,true)>0?other:null;
  int frequency=words.Lookup(other);
  if(frequency<0)return null;
  if(w.Length==4&&frequency<159&&!colloquial.Contains(other))return null;
  if(w.Length<4&&(!colloquial.Contains(other)||w.All(char.IsLetter)))return null;
  return other;
 }
 static bool AlphabetChanged(string body,string raw){
  int i=body.Length-raw.Length-1;
  while(i>=0&&char.IsWhiteSpace(body[i]))i--;
  if(i<0||!char.IsLetter(body[i])||Lexicon.Code(char.ToLowerInvariant(body[i]))==255)return false;
  return (char.ToLowerInvariant(body[i])>'z')!=(char.ToLowerInvariant(raw[0])>'z');
 }
 public Change Decide(string text,Profile p,bool allowed=true){
  if(!allowed||p.Pause||text.Length<2||text.Length>128||!" \r\n\t!?.,;:".Contains(text[^1]))return null;
  var tail=text[^1];var body=text[..^1];var raw=Regex.Match(body,@"\S+$").Value;
  if(raw==""||p.Rules.Any(r=>r.Value==""&&r.Key.Equals(raw,StringComparison.OrdinalIgnoreCase)))return null;
  if(p.Rules.TryGetValue(raw,out var expansion)&&expansion.Length>0)return new(raw+tail,expansion+tail);
  var w=raw.ToLowerInvariant();
  if(w.Length>32||p.Personal.Any(x=>w.Equals(x,StringComparison.OrdinalIgnoreCase)))return null;
  if(terms.Contains(w))return null;
  if(p.Spell&&p.Strength==1&&raw!=w&&raw.Length>=3&&raw.All(char.IsLetter)&&
    body.Length>raw.Length&&char.IsUpper(raw[0])&&!AlphabetChanged(body,raw)&&
    p.Personal.Count==0&&(!p.Layout||Translate(w)==null)&&words.Lookup(w)<0)return null;
  if(p.Spell&&p.Strength>0&&raw==w&&!w.All(char.IsLetter)){
   var prose=DecoratedWord(raw,tail,p);
   if(prose!=null)return prose;
  }
  if(p.Spell&&raw.Length>=4&&"«“(\"".Contains(raw[0])&&raw[1..].All(char.IsLetter)){
   var inside=Decide(raw[1..]+tail,p);
   if(inside!=null&&inside.Language==""&&inside.Before==raw[1..]+tail)return new(raw+tail,raw[0]+inside.After);
  }
  if(p.Spell&&p.Strength>0&&raw!=raw.ToUpperInvariant()&&raw[1..]==w[1..]){
   if(fused.TryGetValue(w,out var separated))return new(raw+tail,Phrases.Restore(separated,raw)+tail);
   if(w=="дамой"&&raw==w){
    string prev=Phrases.Context(body[..^raw.Length]);
    if(MotionVerb(prev[(prev.LastIndexOf(' ')+1)..]))return new(raw+tail,"домой"+tail);
   }
  }
  int frequency=words.Lookup(w);
  bool known=frequency>=-1||corpus.Valid(w)||repairs.Attested(w)||corpus.WithYo(w);
  // Repeated matching borders usually decorate a nickname or identifier.
  bool decorated=w.Length>=5&&w[0]==w[^1]&&(w[1]==w[0]||w[^2]==w[0]&&w[0]!='и');
  var mapped=p.Layout&&w.Length is >=3 and <=32&&!known?Translate(w):null;
  if(p.Layout&&w.Length<32&&".,;".Contains(tail)&&!known&&Translate(w+tail,true)!=null)return null;
  if(mapped==null&&p.Layout&&char.IsWhiteSpace(tail)&&w.Length is >=4 and <=32&&".,;".Contains(w[^1])&&Translate(w,true)!=null){
   var pending=Decide(raw[..^1]+" ",p);
   if(pending!=null)return new(raw+tail,pending.After[..^1]+raw[^1]+tail,pending.Language);
  }
  // A comma inside a recognized keyboard sequence can stand for Cyrillic б.
  if(p.Punctuation && !(raw.Contains(',')&&mapped!=null)){
   if(p.Spell&&p.Strength>=2){
    var clause=Regex.Match(body,@"(?i)(?:^|\s)(не знаю|не понимаю|мне кажется|я уверен|я думаю) (что|как|почему|где)$");
    if(clause.Success)return new(clause.Groups[1].Value+" "+raw+tail,clause.Groups[1].Value+", "+raw+tail);
    if(w=="но"&&Regex.IsMatch(body,@"(?i)[а-яё]{3,} но$"))return new(" "+raw+tail,", "+raw+tail);
   }
   var m=Regex.Match(body,@"(?i)(?:^|\s)(я думаю) (что)$");
   if(m.Success)return new(m.Groups[1].Value+" "+raw+tail,m.Groups[1].Value+", "+raw+tail);
   m=Regex.Match(body,@"(?:^|\s)([а-яА-ЯёЁa-zA-Z]+) *, *([а-яА-ЯёЁa-zA-Z]+)$");
   if(m.Success){
    var old=body[m.Groups[1].Index..];var next=m.Groups[1].Value+", "+m.Groups[2].Value;
    if(old!=next)return new(old+tail,next+tail);
   }
  }
  string context=p.Spell?Phrases.Context(body[..^raw.Length]):"";
  if(p.Spell&&p.Strength>0&&context.Length>0&&raw==w&&w.Length>=1&&w.All(char.IsLetter)){
   string left=context[(context.LastIndexOf(' ')+1)..];
   if(!(left=="по"&&w=="тому")&&repairs.Together(left,w)==0&&(mapped==null||words.Lookup(left+w)>1000)&&left.Length>=1&&left.All(c=>Lexicon.Code(c)!=255)&&left.Length+w.Length is >=4 and <=30&&left is not ("не" or "not" or "no")&&
      ((left.Length+w.Length>=5&&w.Length>=2&&(!known||words.Lookup(left)<-1&&!corpus.Valid(left)))||
       (model.Join(left,w)&&words.Lookup(left+w)>=200||JoinEvidence(left,w,words.Lookup(left),frequency)))){
    string joined=left+w;
    if((words.Lookup(joined)>=0||joined.Length>=6&&corpus.Valid(joined))&&!colloquial.Contains(joined)&&
       !p.Rules.Keys.Concat(p.Personal).Any(x=>x.Equals(left,StringComparison.OrdinalIgnoreCase))){
     string both=body[^(joined.Length+1)..];
     if(both==left+" "+raw)return new(both+tail,joined+tail);
    }
   }
  }
  if(p.Spell&&p.Strength==1&&mapped==null&&context.Length>0&&(corpus.English(w)||repairs.Typical(w)>=38&&w.Length>=4)&&!p.Personal.Any(x=>Math.Abs(x.Length-w.Length)<=1&&x.Length>0&&char.ToLowerInvariant(x[0])==w[0]))return null;
  if(p.Spell&&p.Strength>0&&raw==w&&w.Length>=3&&w.Length<=10&&context.Length>0&&frequency>=-1&&
     frequency<=4500&&!decorated&&w.All(char.IsLetter)&&!corpus.Valid(w)&&repairs.Usage(w)<20&&!colloquial.Contains(w)){
   string left=context[(context.LastIndexOf(' ')+1)..];
   if(repairs.Together(left,w)==0&&repairs.Typical(w)<36){
    var better=repairs.Find(w,context,left);
    if(better!=null&&!colloquial.Contains(better)&&!Protected(p,better)&&repairs.Seen(better)){
     int ratio=words.Lookup(better)/Math.Max(1,frequency);
     if(ratio>=12&&repairs.Usage(better)>=46&&repairs.Usage(w)==0&&better.Length>=w.Length||ratio>=24&&repairs.PairCount(left,better)>=10||ratio>=100&&better.Length>=w.Length&&words.Lookup(better)>4000||
        frequency<0&&better.Length>=w.Length-1&&words.Lookup(better)>350)
      return new(raw+tail,better+tail);
    }
   }
  }
  if(p.Spell&&p.Strength>0&&(frequency==-1||frequency is >0 and <250&&w.Length>=7&&w[0]<='z')&&raw==w&&!decorated&&w.All(char.IsLetter)){
   var restored=repairs.MissingInReserve(w,frequency);
   if(restored!=null&&!colloquial.Contains(restored))return new(raw+tail,restored+tail);
  }
  // A noisy subtitle reserve also contains transpositions. Require independent context.
  if(p.Spell&&p.Strength>0&&frequency==-1&&context.Length>0&&w.Length>=4&&raw==w&&!corpus.Valid(w)){
   string left=context[(context.LastIndexOf(' ')+1)..];
   for(int i=0;i<w.Length-1;i++){
    string candidate=w[..i]+w[i+1]+w[i]+w[(i+2)..];
    if(words.Lookup(candidate)>5000&&corpus.Rank(context,left,left,candidate)>=34&&!colloquial.Contains(candidate))
     return new(raw+tail,candidate+tail);
   }
  }
  if(p.Spell&&p.Strength==3&&mapped==null&&!known&&raw==w&&w.Length>=5&&w.All(En.Contains)&&w.Any(char.IsLetter)){
   foreach(int direction in new[]{-1,1}){
    string moved=Phrases.Shift(w,direction);
    if(moved!=w&&words.Lookup(moved)>1000&&!colloquial.Contains(moved))return new(raw+tail,moved+tail);
   }
  }
  if(p.Spell&&p.Strength>=2&&!decorated&&raw.Length>=2&&Regex.IsMatch(w,@"^[a-zа-яё]+$")&&
     (raw==w||raw==raw.ToUpperInvariant()||raw[1..]==w[1..])){
   string prev=context[(context.LastIndexOf(' ')+1)..];
   if(!(prev=="по"&&w=="тому")&&repairs.Together(prev,w)==0&&prev.Length>=2&&model.Join(prev,w)&&words.Lookup(prev+w)>=100&&
      !p.Rules.Keys.Concat(p.Personal).Any(x=>x.Equals(prev,StringComparison.OrdinalIgnoreCase))&&
      (words.Lookup(prev)<0||!known||p.Strength==3&&words.Lookup(prev+w)>2000)){
    string both=body[^(prev.Length+1+raw.Length)..];
    if(both[..prev.Length].Equals(prev,StringComparison.OrdinalIgnoreCase))
     return new(both+tail,Phrases.Restore(prev+w,both)+tail);
   }
   string split=model.Split(w);
   if(split!=""&&(!known||p.Strength==3&&(words.Lookup(w)<0||w is "thankyou" or "незнаю")))
    return new(raw+tail,Phrases.Restore(split,raw)+tail);
   if(p.Strength==3&&words.Lookup(w)<0&&raw!=raw.ToUpperInvariant()){
    string restored=model.Complete(w);
    if(restored!=""&&(w.Length>=4&&!known&&(restored.Length-w.Length>=2||prev==""&&w.Length<=5)||model.Bonus(context,prev,restored)>=32))
     return new(raw+tail,Phrases.Restore(restored,raw)+tail);
   }
   if(!known||p.Strength==3&&words.Lookup(w)<100&&Regex.IsMatch(w,@"(.)\1{2,}")){
    string clean=Phrases.Homoglyphs(w);
    if(clean!=w&&words.Lookup(clean)>100&&!colloquial.Contains(clean))return new(raw+tail,Phrases.Restore(clean,raw)+tail);
    if(w.Length>=5){
     string shorter=Regex.Replace(w,@"(.)\1{2,}","$1");
     if(shorter!=w){
      string twice=Regex.Replace(w,@"(.)\1{2,}","$1$1");
      string best=words.Lookup(shorter)>=words.Lookup(twice)?shorter:twice;
      if(words.Lookup(best)>100&&!colloquial.Contains(best))return new(raw+tail,Phrases.Restore(best,raw)+tail);
     }
     if(p.Strength==3&&w[0]>'z')foreach(int direction in new[]{-1,1}){
      string shifted=Phrases.Shift(w,direction);
      if(shifted!=w&&words.Lookup(shifted)>1000&&!colloquial.Contains(shifted))
       return new(raw+tail,Phrases.Restore(shifted,raw)+tail);
     }
    }
   }
  }
  if(!Regex.IsMatch(raw,@"^(?:[a-zA-Z`\[\];',.]+|[а-яА-ЯёЁ]+)$")||raw.Length>32)return null;
  var result=w;string lang="";
  if(raw!=w && raw!=raw.ToUpperInvariant() && raw[1..]!=w[1..])return null;
  if(!known&&w.Length>=3){

   if(mapped!=null){result=mapped;lang=Ru.Contains(w[0])?"en":"ru";}
   if(result==w && p.Spell && !decorated && raw!="HELO" && w.All(char.IsLetter)){
    string guess=spelling.Guess(w,context,raw!=w,raw==raw.ToUpperInvariant(),p);
    if(context.Length==0&&guess==w&&p.Strength==1&&raw==w&&w.Length<=5){
     var missing=repairs.MissingShort(w);
     if(missing!=null&&!Protected(p,missing)&&!colloquial.Contains(missing))guess=missing;
    }
    // A plausible joined word must not be silently discarded as extra letters.
    string negative=w.StartsWith("не",StringComparison.Ordinal)?"не":w.StartsWith("not",StringComparison.Ordinal)?"not":"";
    if(negative!=""&&w.Length>=negative.Length+4&&!guess.StartsWith(negative,StringComparison.Ordinal)&&
       words.Lookup(w.AsSpan(negative.Length))>0)guess=p.Strength>=2?w.Insert(negative.Length," "):w;
    int removed=w.Length-guess.Length;
    if(removed>=2&&guess.Length>=3){
     bool prefix=w.EndsWith(guess,StringComparison.Ordinal),suffix=w.StartsWith(guess,StringComparison.Ordinal);
     if(prefix||suffix){
      string fragment=prefix?w[..removed]:w[guess.Length..];
      if(fragment is "не" or "not"||words.Lookup(fragment)>=1000)guess=w;
     }
    }
    if(!colloquial.Contains(guess)||colloquial.Contains(w)||w.Length==guess.Length&&
       Enumerable.Range(0,w.Length-1).Any(i=>w[..i]+w[i+1]+w[i]+w[(i+2)..]==guess))result=guess;
   }
  }
  if(raw==raw.ToUpperInvariant()) result=result.ToUpperInvariant();
  else if(char.IsUpper(raw[0]) || p.Caps && StartsCapitalized(body.AsSpan(0,body.Length-raw.Length)) && Regex.IsMatch(body[..^raw.Length],@"[.!?]\s+$")&&!Regex.IsMatch(body[..^raw.Length],@"(?:^|\s)(?:\p{L}|Mr|Dr|Mrs|Ms|Prof|Jr|Sr|vs|etc|гг|ул|др|руб|кв|тыс|млн|млрд|трлн|стр|рис|см|т\.е|т\.к|т\.д|т\.п|и\.о|i\.e|e\.g|[ap]\.m|\.\.)\.\s+$"))
    result=char.ToUpperInvariant(result[0])+result[1..];
  return result==raw?null:new(raw+tail,result+tail,lang);
 }
}
public enum WordMood { None, Scold, Smile, Laugh, Drop }
public partial class Session(Engine engine){
 string context="";
 public Change Last{get;private set;}
 // Evaluate only the current bounded correction context. No second input buffer.
 public WordMood Ending(string replacement=null,bool enter=false){
  var s=(replacement??context).AsSpan();
  if(s.IsEmpty)return WordMood.None;
  int end=s.Length;
  if(!enter){
   if(!char.IsWhiteSpace(s[^1])&&!".,!?;:".Contains(s[^1]))return WordMood.None;
   end--;
  }
  int start=end;
  while(start>0&&char.IsLetter(s[start-1]))start--;
  if(start>0&&!char.IsWhiteSpace(s[start-1])&&!"(«“".Contains(s[start-1]))return WordMood.None;
  if(end-start is <=0 or >32)return WordMood.None;
  var word=s[start..end].ToString().ToLowerInvariant();
  if(word is "какашка" or "какашки" or "какашку" or "какашек" or "какашкой" or "какашках"
   or "кака" or "какашечка" or "какашечки" or "какать" or "покакал" or "покакала" or "покакать"
   or "фекалии" or "фекалий" or "фекалиями" or "фекалиях" or "фикалии" or "фикалиях"
   or "кал" or "кала" or "калом" or "говно" or "говна" or "говном" or "говне" or "говнюшка"
   or "дерьмо" or "дерьма" or "дерьмом" or "дерьме" or "экскременты" or "экскрементах" or "навоз"
   or "poop" or "poo" or "poopy" or "pooping" or "pooped" or "shit" or "crap" or "turd" or "feces" or "faeces")
   return WordMood.Drop;
  if(engine.IsStrongWord(word))return WordMood.Scold;
  return word switch {
   "спасибо" or "спасибки" or "молодец" or "люблю" or "thanks" or "love"=>WordMood.Smile,
   "ахаха" or "ахах" or "хаха" or "хахаха" or "лол" or "haha" or "lol"=>WordMood.Laugh,
   _=>WordMood.None
  };
 }
 // The previous correction can be a prefix cut by an accidental space.
 // Retain only its original spelling, within the same bounded context.
 public Change Hint{get;private set;}
 long hintUntil;
 public void Propose(Profile p,long now){
  CheckTopics(p,now);
  Hint=Last==null?Suggestion(p):null;
  hintUntil=now+8000;
 }
 public Change Accept(Profile p,long now){
  if(Hint==null||now>=hintUntil||p.Pause||!p.Hints||!p.Spell||p.Strength==0)return null;
  var item=Hint;
  CheckTopics(p,now);
  if(item!=Suggestion(p))return null;
  Clear();Last=item;until=now+15000;return item;
 }
 string fragment="";
 long until;
 Change pendingHint;
 int lastRefusal,refusals;
 long refusalUntil;
 static int Pair(Change c)=>HashCode.Combine(c.Before[..^1].ToLowerInvariant(),c.After[..^1].ToLowerInvariant());
 bool Declined(Change change){
  if(Pair(change)==lastRefusal)return true;
  if(!change.Before[..^1].Contains(' '))return false;
  var a=change.Before[..^1].Split(' ');var b=change.After[..^1].Split(' ');
  if(a.Length==b.Length)for(int i=0;i<a.Length;i++)
   if(a[i]!=b[i]&&HashCode.Combine(a[i].ToLowerInvariant(),b[i].ToLowerInvariant())==lastRefusal)return true;
  return false;
 }
 bool literal;
 public void Clear(){scene=null;literal=false;pendingHint=null;refusals=0;lastRefusal=0;memory=null;context="";fragment="";Last=null;Hint=null;}
 // Called before the control deletes an unselected character at the tracked caret.
 public bool Backspace(){
  Hint=pendingHint=null;
  if(context.Length==0||Last!=null||!char.IsLetter(context[^1])){
   Clear();return false;
  }
  scene?.Back();
  context=context[..^1];
  return true;
 }
 public void Expire(long now){if(scene?.Expired(now)==true)scene=null;if(now>=refusalUntil)refusals=lastRefusal=0;if(now>=topicUntil)memory=null;if(now>=hintUntil)Hint=null;if(now>=until){Last=null;fragment="";}}
 public Change Type(char c,Profile p,long now,bool allowed){
  Last=null;Hint=pendingHint=null;
  if(!allowed||p.Pause){Clear();return null;}
  BeforeInput(p,now);
  if(context.Length==128){int i=context.IndexOf(' ');if(i<0){if(char.IsWhiteSpace(c))Clear();return null;}context=context[(i+1)..];}
  if(context.EndsWith(' ')&&!char.IsWhiteSpace(c)&&context.Count(x=>x==' ')>=8) context=context[(context.IndexOf(' ')+1)..];
  context+=c;
  literal=false;Observe(p,now,c);
  if(fragment.Length>0&&(context.Length+fragment.Length>128||now>=until||!p.Spell||p.Strength==0))fragment="";
  string prior=fragment;
  if(fragment.Length>0&&" .,?!;:".Contains(c)){
   int cut=context.LastIndexOf(' ',context.Length-2);
   if(cut>0&&cut<context.Length-2){
    var right=context[(cut+1)..^1];
    if(right.Length>=1&&right.All(char.IsLetter)&&right==right.ToLowerInvariant()){
     var candidate=engine.Decide(fragment+" "+right+c,p);
     if(candidate!=null&&candidate.Language==""&&candidate.After==fragment+right+c&&candidate.Before==fragment+" "+right+c)
      Last=new(context[(context.LastIndexOf(' ',cut-1)+1)..],candidate.After);
     if(Last==null&&right.Length>=2){
      int start=context.LastIndexOf(' ',cut-1)+1;
      var prefix=context[..start];
      string better=engine.Refine(fragment,context[start..cut],prefix,right,p);
      if(better!=null)Last=new(context[start..],better+context[cut..]);
     }
    }
   }
   fragment="";
  }
  Last??=engine.Decide(context,p);
  Last??=engine.Revisit(context,p);
  Last??=engine.RecoverCurrent(context,p);
  Last=engine.Boost(context,p,Last,prior,memory);
  Last=engine.HumanPass(context,p,Last,memory,out pendingHint);
  Last=engine.WithNext(context,p,Last,memory);
  Last=engine.SmallGap(context,p,Last);
  if(Last!=null&&engine.Respect(context,Last,memory,p)){
   Last=pendingHint=null;
  }
  if(scene!=null){
   Last=engine.Choose(context,p,scene,memory,Last,ref pendingHint,out literal);
   Last=engine.Later(context,p,scene,memory,Last,literal);
  }
  if(refusals>=2&&now<refusalUntil&&Last!=null&&Last.Language==""&&Last.Before.Length>1&&Last.After.Length>1&&Declined(Last)){
   Last=pendingHint=null;
  }
  if(Last!=null){
   if(Last.Language==""&&Last.Before!=Last.After)scene?.Corrected();
   string prefix=context[..^Last.Before.Length];
   context=Last.After.Length<=33&&!p.Rules.ContainsKey(Last.Before[..^1])&&prefix.Length+Last.After.Length<=128
    ?prefix+Last.After:"";
   while(context.Count(x=>x==' ')>8)context=context[(context.IndexOf(' ')+1)..];
   fragment="";
   if(c==' '&&Last.Language==""&&p.Spell&&Last.Before.Length is >=4 and <=30&&Last.After.Length<=31&&
      Last.Before[..^1].All(char.IsLower)&&Last.After[..^1].All(char.IsLower)&&context.Length+Last.Before.Length<=128&&
      !p.Rules.ContainsKey(Last.Before[..^1])&&context.Length>0)
    fragment=Last.Before[..^1];
   until=now+15000;
  }
  Remember(p,c);
  return Last;
 }
 // One plain Backspace removes the delimiter and rejects the whole correction.
 public static bool CanRevert(Change c)=>c!=null&&c.Before.Length>1&&c.After.Length>1&&
  " .,?!;:".Contains(c.Before[^1])&&c.After[^1]==c.Before[^1]&&
  !c.After.Any(char.IsControl)&&!c.Before.Any(char.IsControl);
 public Change Undo(long now,bool allowed){
  Expire(now);
  var item=allowed?Last:null;
  bool watch=scene!=null;
  int key=lastRefusal,n=refusals;
  Clear();
  if(item!=null&&item.Language==""&&item.Before.Length>1&&item.After.Length>1){
   lastRefusal=Pair(item);
   refusals=lastRefusal==key&&now<refusalUntil?n+1:1;
   refusalUntil=now+15000;
   if(watch){scene=new Scene();scene.Returned(now,refusals);}
  }
  return item;
 }
}






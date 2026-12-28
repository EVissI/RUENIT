using System;
using System.Collections.Generic;
using System.Linq;


// Counts only explicit, single-key suggestion confirmations. Never serialised.
public partial class Profile {
 public bool Hints{get;set;}=true;
 bool adapt;
 public bool Adapt{get=>adapt;set{adapt=value;if(!value)counts=null;}}
 byte[] counts;
 static int Pair(ReadOnlySpan<char> from,ReadOnlySpan<char> to){
  if(from.Length!=to.Length)return -1;
  int key=-1;
  for(int i=0;i<from.Length;i++){
   if(from[i]==to[i])continue;
   if(key>=0||!char.IsLower(from[i])||!char.IsLower(to[i]))return -1;
   int x=Lexicon.Code(from[i]),y=Lexicon.Code(to[i]);
   if(x>=64||y>=64||!Spelling.Near(from[i],to[i]))return -1;
   key=x*64+y;
  }
  return key;
 }
 internal int Preference(ReadOnlySpan<char> from,ReadOnlySpan<char> to){
  if(!Adapt||counts==null)return 0;
  int key=Pair(from,to);
  return key<0?0:Math.Min(12,counts[key]*3);
 }
 public int Confirm(Change change){
  if(!Adapt||change==null||Pause||!Spell||!Hints)return -1;
  int key=Pair(change.Before,change.After);
  if(key<0)return -1;
  counts??=new byte[4096];
  if(counts[key]>=4)return -1;
  counts[key]++;
  return key;
 }
 public void CancelConfirmation(int key){
  if(counts!=null&&key>=0&&key<counts.Length&&counts[key]>0)counts[key]--;
 }
}

public partial class Engine {
 static bool Protected(Profile p,string w)=>p.Personal.Any(x=>w.Equals(x,StringComparison.OrdinalIgnoreCase))||
  p.Rules.Keys.Any(x=>w.Equals(x,StringComparison.OrdinalIgnoreCase));
 static readonly HashSet<string> terms=new(StringComparer.OrdinalIgnoreCase){
  "майнер","майнеры","майнеров","майнинг","линтер","линтинг","linting","deprecation","async","await","devops","webpack","eslint","unity","unreal","undertale","vimeo","nvidia","amd","axios","jquery","vue","nginx","postgres","redis","json","yaml","npm","kotlin","rust","django","gradle","swift","nodejs","gpt","api","http","https","url","dns","ssd","gpu","cpu","fps","pvp","pve","rpg","mmorpg","лол","кек","стрим","стример","платформер","бродилка","шутер","рогалик","пинг","фпс","дпс","хп","квест","скин","билд","рейд","патч","геймплей","пати","кд","босс","баг","фикс","пуш","пул","деплой","ревью","пруф","классно","зашквар","скип","скипнуть",
  "ruenit","github","gitlab","docker","python","webhook","frontend","backend","typescript","react","figma","trello","discord",
  "steam","minecraft","roblox","dota","valorant","respawn","cooldown","nerf","buff","ggwp","afk","brb","ngl","lol","lmao",
  "вайб","рофл","плиз","имхо","щас","норм","окей","кринж","чекни","скинь","пофиксил","багфикс","коммит","релиз",
  "репозиторий","пулл","дебаг","дедлайн","бэкенд","фронтенд","хостинг","чатик","тиммейт","дискорд","афк","катка",
  "катку","лут","мид","ганк","баф","нерф","хил","дамаг","фарм","ульт","килл","тимфайт","респаун","гг","спс"
 };
 static readonly Dictionary<string,string> fused=new(){
  ["незнаю"]="не знаю",["потомучто"]="потому что",["вобщем"]="в общем",["немогу"]="не могу",
  ["несмогу"]="не смогу",["нехочу"]="не хочу",["какдела"]="как дела",["добрыйдень"]="добрый день",
  ["доброеутро"]="доброе утро",["всемпривет"]="всем привет",["досвидания"]="до свидания",
  ["howareyou"]="how are you",["seeyou"]="see you",["thankyou"]="thank you",["goodmorning"]="good morning",
  ["idontknow"]="I don't know",["letmeknow"]="let me know",["ontheway"]="on the way",["alotof"]="a lot of"
 };
 // Keep punctuation and hyphenated prose intact. Identifiers, URLs,
 // numbers and mixed scripts are not eligible for this second pass.
 Change DecoratedWord(string raw,char tail,Profile p){
  if(raw.Length<4||!raw.Any(c=>"-«»“”()’'\"".Contains(c)))return null;
  if(!System.Text.RegularExpressions.Regex.IsMatch(raw,@"^[«“(""]?(?:[a-z]+(?:-[a-z]+){0,2}(?:['’]s)?|[а-яё]+(?:-[а-яё]+){0,2})[»”)""]?$"))return null;
  var matches=System.Text.RegularExpressions.Regex.Matches(raw,@"[a-zа-яё]+");
  string result=raw;
  for(int i=matches.Count-1;i>=0;i--){
   var m=matches[i];string part=m.Value;
   if(part.Length<4||terms.Contains(part)||Protected(p,part)||colloquial.Contains(part)||words.Lookup(part)>=-1||
      corpus.Valid(part)||corpus.WithYo(part)||repairs.Attested(part))continue;
   string fix=repairs.Find(part,"","");
   if(p.Strength==1&&part.Length<=17&&EligibleNatural(part,p)&&!technical.Contains(part)&&!KeepToken(part)){
    var option=repairs.Select("","",part,"","",fix,p);
    if(option.Word!=null&&option.Familiar&&option.Score>=2.0&&option.Margin>1.5&&EligibleNatural(option.Word,p))fix=option.Word;
   }
   if(fix==null&&part.Length>=6)fix=spelling.Guess(part,"",false,false,p);
   if(fix==null||fix==part||colloquial.Contains(fix)||fix.Length<part.Length-1||Protected(p,fix))continue;
   result=result.Remove(m.Index,m.Length).Insert(m.Index,fix);
  }
  return result==raw?null:new(raw+tail,result+tail);
 }
 static bool MotionVerb(string verb)=>verb is "иду" or "еду" or "идём" or "идем" or "идёт" or "идет" or "пошел" or "пошёл" or "пошла" or "едем" or "вернулся" or "вернулась" or "пойду" or "ехать" or "идти";
 bool JoinEvidence(string a,string b,int fa,int fb){
  if(a.Length+b.Length<4||a.Length+b.Length>30||a is "не" or "no" or "not"||terms.Contains(a)||terms.Contains(b))return false;
  string whole=a+b;
  if(colloquial.Contains(whole)||repairs.PairCount(a,b)>0)return false;
  int f=words.Lookup(whole);
  if(f<0&&!corpus.Valid(whole)&&!repairs.Attested(whole))return false;
  bool single=a.Length==1&&!(a[0]<='z'?"ai":"аяивуксоб").Contains(a[0])||b.Length==1&&!(b[0]<='z'?"ai":"аяивуксоб").Contains(b[0]);
  if(repairs.Together(a,b)>0)return false;
  if(f>0&&a.Length>=3&&b.Length==1&&!"ияеуоавксai".Contains(b[0])&&repairs.Typical(whole)>24)return true;
  if(f>0&&a.Length>=2&&b.Length>=2&&repairs.Typical(whole)>=42&&
     repairs.Typical(whole)>Math.Min(repairs.Typical(a),repairs.Typical(b))+32)return true;
  if(f>0&&b.Length==1&&a.Length>=3&&fa<=0&&!corpus.Valid(a)&&repairs.Usage(a)==0)return true;
  if(f>=100&&a.Length==1&&b.Length>=3&&fb<=0&&!corpus.Valid(b)&&repairs.Usage(b)==0)return true;
  if(f>=100&&a.Length>=2&&b.Length>=2&&repairs.Usage(whole)>=26&&
    Math.Min(repairs.Usage(a),repairs.Usage(b))==0&&Math.Min(fa,fb)*5L<f)return true;
  if(f>0&&repairs.Usage(whole)>=30&&(repairs.Usage(a)==0||repairs.Usage(b)==0)&&!corpus.Valid(b)&&
    (b.Length>1||!"аиовыякуэсai".Contains(b[0])))return true;
  if(b.Length==1&&fa>0&&f>0){
   if(!"аиояивуыкуэсai".Contains(b[0])&&a.Length>=3&&(fa<300||repairs.Usage(a)==0||f>fa*4L))return true;
   if(fa<=150&&repairs.Usage(a)==0&&f>2000&&f>20*fa)return true;
   return false;
  }
  if(a.Length==1&&single&&b.Length>=3&&f>0)return true;
  if(f>0&&Math.Min(fa,fb)<0&&a.Length>=2&&b.Length>=2)return true;
  if(a.Length==1&&fb<0&&f>=500&&b.Length>=3&&!repairs.Seen(b)&&!corpus.Valid(b))return true;
  if(single&&f>300&&Math.Max(a.Length,b.Length)>=3)return true;
  if(f>400&&a.Length>=2&&b.Length>=2&&Math.Min(fa,fb)<f/7&&Math.Max(fa,fb)<f*7&&
     (!repairs.Seen(a)||!repairs.Seen(b))&&!(corpus.Valid(a)&&corpus.Valid(b)))return true;
  if(b.Length==1&&!"aiяивкуос".Contains(b[0])&&f>120)return true;
  int rare=Math.Min(fa,fb);
  if(rare<0&&f>0&&Math.Max(fa,fb)<250000&&a.Length>1&&b.Length>1)return true;
  return rare<=200&&f>=Math.Max(350,rare*16)&&Math.Max(fa,fb)<35000;
 }
 internal string Refine(string typed,string selected,string prefix,string right,Profile p){
  if(typed.Length is <3 or >10||PastPlural(prefix,selected)||Protected(p,typed)||Protected(p,selected)||Protected(p,right)||terms.Contains(right)||
    colloquial.Contains(typed)||colloquial.Contains(selected)||words.Lookup(right)<0||
    repairs.Together(selected,right)>0||repairs.Together(typed,right)>0)return null;
  string before=Phrases.Context(prefix);
  if(before.Length>0&&repairs.Together(before[(before.LastIndexOf(' ')+1)..],selected)>0)return null;
  var better=repairs.Restore(typed,before,right,words.Lookup(typed));
  return better!=null&&better!=selected&&repairs.Together(better,right)>=20&&!Protected(p,better)&&!colloquial.Contains(better)?better:null;
 }
 internal Change RecoverCurrent(string text,Profile p){
  if(!p.Spell||p.Pause||p.Strength==0||text.Length<6||!" .,?!;:".Contains(text[^1]))return null;
  int i=text.LastIndexOf(' ',text.Length-2);
  if(i<1)return null;
  string word=text[(i+1)..^1];
  if(word.Length is <3 or >18||!word.All(char.IsLower)||terms.Contains(word)||Protected(p,word)||colloquial.Contains(word))return null;
  string before=Phrases.Context(text[..(i+1)]);
  if(before.Length==0||repairs.Typical(word)>=38)return null;
  var better=repairs.Proven(word,before,"",words.Lookup(word));
  if(better==null||terms.Contains(better)||Protected(p,better)||colloquial.Contains(better))return null;
  return new(word+text[^1],better+text[^1]);
 }
 internal Change Revisit(string text,Profile p){
  if(!p.Spell||p.Pause||p.Strength==0||text.Length<5||!" .,?!;:".Contains(text[^1]))return null;
  var body=text[..^1];
  int cut=body.LastIndexOf(' ');
  if(cut<=0||cut==body.Length-1)return null;
  int start=body.LastIndexOf(' ',cut-1)+1;
  string left=body[start..cut],right=body[(cut+1)..];
  if(left.Length is <2 or >14||right.Length is <1 or >24||!left.All(char.IsLower)||!right.All(char.IsLower)||
     (left[0]>'z')!=(right[0]>'z')||terms.Contains(left)||terms.Contains(right)||Protected(p,left)||Protected(p,right)||
     colloquial.Contains(left)||corpus.English(left)||words.Lookup(right)<0)return null;
  var before=start>0?body[..(start-1)].ToLowerInvariant():"";
  int f=words.Lookup(left);
  var candidate=repairs.Neighbours(left,before,right);
  if(candidate==null&&right.Length==1)return null;
  candidate??=repairs.Restore(left,before,right,f)??repairs.Proven(left,before,right,f);
  if(candidate==null){
   if(f>400||corpus.Valid(left)||repairs.Attested(left)||repairs.PairCount(left,right)>0)return null;
   candidate=repairs.Right(left,before[(before.LastIndexOf(' ')+1)..],right,f);
  }
  if(candidate==null||candidate==left||colloquial.Contains(candidate)||Protected(p,candidate))return null;
  return new(text[start..],candidate+text[cut..]);
 }
 internal Change Suggest(string text,Profile p){
  if(!p.Hints||!p.Spell||p.Pause||p.Strength==0||text.Length<4||!" .,?!;:".Contains(text[^1]))return null;
  string body=text[..^1];int cut=body.LastIndexOf(' ');
  string w=body[(cut+1)..];
  if(w.Length is <3 or >16||p.Strength==1&&(DrawnOut(w)||Inflection(w)||technical.Contains(w))||!w.All(char.IsLower)||words.Lookup(w)>=0||terms.Contains(w)||Protected(p,w)||
     corpus.Valid(w)||corpus.WithYo(w)||repairs.Attested(w)||colloquial.Contains(w))return null;
  string context=cut>0?body[..cut].ToLowerInvariant():"";
  string prev=context[(context.LastIndexOf(' ')+1)..];
  repairs.Find(w,context,prev,out _,out var candidate,p,true);
  return candidate==null||candidate==w||colloquial.Contains(candidate)||Protected(p,candidate)?null:new(w+text[^1],candidate+text[^1]);
 }
}

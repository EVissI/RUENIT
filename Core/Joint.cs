using System;
using System.Collections.Generic;

public partial class Engine {
 // Preserve productive inflections of known nouns and technical terms.
 bool Inflection(string w){
  if(w.Length<5)return false;
  if(w[0]<='z'){
   if(w.Length>=7&&w.EndsWith("ly",StringComparison.Ordinal)&&words.Lookup(w.AsSpan(0,w.Length-2))>=5)return true;
   if(w[^1]!='s'||w[^2]=='s')return false;
   string stem=w[..^1];
   if(terms.Contains(stem)||technical.Contains(stem)||words.Lookup(stem)>=5||corpus.English(stem))return true;
   if(w.EndsWith("ies",StringComparison.Ordinal)&&words.Lookup(w[..^3]+"y")>=5)return true;
   return w.EndsWith("es",StringComparison.Ordinal)&&words.Lookup(w.AsSpan(0,w.Length-2))>=5;
  }
  for(int n=1;n<=3&&w.Length-n>=3;n++){
   if(w[^n..] is "ы" or "и" or "а" or "у" or "е" or "я" or "ом" or "ов" or "ам" or "ах" or "ами"){
    if(terms.Contains(w[..^n]))return true;
   }
  }
  return false;
 }
 static bool StartsCapitalized(ReadOnlySpan<char> prefix){
  // Respect an active lowercase conversation. A short previous sentence
  // with an initial capital is positive evidence for automatic capitals.
  int i=prefix.Length-1;
  while(i>=0&&char.IsWhiteSpace(prefix[i]))i--;
  if(i<1)return false;
  int start=i-1;
  while(start>=0&&prefix[start] is not ('.' or '!' or '?' or '\n'))start--;
  for(int j=start+1;j<i;j++)if(char.IsLetter(prefix[j]))return char.IsUpper(prefix[j]);
  return false;
 }
 // Avoid undoing agreement on a delayed revision as the next word arrives.
 internal static bool PastPlural(string context,string verb){
  if(verb.Length<4||!verb.EndsWith("ли",StringComparison.Ordinal)||context.Length==0)return false;
  var terms=context.TrimEnd().Split(' ',StringSplitOptions.RemoveEmptyEntries);
  int i=terms.Length-1;
  if(i>=0&&terms[i] is "уже" or "тоже" or "сразу" or "вчера" or "просто" or "недавно" or "давно")i--;
  return i>=0&&terms[i].ToLowerInvariant() is "мы" or "вы" or "они";
 }
 // Inspect a revisited suffix as well as a fresh token. Explicit rules,
 // layout changes and punctuation are independent of this safeguard.
 internal bool Respect(string text,Change correction,TopicMemory memory,Profile p){
  if(p.Strength!=1||!p.Spell||correction.Language!=""||correction.Before.Length<2||p.Rules.Count>0&&
     p.Rules.ContainsKey(correction.Before[..^1]))return false;
  string before=correction.Before[..^1],after=correction.After[..^1];
  if(before.Equals(after,StringComparison.OrdinalIgnoreCase))return false;
  var a=before.Split(' ');var b=after.Split(' ');
  for(int i=0;i<a.Length;i++){
   string w=a[i].ToLowerInvariant();
   if(w.Length<3||!Plain(w)||a.Length==b.Length&&w.Equals(b[i],StringComparison.OrdinalIgnoreCase))continue;
   if(technical.Contains(w)||memory?.Recognized(w)==true||DrawnOut(w)||Inflection(w))return true;
   if(a.Length==b.Length&&w.Length>=4&&Plain(b[i].ToLowerInvariant())){
    var target=b[i].ToLowerInvariant();
    if(w.StartsWith("не",StringComparison.Ordinal)&&!target.StartsWith("не",StringComparison.Ordinal)&&
       words.Lookup(w.AsSpan(2))>=20||w.StartsWith("not",StringComparison.Ordinal)&&!target.StartsWith("not",StringComparison.Ordinal)&&
       words.Lookup(w.AsSpan(3))>=20)return true;
    if(w.Length>=5&&char.IsUpper(a[i][0])&&text.Length>correction.Before.Length&&
       w[0]!=target[0]&&words.Lookup(target)<4000)return true;
    if(w.Length>=5&&w[0]>'z'&&target.Length>=4&&w.Length>target.Length&&
       w.AsSpan(0,3).SequenceEqual(target.AsSpan(0,3))&&w[^2..]==target[^2..]&&
       (corpus.Valid(w)||words.Lookup(w)>=0))return true;
   }
  }
  return false;
 }
 // A two-letter fragment is ambiguous by itself. A prefix or suffix
 // with strong evidence from both sides can recover a missing letter.
 internal Change SmallGap(string text,Profile p,Change current){
  if(current!=null||p.Strength!=1||!p.Spell||text.Length<7||!" .,?!;:".Contains(text[^1]))return current;
  int end=text.LastIndexOf(' ',text.Length-2);
  if(end<4||end>=text.Length-2)return null;
  int start=text.LastIndexOf(' ',end-1)+1;
  if(start<2||end-start!=2)return null;
  string w=text[start..end],right=text[(end+1)..^1];
  string prev=text[(text.LastIndexOf(' ',start-2)+1)..(start-1)].ToLowerInvariant();
  if(!Plain(w)||!Plain(right)||!Plain(prev)||Protected(p,w)||Protected(p,right)||Protected(p,prev)||
     words.Lookup(w)>=80||repairs.Typical(w)>10||repairs.Usage(w)>0||terms.Contains(w)||colloquial.Contains(w)||
     words.Lookup(right)<10||words.Lookup(prev)<10||(right[0]>'z')!=(w[0]>'z')||(prev[0]>'z')!=(w[0]>'z')||
     repairs.Together(prev,w)>0||repairs.Together(w,right)>0)return null;
  int best=0,second=0;
  string choice=null;
  var letters=w[0]>'z'?Ru:En;
  for(int i=0;i<3;i++)foreach(char c in letters){
   if(!char.IsLetter(c))continue;
   string s=w.Insert(i,c.ToString());
   if(choice==s||words.Lookup(s)<1000||colloquial.Contains(s)||Protected(p,s)||terms.Contains(s))continue;
   int left=repairs.Together(prev,s),next=repairs.Together(s,right);
   if(Math.Min(left,next)<12)continue;
   int value=left+next+repairs.PairCount(prev,s)+repairs.PairCount(s,right);
   if(value>best){second=best;choice=s;best=value;}
   else second=Math.Max(second,value);
  }
  if(best<80||best-second<20)return null;
  return new(text[start..],choice+text[end..]);
 }
 // A missing soft sign after a modal verb is frequent. Both forms
 // must be checked to avoid inventing a verb for a legitimate noun.
 string Infinitive(string prev,string w){
  if(w.Length<4||w[^1]!='т'||w[0]<='z'||
     prev is not ("хочу" or "хочет" or "хотел" or "хотела" or "хотели" or "хотим" or "хотят" or "хочешь" or
       "могу" or "может" or "можем" or "будет" or "буду" or "будем" or "нужно" or "надо" or
       "должен" or "должна" or "должны" or "можно" or "пора" or "решил" or "решила"))return null;
  string word=w+"ь";
  return corpus.Valid(word)&&words.Lookup(word)>=0?word:null;
 }
 // Reconsider an unresolved word and its right neighbour as one reversible
 // suffix. Don't cross punctuation, code, personal rules or app boundaries.
 internal Change WithNext(string text,Profile p,Change current,TopicMemory memory){
  if(!p.Spell||p.Pause||p.Strength!=1||text.Length<7||!" .,?!;:".Contains(text[^1])||
     current!=null&&current.Language!="")return current;
  int split=text.LastIndexOf(' ',text.Length-2);
  if(split<3||split>=text.Length-2)return current;
  string typed=text[(split+1)..^1];
  if(current!=null&&current.Before!=typed+text[^1])return current;
  int start=text.LastIndexOf(' ',split-1)+1;
  string w=text[start..split],right=current?.After[..^1]??typed;
  if(!EligibleNatural(w,p)||technical.Contains(w)||!Plain(right)||!Plain(typed)||Protected(p,right)||Protected(p,typed)||terms.Contains(right)||
    (w[0]>'z')!=(right[0]>'z')||words.Lookup(w)>=-1||Established(w)||DrawnOut(w)||Inflection(w)||
    memory?.Recognized(w)==true||words.Lookup(right)<5||repairs.Together(w,right)>0)return current;
  string head=start>0?text[..(start-1)]:"";
  int k=head.LastIndexOf(' ')+1;
  string prev=LowerWord(head[k..]);
  string prefix=k>0?head[..(k-1)]:"";
  string left=LowerWord(prefix[(prefix.LastIndexOf(' ')+1)..]);
  var r=repairs.Recommend(left,prev,w,right,"",head,memory,p);
  if(r.Word==null||!EligibleNatural(r.Word,p)||r.Trust<1.6||r.Margin<1.4||!r.Familiar||
     repairs.Together(r.Word,right)<12&&corpus.Agreement(r.Word,right)<14)return current;
  return new(text[start..],r.Word+" "+right+text[^1]);
 }
}
internal sealed partial class Repairs {
 // Case agreement across an adjective, and subject agreement across
 // adverbs. Use these as ranking signals so a grammatical word can stay.
 double GrammarScore(string left,string prev,string right,string word,ulong[] context){
  int value=grammar.Agreement(prev,word);
  if(right!="")value+=grammar.Agreement(word,right);
  if(left!=""&&prev.Length>2){
   if(prev is "сейчас" or "сегодня" or "вчера" or "тоже" or "уже" or "often" or "still" or "always" or "really")
    value+=Spelling.Agreement(left,word);
   if(left is "в" or "на" or "из" or "к" or "с" or "для" or "по" or "без")
    value+=grammar.Agreement(left,word);
  }
  if(prev is "these" or "those" or "many" or "several"&&word.EndsWith('s'))value+=14;
  value+=Math.Min(36,Fit(context,Hash(word)));
  return Math.Clamp(value/42.0,-.8,1.15);
 }
}

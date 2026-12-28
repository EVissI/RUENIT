using System;
using System.Collections.Generic;
using System.Linq;

internal sealed partial class Repairs {
 readonly Forest confidence;
 internal readonly record struct Recommendation(string Word,double Trust,double Margin,int Steps,bool Supported,bool Familiar);
 internal Recommendation Recommend(string left,string prev,string w,string right,string after,string history,TopicMemory memory,Profile p){
  var rows=Alternatives(left,prev,w,right,after);
  if(rows.Count==0)return default;
  double keep=human.Score(rows[0].Features),best=double.NegativeInfinity,second=keep;
  Alternative winner=null;
  var context=History(history.ToLowerInvariant());
  foreach(var row in rows.Skip(1)){
   double score=human.Score(row.Features)+p.Preference(w,row.Word)*.08+GrammarScore(left,prev,right,row.Word,context);
   if(score>best){
    second=Math.Max(second,best);
    best=score;winner=row;
   }else if(score>second)second=score;
  }
  var x=winner.Features;
  byte[] features=new byte[48];
  x.CopyTo(features,0);
  features[45]=Clip((int)Math.Floor(128+8*best));
  features[46]=Clip((int)Math.Floor(128+8*(best-second)));
  features[47]=Clip((int)Math.Floor(128+8*(best-keep)));
  double trust=confidence.Score(features);
  bool linked=x[21]+x[22]+x[23]+x[24]+x[25]>0||x[26]>=78||x[27]>=78||x[29]>=90;
  bool familiar=x[15]>=66||x[17]>=18||x[18]>=28||x[19]>=15;
  if(history!=""&&Fit(context,Hash(winner.Word))>=20)trust+=.34;
  if(memory!=null&&memory.HasRepeats&&winner.Word.Length>=4){
   var (family,id)=topics.Identity(winner.Word);
   if(memory.Exact(id)>=4||family!=0&&memory.Count(family)>=2){trust+=1.2;linked=true;}
  }
  if(x[26]<50||x[27]<50)trust-=.68;
  return new(winner.Word,trust,best-second,x[3],linked,familiar);
 }
}

public partial class Engine {
 internal Change Pending(string text,Profile p,Change hint){
  if(hint==null||!p.Hints||!p.Spell||p.Pause||p.Strength!=1||!text.EndsWith(hint.Before,StringComparison.Ordinal)||
     Protected(p,hint.Before[..^1])||Protected(p,hint.After[..^1]))return null;
  return hint;
 }
 static bool DrawnOut(string s){
  for(int i=2;i<s.Length;i++)if(s[i]==s[i-1]&&s[i]==s[i-2]&&
     (i==2||i==s.Length-1||i+1<s.Length&&s[i+1]==s[i]))return true;
  return false;
 }
 bool EligibleNatural(string word,Profile p)=>word.Length is >=3 and <=17&&Plain(word)&&
    !Protected(p,word)&&!terms.Contains(word)&&!colloquial.Contains(word)&&!fused.ContainsKey(word);
 bool Established(string word)=>words.Lookup(word)>=0||corpus.Valid(word)||corpus.WithYo(word)||corpus.English(word)||
    repairs.Attested(word)||repairs.Typical(word)>=30;
 // Deliberately modest for two familiar components. Only use a split that
 // actually occurs as a pair and does not compete with another common split.
 string SpaceBetween(string w,string prev,Profile p){
  if(w.Length<5||words.Lookup(w)>=60||corpus.Valid(w)||repairs.Attested(w))return null;
  int top=0,second=0,at=0;
  for(int k=1;k<=w.Length-2;k++){
   if(k==1&&w[0] is not ('я' or 'в' or 'к' or 'с' or 'у' or 'и' or 'a' or 'i'))continue;
   if(words.Lookup(w.AsSpan(0,k))<200||words.Lookup(w.AsSpan(k))<200)continue;
   string a=w[..k],b=w[k..];
   if(Protected(p,a)||Protected(p,b)||colloquial.Contains(a)||colloquial.Contains(b))continue;
   int together=repairs.Together(a,b);
   int freq=repairs.PairCount(a,b);
   if(together==0&&freq==0)continue;
   int fit=together+freq+Math.Min(18,Math.Max(0,corpus.Rank(a,a,a,b))/2)+
           Math.Min(18,prev==""?0:repairs.Together(prev,a)/2);
   if(k==1)fit-=23;
   if(k==1&&a=="я"&&Spelling.Agreement(a,b)>0)fit+=18;
   if(k==1&&a=="я"&&b is "буду" or "могу" or "хочу" or "знаю" or "думаю")fit+=24;
   if(w.Length==5)fit-=12;
   if(fit>top){second=top;top=fit;at=k;}else second=Math.Max(second,fit);
  }
  return top>=50&&top-second>=24?w.Insert(at," "):null;
 }
 static string LowerWord(string token){
  string s=token.Trim('«','»','(',')','"',',','.',':','?','!').ToLowerInvariant();
  return Plain(s)?s:"";
 }
 internal Change HumanPass(string text,Profile p,Change baseline,TopicMemory memory,out Change hint){
  hint=null;
  if(!p.Spell||p.Pause||p.Strength!=1||text.Length<4||!" .,?!;:".Contains(text[^1])||
      baseline!=null&&baseline.Language!="")return baseline;
  char tail=text[^1];
  int cut=text.LastIndexOf(' ',text.Length-2);
  string raw=text[(cut+1)..^1];
  if(raw.Length is <3 or >17)return baseline;
  string w=raw.ToLowerInvariant();
  if(technical.Contains(w)&&!p.Rules.ContainsKey(raw))return null;
  if(!EligibleNatural(w,p)||raw[1..]!=w[1..])return baseline;
  if(baseline!=null&&(baseline.Before!=raw+tail||!Plain(baseline.After[..^1].ToLowerInvariant())))return baseline;
  if(DrawnOut(w)||w.Length>=5&&w[0]==w[^1]&&(w[1]==w[0]||w[^2]==w[0]&&w[0]!='и'))return null;
  bool title=raw!=w;
  string original=baseline?.After[..^1].ToLowerInvariant();
  if(original==w||original!=null&&colloquial.Contains(original))return baseline;
  string head=cut>0?text[..cut]:"";
  int prevAt=head.LastIndexOf(' ')+1;
  string prev=LowerWord(head[prevAt..]);
  if(memory?.Recognized(w)==true||Inflection(w))return null;
  if(!title||prev==""){
   var split=SpaceBetween(w,prev,p);
   if(split!=null&&(original==null||w.EndsWith(original,StringComparison.Ordinal)||w.StartsWith(original,StringComparison.Ordinal)||repairs.Together(prev,original)==0))
    return new(raw+tail,Phrases.Restore(split,raw)+tail);
  }
  var infinitive=Infinitive(prev,w);
  if(infinitive!=null&&EligibleNatural(infinitive,p)){
   var changeVerb=new Change(raw+tail,Phrases.Restore(infinitive,raw)+tail);
   if(!corpus.Valid(w))return changeVerb;
   hint=changeVerb;
   return null;
  }
  if(original!=null&&!title&&w.Length>=5&&w[0]>'z'&&!corpus.Valid(w)&&original.EndsWith('л')){
   string subject=prev;
   if(prev is "вчера" or "уже" or "тоже" or "сразу" or "давно" or "просто" or "снова" or "недавно"){
    var tailWords=head[..Math.Max(0,prevAt-1)];
    subject=LowerWord(tailWords[(tailWords.LastIndexOf(' ')+1)..]);
   }
   string suffix=subject switch{"мы" or "они" or "вы"=>"и","она"=>"а","оно"=>"о",_=>""};
   string plural=original+suffix;
   if(suffix!=""&&w[^1]==suffix[0]&&EligibleNatural(plural,p)&&corpus.Valid(plural)&&
      Spelling.Distance(w,plural,2)/1024<=Spelling.Distance(w,original,2)/1024)return new(raw+tail,plural+tail);
  }
  if(Established(w)){
   if(baseline==null||repairs.Together(prev,original)>0||Spelling.Agreement(prev,original)>=26||
      model.Bonus(head,prev,original)>0||w=="дамой"&&MotionVerb(prev))return baseline;
   if(w.Length>=6&&words.Lookup(original)>Math.Max(4000,words.Lookup(w)*180L)&&
     !corpus.Valid(w)&&!repairs.Attested(w)&&repairs.Typical(w)<18&&original.Length>=w.Length)return baseline;
   if(words.Lookup(w)>=60||repairs.Typical(w)>24||repairs.Attested(w)||corpus.Valid(w)&&w.Length>=5){
    hint=baseline;return null;
   }
   return baseline;
  }
  if(title&&prev!=""&&baseline==null)return null;
  if(w.Length==3&&baseline!=null)return baseline;
  if(original!=null&&(repairs.Together(prev,original)>0||Spelling.Agreement(prev,original)>=26||
       model.Bonus(head,prev,original)>0||memory!=null&&memory.HasRepeats&&w.Length<=5))return baseline;
  string prefix=prevAt>0?head[..(prevAt-1)]:"";
  string left=LowerWord(prefix[(prefix.LastIndexOf(' ')+1)..]);

  var rec=repairs.Recommend(left,prev,w,"","",head,memory,p);
  if(rec.Word==null||!EligibleNatural(rec.Word,p))return baseline;
  if(!title&&baseline!=null&&w.Length>=5&&!rec.Supported&&original!=rec.Word&&
     (words.Lookup(original)<0||words.Lookup(original)<90&&repairs.Typical(original)<12)&&
     !corpus.Valid(original)&&!repairs.Seen(original)&&rec.Trust<.5){
   hint=baseline;return null;
  }
  if((w.StartsWith("не",StringComparison.Ordinal)||w.StartsWith("not",StringComparison.Ordinal))&&
     !rec.Word.StartsWith(w[..2],StringComparison.Ordinal)&&words.Lookup(w.AsSpan(w[0]=='н'?2:3))>=0)return baseline;
  var change=new Change(raw+tail,Phrases.Restore(rec.Word,raw)+tail);
  if(baseline!=null){
   if(original==rec.Word||title)return baseline;
   if(rec.Trust>2.6&&rec.Margin>=2&&rec.Familiar&&rec.Steps<=2&&w.Length>=5&&words.Lookup(original)<words.Lookup(rec.Word))return change;
   return baseline;
  }
  if(rec.Trust>-.6&&rec.Margin>-.8&&rec.Familiar)hint=change;
  double need=rec.Steps==3?3:w.Length<=4?2.45:rec.Steps==2?1.95:1.55;
  if(title)need+=1.3;
  if(!rec.Supported&&w[0]>'z'&&rec.Word.Length<=w.Length)need+=.5;
  if(!rec.Supported&&w.Length>=5&&w[0]>'z'&&rec.Word.Length<=w.Length&&
     rec.Word[^2..]==w[^2..]&&rec.Word.Length>=5)need+=1.1;
  if(!rec.Supported&&w.Length>=6&&rec.Steps>=2&&rec.Word.Length<=w.Length)need+=.55;
  if(rec.Supported)need-=.65;
  if(w.Length==3&&!rec.Supported||!rec.Familiar&&!rec.Supported||rec.Trust<need||rec.Margin<1.35)return null;
  return change;
 }
}

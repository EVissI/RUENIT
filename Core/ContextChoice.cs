using System;
using System.Linq;


public partial class Engine {

 // Use article agreement only with ordinary lower-case dictionary words.
 // Acronyms, digit strings and ambiguous vowel sounds require an explicit choice.
 string Article(string word,string right){
  if(word is not ("a" or "an")||right.Length<3||right[0]>'z'||words.Lookup(right)<120||!Plain(right))return null;
  bool starts(string prefix)=>right.StartsWith(prefix,StringComparison.Ordinal);
  if(starts("eu")||starts("one")||starts("once")||starts("uni")||starts("use")||starts("usual")||
     starts("ur")||starts("ut")||starts("ub")||starts("uk")||starts("uw")||starts("herb")||starts("historic"))return null;
  bool vowel="aeio".Contains(right[0])||starts("un")||starts("up")||starts("ug")||starts("ul")||
      starts("hour")||starts("honest")||starts("honor")||starts("honour")||starts("heir");
  if(right[0]=='u'&&!vowel)return null;
  string target=vowel?"an":"a";
  return word==target||repairs.Together(word,right)>0||repairs.Together(target,right)==0?null:target;
 }
 // Only re-inflect a shared Russian stem if the original case is incompatible
 // and just one alternative has both syntactic and lexical support.
 string Agree(string prev,string w,string right){
  if(w.Length is <5 or >17||w[0]<='z'||prev.Length==0||!corpus.Valid(w)||corpus.Agreement(prev,w)>=0||
     repairs.Together(prev,w)>0||repairs.Together(w,right)>0)return null;
  int original=corpus.Agreement(w,right);string winner=null;
  foreach(var row in repairs.Alternatives("",prev,w,right,"")){
   var v=row.Word;
   int stem=Math.Max(w.Length,v.Length)-2;
   if(v==w||row.Features[3]!=1||Math.Min(w.Length,v.Length)<stem||!v.AsSpan(0,stem).SequenceEqual(w.AsSpan(0,stem))||
      !corpus.Valid(v)||corpus.Agreement(prev,v)<12||corpus.Agreement(v,right)<original||
      (repairs.Together(prev,v)<12&&repairs.Together(v,right)<12))continue;
   if(winner!=null)return null;
   winner=v;
  }
  return winner;
 }
 // A right neighbour can disambiguate a grammatical word. Only change the
 // suffix that is still tracked and undo the whole operation with one F8.
 Change DelayedForm(string text,Profile p,Scene state,Change current){
  if(text.Length<7||text[^1] is not (' ' or '.' or ',' or '!' or '?' or ';' or ':'))return null;
  var parts=text[..^1].Split(' ');
  if(parts.Length<2)return null;
  var v=parts[^2];var word=parts[^1];
  if(v.Length<1||word.Length<2||Protected(p,v)||Protected(p,word)||p.Rules.ContainsKey(v)||parts.Length>=3&&Protected(p,parts[^3])||
     !Plain(v)||!Plain(word)||current!=null&&current.Before!=word+text[^1])return null;
  var right=current?.After[..^1]??word;
  if(!Plain(right)||Protected(p,right))return null;
  if(state.Caution==0&&Article(v,right) is string article&&!Protected(p,article))
   return new Change(v+" "+word+text[^1],article+" "+right+text[^1]);
  if(parts.Length<3)return null;
  string prev=parts[^3].ToLowerInvariant(),better=null;
  if(!Plain(prev)||Scene.Symbol(parts[^3]))return null;
  if(v=="too"&&prev is "want" or "wants" or "wanted" or "need" or "needs" or "needed" or "hope" or "hoped" or "trying" or "going" or "plan" or "planning" &&
     right is "buy" or "do" or "be" or "go" or "make" or "say" or "see" or "leave" or "write" or "read" or "know" or "find" or "have" or "try" or "use" or "play" or "get" or "take" or "meet" or "learn" or "work" or "come" or "send" or "help" or "check")better="to";
  if(v.EndsWith('т')&&v.Length>=4&&Infinitive(prev,v) is string inf&&
     (repairs.Together(inf,right)>0||corpus.Agreement(inf,right)>=14||
      right is "машину" or "книгу" or "хлеб" or "молоко" or "квартиру" or "билет" or "ошибку" or "письмо" or "договор" or "документы"))better=inf;
  if(v.EndsWith('л')&&v.Length>=4&&text.Length>v.Length+word.Length+2){
   string subject=prev;
   if(parts.Length>=4&&prev is "вчера" or "сегодня" or "уже" or "давно" or "тоже" or "снова" or "только" or "недавно" or "сразу" or "потом"){
    subject=parts[^4].ToLowerInvariant();
    if(Protected(p,subject))return null;
   }
   if((subject is "мы" or "вы" or "они")&&corpus.Valid(v+"и")&&
      (repairs.Together(v,right)>0||repairs.Together(v+"и",right)>0||
       v is "купил" or "отправил" or "написал" or "прочитал" or "получил" or "потерял" or "открыл" or "закончил" or "посмотрел" or "проверил" or "сделал")&&
      right is not ("и" or "или" or "бы" or "ли" or "же"))better=v+"и";
  }
  if(better==null&&state.Caution==0&&!KeepToken(v)&&!KeepToken(right))better=Agree(prev,v,right);
  if(better==null||Protected(p,better)||state.Caution>=2)return null;
  return new Change(v+" "+word+text[^1],better+" "+right+text[^1]);
 }

 internal static bool KeepToken(string raw){
  string w=raw.ToLowerInvariant();
  return Scene.Symbol(raw)||Scene.Slang(w)||Scene.IsGame(w)||Scene.Coding(w)||
    raw.Length>2&&DrawnOut(w)&&!w.EndsWith("ing",StringComparison.Ordinal);
 }
 // Final arbitration. A protected literal cannot be recovered as a suggestion
 // after it was rejected here. Explicit user rules and permissions take priority.
 internal Change Choose(string text,Profile p,Scene s,TopicMemory memory,Change proposal,ref Change hint,out bool literal){
  literal=false;
  if(text.Length<2||!" .,?!;:".Contains(text[^1]))return proposal;
  char tail=text[^1];
  int cut=text.LastIndexOf(' ',text.Length-2)+1;
  string raw=text[cut..^1];
  if(raw==""||p.Rules.ContainsKey(raw))return proposal;
  string w=raw.ToLowerInvariant();
  string head=cut>0?text[..(cut-1)]:"";
  int pos=head.LastIndexOf(' ')+1;
  string prev=LowerWord(head[pos..]);
  bool camel=Scene.Symbol(raw);
  bool technicalMode=prev is "git" or "npm" or "pip" or "def" or "class" or "var" or "const" or "function" or "void" or "let" or "import" or "using";
  bool contextual=technicalMode||Scene.IsGame(prev)||Scene.Symbol(prev);
  if(proposal!=null&&proposal.Language!=""&&cut==0&&!raw.Contains(' ')&&
     (!contextual||IsStrongWord(proposal.After[..^1])))return proposal;
  if(s.Literal){literal=true;hint=null;return null;}
  if(proposal!=null&&proposal.Language!=""&&!contextual)return proposal;
  if(proposal!=null&&proposal.After.Length>1&&p.Personal.Any(x=>x.Equals(proposal.After[..^1],StringComparison.OrdinalIgnoreCase)))return proposal;
  bool shield=camel||Scene.Slang(w)||Scene.Coding(w)||Scene.IsGame(w)||technical.Contains(w)||
   w.Length>=3&&DrawnOut(w)&&w.Distinct().Count()<=3||
   contextual&&raw.Length>=2&&raw.All(char.IsUpper)&&raw.Length<=4&&words.Lookup(w)<0||
   technicalMode;
  if(proposal!=null&&proposal.Before.Length>2&&proposal.Before[..^1].Contains(' ')&&proposal.Language==""){
   var before=proposal.Before[..^1].Split(' ');var after=proposal.After[..^1].Split(' ');
   bool joined=before.Length==2&&after.Length==1&&before[0]+before[1]==after[0]&&words.Lookup(after[0])>=100;
   for(int i=0;i<before.Length;i++){
    if(i<after.Length&&before[i]==after[i])continue;
    if(Protected(p,before[i])||!joined&&KeepToken(before[i]))shield=true;
   }
  }
  if(shield){
   literal=true;hint=null;return null;
  }
  if(proposal?.Language.Length>0){
   if(contextual&&raw.Length<=4&&raw.Any(char.IsUpper)){literal=true;hint=null;return null;}
   return proposal;
  }
  if(Protected(p,raw)){literal=true;hint=null;return null;}
  if(proposal!=null&&proposal.Before==raw+tail&&proposal.After.Length>1&&proposal.After[..^1].Contains(' ')&&
     Plain(raw)&&EligibleNatural(w,p)&&!Established(w)&&!fused.ContainsKey(w)){
   var priorText=pos>0?head[..(pos-1)]:"";
   var alt=repairs.Select(LowerWord(priorText[(priorText.LastIndexOf(' ')+1)..]),prev,w,"","",null,p);
   if(alt.Word!=null&&alt.Score>2.2&&alt.Margin>1.8&&alt.DoubleGap&&EligibleNatural(alt.Word,p)&&!technical.Contains(alt.Word))
    return new Change(raw+tail,alt.Word+tail);
  }
  var revised=DelayedForm(text,p,s,proposal);
  if(revised!=null)return revised;
  if(proposal!=null&&(proposal.Before!=raw+tail||proposal.After.Length<=1||
     !Plain(proposal.After[..^1].ToLowerInvariant())))return proposal;
  if(!Plain(w)||w.Length is <3 or >17||!EligibleNatural(w,p))return proposal;
  string candidate=proposal?.After[..^1].ToLowerInvariant();
  if(candidate==w||candidate!=null&&candidate==Infinitive(prev,w))return proposal;
  if(proposal!=null&&p.Rules.TryGetValue(candidate,out var rule)&&rule=="")return null;
  if(memory!=null&&candidate!=null&&w.Length<=5){
   var (family,id)=TopicId(candidate,p);
   if(family>0&&(memory.Count(family)>=2||repairs.topics.Support(memory,family,memory.Exact(id))>=6)||id>0&&memory.Exact(id)>=4)return proposal;
  }
  string prior=pos>0?head[..(pos-1)]:"";
  string left=LowerWord(prior[(prior.LastIndexOf(' ')+1)..]);
  if(memory?.Recognized(w)==true||Inflection(w)||DrawnOut(w))return proposal;
  bool known=Established(w);
  if(known&&proposal==null&&(raw!=w||words.Lookup(w)>120||repairs.Together(prev,w)>0||w.Length<4))return null;
  if(raw!=w&&(cut!=0||raw[1..]!=w[1..])){
   if(proposal!=null&&raw[1..]==w[1..]&&w.Length>=4&&cut>0&&prev!=""&&
      words.Lookup(w)<0&&repairs.Together(prev,candidate)==0&&words.Lookup(candidate)<350){
    hint=proposal;return null;
   }
   if(proposal!=null&&words.Lookup(w)<0&&repairs.Together(prev,candidate)==0&&
      !(words.Lookup(candidate)>100&&w[0]==candidate[0]&&Spelling.Distance(w,candidate,1)/1024==1)){
    hint=proposal;return null;
   }
   return proposal;
  }
  return ResolveWord(text,p,s,proposal,ref hint,left,prev,w,raw,known);
 }
}

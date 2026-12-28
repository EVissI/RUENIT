using System;
using System.Collections.Generic;
using System.Linq;

internal sealed class Spelling {
 readonly Lexicon lex;
 readonly Phrases model;
 readonly Dictionary<string,HashSet<string>> pairs=new();
 static readonly (int X,int Y)[] keys=Keyboard();
 static (int,int)[] Keyboard(){
  var map=new (int,int)[1106];
  foreach(string layout in new[]{Engine.En,Engine.Ru})
   for(int i=0;i<layout.Length;i++)
    map[layout[i]]=i<12?(4*i,0):i<23?(4*(i-12)+1,1):i<32?(4*(i-23)+3,2):(-4,0);
  return map;
 }
 internal static bool Near(char a,char b){
  var x=keys[a];var y=keys[b];
  return Math.Abs(x.Y-y.Y)<=1&&Math.Abs(x.X-y.X)<=4;
 }
 static int Signature(ReadOnlySpan<byte> s,int omit){
  int h=0;
  for(int i=0;i<Math.Min(6,s.Length);i++)if(i!=omit)h=(h*67+s[i])&65535;
  return h;
 }
 static int Gram(ReadOnlySpan<byte> w,int i){
  int a=i<2?0:w[i-2], b=i==0?0:i>w.Length?255:w[i-1], c=i>=w.Length?255:w[i];
  return 65536+((a*3721+b*61+c)&65535);
 }
 readonly Language corpus;
 readonly Repairs repairs;
 public Spelling(Repairs repairs,Language corpus,Lexicon words,IEnumerable<string> phrases,Phrases model){
  this.repairs=repairs;
  this.corpus=corpus;
  this.model=model;
  lex=words;
  foreach(string line in phrases){
   string[] p=line.Split(' ',StringSplitOptions.RemoveEmptyEntries);
   if(p.Length<2)continue;
   pairs[p[0]]=new(p.Skip(1));
  }
 }
 static int Gap(ReadOnlySpan<char> s,int i)=>i>0&&s[i]==s[i-1]?42:100;
 internal static int Agreement(string previous,string word){
  bool Ends(string ending)=>word.EndsWith(ending,StringComparison.Ordinal);
  return previous switch {
   "хочу" or "могу" or "буду" or "нужно" or "можно" or "надо" or "должен" or "будем" when Ends("ть")||Ends("ться")=>46,
   "я" when Ends("аю")||Ends("яю")||Ends("юсь")=>28,
   "ты" when Ends("ешь")||Ends("ишь")||Ends("ешься")=>32,
   "он" or "она" or "оно" when Ends("ет")||Ends("ит")||Ends("ется")=>28,
   "они" when Ends("ют")||Ends("ят")||Ends("ут")||Ends("ат")=>28,
   "мы" when Ends("ем")||Ends("им")=>26,
   "вы" when Ends("ете")||Ends("ите")=>55,
   "в" or "на" when Ends("ом")||Ends("ем")||Ends("ой")||Ends("ах")||Ends("ях")=>20,
   "am" or "are" or "was" or "were" or "is" when Ends("ing")=>26,
   "has" or "have" or "had" when Ends("ed")=>22,
   "these" or "those" or "many" when Ends("s")=>18,
   _=>0
  };
 }
 // Banded optimal string alignment. Each cell tracks edit count and cost.
 // A shorter path wins before keyboard and repetition weights break ties.
 internal static int Distance(string a,ReadOnlySpan<char> b,int limit){
  const int unit=1024, inf=20000;
  Span<int> rows=stackalloc int[3*33];
  rows.Fill(inf);
  if(a.Length>32||b.Length>32||Math.Abs(a.Length-b.Length)>limit)return inf;
  for(int j=0;j<=Math.Min(limit,b.Length);j++)rows[j]=j==0?0:rows[j-1]+unit+Gap(b,j-1);
  for(int i=1;i<=a.Length;i++){
   int cur=i%3*33,prev=(i+2)%3*33,older=(i+1)%3*33;
   int lo=Math.Max(1,i-limit),hi=Math.Min(b.Length,i+limit);
   rows[cur+lo-1]=i<=limit?rows[prev]+unit+Gap(a,i-1):inf;
   if(hi<b.Length)rows[cur+hi+1]=inf;
   int best=rows[cur+lo-1];
   for(int j=lo;j<=hi;j++){
    int cost=rows[prev+j-1];
    if(a[i-1]!=b[j-1]){
     bool vowel=(a[i-1],b[j-1]) is ('а','о') or ('о','а') or ('е','и') or ('и','е') or ('е','ё') or ('ё','е');
     cost+=unit+(Near(a[i-1],b[j-1])?72:vowel?80:106);
     if(i>1&&j>1&&a[i-1]==b[j-2]&&a[i-2]==b[j-1])
      cost=Math.Min(cost,rows[older+j-2]+unit+48);
    }
    cost=Math.Min(cost,Math.Min(rows[prev+j]+unit+Gap(a,i-1),rows[cur+j-1]+unit+Gap(b,j-1)));
    rows[cur+j]=cost;best=Math.Min(best,cost);
   }
   if(best/unit>limit)return inf;
  }
  return rows[a.Length%3*33+b.Length];
 }
 // A deletion preserves the ordered subsequence. Use the existing first
 // letter bucket, so two holes near the prefix cannot hide the candidate.
 static bool Subsequence(ReadOnlySpan<byte> input,ReadOnlySpan<byte> word){
  int i=0;
  foreach(byte c in word){
   if(input[i]==c&&++i==input.Length)return true;
  }
  return false;
 }
 static string Gaps(Lexicon.Index index,ReadOnlySpan<byte> input,ulong letters){
  int n=input.Length;
  int best=-1000,next=-1000,id=-1;
  foreach(int k in index.Candidates(Gram(input,0))){
   if((index.Mask(k)&letters)!=letters)continue;
   var w=index.Word(k);
   if(w.Length!=n+2||w[0]!=input[0]||w[^1]!=input[^1]||index.Prior(k)<0)continue;
   if(!Subsequence(input[1..^1],w[1..^1]))continue;
   int value=index.Prior(k)+(w[^2]==input[^2]?16:0);
   if(value>best){next=best;best=value;id=k;}
   else if(k!=id)next=Math.Max(value,next);
  }
  if(best<16||best-next<10)return null;
  var winner=index.Word(id);
  Span<char> decoded=stackalloc char[winner.Length];
  for(int j=0;j<winner.Length;j++)decoded[j]=Lexicon.Decode(winner[j]);
  return decoded.ToString();
 }
 public string Guess(string w,string context,bool capital,bool shouting,Profile profile){
  string previous=context[(context.LastIndexOf(' ')+1)..];
  // A change of alphabet ends grammatical agreement across languages.
  if(previous.Length!=0&&(previous[0]>'z')!=(w[0]>'z'))context=previous="";
  string history=context;
  if(context.Length>previous.Length)context=context[(context.LastIndexOf(' ',context.Length-previous.Length-2)+1)..];
  string subject=previous is "сейчас" or "уже" or "часто" or "всегда" or "не" or "тоже" or "иногда" or "обычно"
   &&context.Length>previous.Length?context[..context.IndexOf(' ')]:previous;
  int mode=profile.Strength;
  foreach(string personal in profile.Personal){
   string term=personal.ToLowerInvariant();
   if(term.Length>=4&&term.Length<=32&&Math.Abs(w.Length-term.Length)<=1&&term[0]==w[0]&&
      (term[0]>'z')==(w[0]>'z')&&term.All(c=>Lexicon.Code(c)!=255&&c!=' ')&&Distance(w,term,1)<=1024+72)
     return personal;
  }
  if(mode<=1&&capital&&context.Length>0&&w.Length>=4)return w;
  bool ambiguous=false;
  string fix=mode>0&&!capital&&!shouting&&(previous.Length>0||w.Length<=5)?repairs.Find(w,history,previous,out ambiguous,out _,profile):null;
  bool useContext=previous.Length!=0&&(pairs.ContainsKey(previous)||subject is "хочу" or "могу" or "буду" or "надо" or "нужно" or "вы" or "ты" or "он" or "она" or "они" or "мы");
  if(fix!=null&&!useContext&&(w.Length<7||fix.Length>=w.Length))return fix;
  bool cautious=mode==1&&!capital&&!shouting&&previous.Length!=0;
  using var index=lex.Open();
  int n=w.Length,limit=n>=9?3:n>=6?2:1;
  Span<byte> codes=stackalloc byte[n];
  ulong letters=0;
  for(int j=0;j<n;j++){codes[j]=Lexicon.Code(w[j]);letters|=1UL<<codes[j];}
  string longer=n>=7&&n<=30&&mode>0&&!capital&&!shouting?Gaps(index,codes,letters):null;
  if(fix!=null&&!useContext&&longer==null)return fix;
  Span<char> buffer=stackalloc char[32];
  pairs.TryGetValue(previous,out var likely);
  string hit=w;
  int first=int.MaxValue,second=int.MaxValue,edits=0,weight=0,prior=0;
  bool contextual=false;
  var seen=new HashSet<int>();
  // Radius-one symmetric deletes give a small first pass. The trigram
  // fallback covers edits spanning both ends and multiple substitutions.
  int cuts=Math.Min(6,n);
  for(int i=-cuts-1;i<n+2;i++){
   if(i==0&&edits==1&&weight<=100&&n!=6&&previous=="" )break;
   int g=i<0?Signature(codes,i+cuts):Gram(codes,i);
   foreach(int id in index.Candidates(g)){
    ulong mask=index.Mask(id);
    if(System.Numerics.BitOperations.PopCount(mask&~letters)>limit||
       System.Numerics.BitOperations.PopCount(letters&~mask)>limit)continue;
    var encoded=index.Word(id);
    if((encoded[0]>26)!=(codes[0]>26)||Math.Abs(n-encoded.Length)>limit||!seen.Add(id))continue;
    var decoded=buffer[..encoded.Length];
    for(int j=0;j<encoded.Length;j++)decoded[j]=Lexicon.Decode(encoded[j]);
    int d=Distance(w,decoded,limit),count=d/1024,cost=d%1024;
    if(count>limit||count==0)continue;
    string word=new(decoded);
    int basePrior=index.Prior(id);
    int bonus=Math.Max(model.Bonus(context,previous,word),likely?.Contains(word)==true?65:0);
    int support=corpus.Rank(context,previous,subject,word);
    if(support>0)bonus=Math.Max(bonus,support);
    bool pair=bonus>=32;
    int score=cost+count*32-basePrior-Math.Min(0,support)-Math.Max(bonus,Math.Max(Agreement(subject,word),Agreement(previous,word)));
    if(mode>=2&&count==2&&cost==160&&word.Length==n&&basePrior>12)score-=32;
    if(n>word.Length&&count>1&&cost==42*count)score-=14;
    if(n>word.Length&&count==1&&cost==100)score-=4;
    if(n<word.Length&&count==1&&cost==100)score-=n>=5&&w[0]==word[0]&&w[^1]==word[^1]?21:12;
    if(n>=7&&word.Length==n+1&&count==2&&cost is 90 or 148&&word[0]==w[0]&&word[^1]==w[^1]&&(letters&~mask)==0)score-=43;
    if(n>=6&&word.Length==n+2&&count==2&&word[0]==w[0]&&word[^1]==w[^1])score-=34;
    if(score<first){
     second=first;first=score;hit=word;edits=count;weight=cost;prior=basePrior;contextual=pair;
    }else second=Math.Min(second,score);
   }
  }
  if(ambiguous&&mode==1&&!(weight==42&&hit.Length==n+1&&prior>30||weight==48&&prior>=20&&w[0]==hit[0]&&w[^1]==hit[^1]))return w;
  if(longer!=null&&!contextual){
   if(hit==w||hit==longer||edits>=2&&weight>110)return longer;
   if(hit!=longer&&(prior<15&&second-first<20||hit.Length<n||hit[^1]!=w[^1]||hit[0]!=w[0]))return w;
  }
  if(mode>0&&!capital&&edits==2&&weight<=150&&hit.Length==n+1&&n>=7&&second-first>=17&&prior>=0)return hit;
  if(fix!=null&&!contextual&&Agreement(subject,hit)==0)return fix;
  if(mode>0&&!capital&&edits==2&&hit.Length==n+2&&n>=6&&second-first>=17&&prior>=0)return hit;
  if(cautious&&!contextual&&Agreement(subject,hit)==0){
   if(edits==2&&weight<=150&&n>=7&&second-first>=25&&hit.Length>=n)return hit;
   if(edits==1&&weight==100&&hit.Length==n+1&&n>=5&&prior>15&&second-first>23)return hit;
   if(edits!=1||weight>55||prior<25||n<5)return w;
  }
  if(mode>0&&!capital&&!shouting&&(hit==w||edits>1&&!contextual)){
   var recovery=corpus.Recover(w);
   if(recovery!=w)return recovery;
  }
  if(mode>0&&!capital&&!shouting&&n>=4&&hit.Length==n+1&&edits==1&&weight==100&&hit[0]==w[0]&&hit[^1]==w[^1]&&
     prior>=0&&second-first>=2&&second-first<14){
   var alternative=repairs.Find(w,context,previous);
   if(alternative==hit&&n>=5)return hit;
  }
  if(hit==w)return w;
  // A low-frequency short stem is weak evidence for deleting a typed
  // letter. In particular a missing ending can resemble a substitution.
  if(mode==1&&!contextual&&!capital&&!shouting&&n<=6&&edits==1&&weight>=72){
   if(hit.Length<n&&prior<10&&second-first<26)return w;
  }
  if(mode==1&&!contextual&&edits>1&&n>=7&&hit.Length<n&&weight>=140&&prior<12)return w;
  int margin=second-first;
  // In running prose an unfamiliar capitalized token may be a name.
  if(capital&&!shouting&&(edits>1||context.Length>0&&weight>55)&&!contextual)return w;
  if(mode==0&&(edits>2||edits==2&&(weight>125||n<7)||margin<25))return w;
  if(!contextual){
   if(n==3&&(weight!=48||prior<(mode>=2?32:42)))return w;
   if(n==4&&weight>55&&prior<(mode>=2?22:32))return w;
   if(shouting&&n<=4)return w;
   if(capital&&n<=5&&prior<28&&weight>55)return w;
   if(mode<3&&edits>1&&(n<edits*3+1&&weight>edits*75||weight>edits*94))return w;
  }
  if(weight==48&&edits==1&&prior>=36&&margin>=3&&mode>0)return hit;
  int need=edits>1?18:n<=4?14:weight<=55?5:14;
  // Relax the threshold only with evidence from a phrase or a long token.
  int discount=mode<2?0:contextual?8:edits>1&&n>=8?3:weight<=55?1:0;
  return margin>=Math.Max(3,need-discount)?hit:w;
 }
}

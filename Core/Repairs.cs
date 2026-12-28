using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

// Independent dialogue counts. The table stores a fingerprint and a log count.
internal sealed partial class Repairs {
 readonly byte[] table;
 readonly Language grammar;
 readonly Lexicon lex;
 public Repairs(string dir,Language grammar,Lexicon lex){
  this.grammar=grammar;this.lex=lex;
  BuildFilter();
  LoadStyles(dir);
  LoadUnion(dir);
  using(var index=lex.Open())near=new NearIndex(Path.Combine(dir,"near.bin"),index.Size);
  confusions=File.ReadAllBytes(Path.Combine(dir,"errors.bin"));
  if(confusions.Length!=4096)throw new InvalidDataException("errors.bin");
  topics=new TopicMap(dir,lex);
  pairs=Load(dir,"pairs.bin");
  window=Load(dir,"window.bin");
  table=Load(dir,"dialogue.bin");
#if TRAIN
  policy=null;
  forest=human=confidence=null;
#else
  policy=new Forest(Path.Combine(dir,"policy.bin"),PolicyWidth);
  confidence=new Forest(Path.Combine(dir,"confidence.bin"),48);
  human=new Forest(Path.Combine(dir,"natural.bin"),HumanWidth);
  forest=new Forest(Path.Combine(dir,"boost.bin"));
#endif
 }
 static ulong Hash(ReadOnlySpan<char> s,ulong h=14695981039346656037UL){
  foreach(char c in s)h=unchecked((h^c)*1099511628211UL);
  return h;
 }
 int Count(ulong h)=>Read(table,h);
 public string MissingInReserve(string word,int frequency){
  if(word.Length<5||word.Length>24||Attested(word)||grammar.Valid(word)||grammar.WithYo(word))return null;
  string alphabet=word[0]>'z'?Engine.Ru:Engine.En;
  using var index=lex.Open();
  Span<char> tmp=stackalloc char[word.Length+1];
  string found=null;
  for(int i=1;i<word.Length;i++){
   word.AsSpan(0,i).CopyTo(tmp);
   word.AsSpan(i).CopyTo(tmp[(i+1)..]);
   foreach(char c in alphabet){
    if(!char.IsLetter(c))continue;
    tmp[i]=c;
    if(index.Lookup(tmp)<Math.Max(5000,frequency*150)||Count(Hash(tmp))<(frequency>0?60:35))continue;
    if(found!=null&&!tmp.SequenceEqual(found))return null;
    found??=tmp.ToString();
   }
  }
  return found;
 }
 public bool Seen(string word)=>Count(Hash(word))>=10;
 public int PairCount(string a,string b)=>Count(Hash(b,Hash(" ",Hash(a))));
 // A second word can resolve a missing letter or a transposition.
 public string Right(string word,string before,string right,int frequency){
  int n=word.Length;
  if(n>14||word.Any(c=>Lexicon.Code(c)==255))return null;
  string alphabet=word[0]>'z'?Engine.Ru:Engine.En;
  string best=null;
  int top=0,runner=0;
  ulong prefix=Hash(" ",Hash(before));
  void Consider(ReadOnlySpan<char> option){
   int pair=Count(Hash(right,Hash(" ",Hash(option))));
   if(pair==0)return;
   int prior=Count(Hash(option));
   int score=pair+(before.Length==0?0:Count(Hash(option,prefix)))+Math.Min(prior,80)/4;
   if(option.SequenceEqual(best))return;
   if(score>top){runner=top;top=score;best=option.ToString();}
   else runner=Math.Max(runner,score);
  }
  var s=word.AsSpan();Span<char> buf=stackalloc char[16];
  for(int i=1;i<n;i++){
   s[..i].CopyTo(buf);s[i..].CopyTo(buf[(i+1)..]);
   foreach(char c in alphabet)if(char.IsLetter(c)){buf[i]=c;Consider(buf[..(n+1)]);}
   s.CopyTo(buf);buf[i]=s[i-1];buf[i-1]=s[i];Consider(buf[..n]);
   s.CopyTo(buf);
   foreach(char c in alphabet)if(char.IsLetter(c)&&c!=s[i]&&Spelling.Near(s[i],c)){buf[i]=c;Consider(buf[..n]);}
  }
  if(best==null||top-runner<15||top<(frequency>=0?70: n<=3?48:32)||lex.Lookup(best)<200)return null;
  return best;
 }
 public bool Attested(string w)=>w.Length>=5&&Count(Hash(w))>=16;
 static bool Horizontal(char a,char b,string alphabet){
  int i=alphabet.IndexOf(a),j=alphabet.IndexOf(b);
  return Math.Abs(i-j)==1&&Math.Max(i,j) is not (12 or 23 or 32);
 }
 // Search the keyboard neighbourhood before falling back to edit distance.
 public string Find(string input,string context,string previous)=>Find(input,context,previous,out _);
 public string Find(string input,string context,string previous,out bool ambiguous)=>Find(input,context,previous,out ambiguous,out _,null);
 public string Find(string input,string context,string previous,out bool ambiguous,out string hint,Profile profile,bool light=false){
  hint=null;
  ambiguous=false;
  int n=input.Length;
  if(n<3||n>30)return null;
  var alphabet=input[0]>'z'?Engine.Ru:Engine.En;
  foreach(char c in input)if(!alphabet.Contains(c))return null;
  string best=null;
  int top=-1000,second=-1000,insertion=-1000;
  var history=History(context);
  ulong prefix=Hash(" ",Hash(previous));
  using var index=lex.Open();
  void Offer(Lexicon.Index idx,ReadOnlySpan<char> option,int evidence){
   if(option.SequenceEqual(input))return;
   int count=Count(Hash(option));
   int freq=idx.Lookup(option);
   if(freq<=0&&count==0&&!grammar.Valid(option))return;
   int prior=Math.Max(count>0?24+count/2:0,freq>0?Math.Min(57,(int)(Math.Log2(freq)*3)):0);
   int score=evidence+prior+(option.Length>n?7:0)+(profile?.Preference(input,option)??0);
   if(previous.Length!=0){
    ulong key=Hash(option);
    int pair=Count(Hash(option,prefix));
    score+=Fit(history,key)+Evidence(key)/4+grammar.Agreement(previous,option);
    if(Common(key)==0&&Weight(key)==0&&n<=6)score-=12;
    if(option.Length==n+1&&option[0]==input[0]&&option[^1]==input[^1]&&n>=4)score+=6;
    if(freq<0&&count==0&&n<=6)score-=14;
    if(n>=4&&option.Length>=n&&option[^1]==input[^1])score+=5;
    if(pair>=20)score+=6+pair/6;
    else if(pair>0)score+=4;
    if(option.Length>n&&option[0]==input[0]&&option[^1]==input[^1])score+=11;
    if(evidence==62)score+=10;
    if(evidence==72)score+=11;
    if(evidence==58)score+=7;
    if(n>=5&&option.Length==n+1&&evidence==47)score+=9;
    if(n<=5&&option.Length==n+1&&evidence==21&&Common(key)>70)score+=9;
    if(evidence==53&&n>=5&&freq>0)score+=4;
    if(n<=5&&option.Length==n+1&&evidence>=41&&evidence<=47)score+=5;
    if(n>=4&&option.Length<n&&evidence!=72)score-=9;
    if(option.Length>n&&evidence>=41&&evidence<=47)score+=5;
    if(n<=4&&option.Length>n&&Weight(key)>=55)score+=7;
    if(n>=5&&option.Length>=n&&option[^2]==input[^2]&&option[^1]==input[^1])score+=4;
    if(count>=55)score+=Math.Min(16,(count-45)/4);
    if(score>=top-76)score+=grammar.Rank(context,previous,previous,option.ToString())/2;
   }
   if(option.Length>n&&evidence==47)insertion=Math.Max(insertion,score);
   if(option.SequenceEqual(best)){top=Math.Max(top,score);return;}
   if(score>top){second=top;top=score;best=option.ToString();}
   else second=Math.Max(second,score);
  }
  var s=input.AsSpan();
  Span<char> t=stackalloc char[32];
  for(int i=1;i<n;i++){
   s.CopyTo(t);
   if(s[i-1]!=s[i]){
    t[i-1]=s[i];t[i]=s[i-1];Offer(index,t[..n],i==1&&n>5?30:62);
    s.CopyTo(t);
   }
   s[(i+1)..].CopyTo(t[i..]);
   if(s[i-1]==s[i])Offer(index,t[..(n-1)],72);
   else if(i+1<n&&Horizontal(s[i],s[i+1],alphabet))Offer(index,t[..(n-1)],58);
   else if(i+1<n&&Spelling.Near(s[i],s[i+1]))Offer(index,t[..(n-1)],24);
   s[..i].CopyTo(t);
   s[i..].CopyTo(t[(i+1)..]);
   foreach(char c in alphabet){
    if(!char.IsLetter(c))continue;
    t[i]=c;Offer(index,t[..(n+1)],47);
   }
   s.CopyTo(t);
   foreach(char c in alphabet){
    if(c==s[i]||!char.IsLetter(c)||!Spelling.Near(s[i],c))continue;
    t[i]=c;
    bool horizontal=Horizontal(s[i],c,alphabet);
    Offer(index,t[..n],i==n-1?(previous.Length>0&&horizontal?47:10):horizontal?53:24);
    if(light||!horizontal&&n<7)continue;
    s[(i+1)..].CopyTo(t[(i+2)..]);
    foreach(char missing in alphabet){
     if(!char.IsLetter(missing))continue;
     t[i+1]=missing;Offer(index,t[..(n+1)],previous.Length==0?(horizontal?36:20):(horizontal?43:19));
     if(n>=7){
      t[i]=missing;t[i+1]=c;
      Offer(index,t[..(n+1)],20);
      t[i]=c;
     }
    }
    s[(i+1)..].CopyTo(t[(i+1)..]);
   }
  }
  if(previous.Length!=0&&n>=3){
   // First and last letters can also be dropped or mistyped.
   s.CopyTo(t[1..]);
   foreach(char c in alphabet)if(char.IsLetter(c)){t[0]=c;Offer(index,t[..(n+1)],41);}
   s.CopyTo(t);
   foreach(char c in alphabet)if(char.IsLetter(c)){t[n]=c;Offer(index,t[..(n+1)],41);}
   if(Horizontal(s[0],s[1],alphabet))Offer(index,s[1..],53);
   foreach(char c in alphabet)if(char.IsLetter(c)&&Horizontal(s[0],c,alphabet)){
    t[0]=c;Offer(index,t[..n],50);
   }
   if(!light&&n>=3&&n<=17&&top<152){
    // One missing letter and a separate neighbouring key.
    for(int gap=0;gap<=n;gap++){
     s[..gap].CopyTo(t);s[gap..].CopyTo(t[(gap+1)..]);
     for(int pos=0;pos<n;pos++){
      if(pos==gap-1)continue;
      int slot=pos<gap?pos:pos+1;
      foreach(char c in alphabet){
       if(!char.IsLetter(c)||!Horizontal(s[pos],c,alphabet))continue;
       t[slot]=c;
       foreach(char missing in alphabet){
        if(!char.IsLetter(missing))continue;
        t[gap]=missing;
        if(index.Lookup(t[..(n+1)])>0)Offer(index,t[..(n+1)],n<=4?21:34);
       }
       t[slot]=s[pos];
      }
     }
    }
   }
  }
  if(best==null)return null;
  if(top>=58&&top-second>=3)hint=best;
  int need=(n<=4?79:n==5?63:n>=8?36:46)+(context.Length==0?10:0);
  bool expanded=best.Length==n+1;
  if(n<=5&&context.Length==0){
   ambiguous=n<=4&&insertion>=71&&top-insertion<24&&top-second<24;
   if(ambiguous)return null;
   if(top-second>=(n<=4?17:13)&&top>=(expanded?76:n<=4?84:72))return best;
   return null;
  }
  if(expanded&&n>=3&&top>=need-(n<=5?8:9)&&top-second>=(n<=4?17:8))return best;
  if(n>=6&&best.Length>=n&&top>=43&&top-second>=12)return best;
  if(top>=need&&top-second>=(n<=4?23:14))return best;
  return null;
 }
}

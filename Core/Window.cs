using System;
using System.Runtime.InteropServices;
using System.Linq;

internal sealed partial class Repairs {
 readonly byte[] window,pairs;
 const ulong Mask=(1UL<<56)-1;
 static ulong Mix(ulong a,ulong b)=>unchecked((a*1099511628211UL)^b)&Mask;
 int Weight(ulong key)=>Read(window,key);
 int Common(ulong key)=>Read(pairs,key);
 int Evidence(ulong key)=>Math.Max(Weight(key),Math.Max(0,Common(key)-9));
 static byte[] Load(string dir,string name){
  var data=System.IO.File.ReadAllBytes(System.IO.Path.Combine(dir,name));
  if(data.Length<12||!data.AsSpan(0,4).SequenceEqual("RPK1"u8)||BitConverter.ToInt32(data,4) is <16 or >22)
   throw new System.IO.InvalidDataException(name);
  int buckets=1<<data[4];
  int offset=12+buckets*4;
  if(data.Length<offset||offset+6L*BitConverter.ToInt32(data,offset-4)!=data.Length)
   throw new System.IO.InvalidDataException(name);
  return data;
 }
 static int Read(byte[] data,ulong key){
  int bits=data[4],size=1<<bits,bucket=(int)key&(size-1);
  int i=BitConverter.ToInt32(data,8+4*bucket),end=BitConverter.ToInt32(data,12+4*bucket);
  ulong rest=(key&Mask)>>bits;
  int row=12+4*size+i*6;
  for(;i<end;i++,row+=6){
   if(BitConverter.ToUInt32(data,row)==(uint)rest&&data[row+4]==(byte)(rest>>32))return data[row+5];
  }
  return 0;
 }
 public string MissingShort(string w){
  int n=w.Length;
  if(n is <3 or >5||Usage(w)>0||Typical(w)>20)return null;
  string alphabet=w[0]>'z'?Engine.Ru:Engine.En;
  if(w.Any(c=>Lexicon.Code(c)==255))return null;
  using var index=lex.Open();
  Span<char> t=stackalloc char[6];
  int first=0,second=0;
  string best=null;
  for(int gap=1;gap<n;gap++){
   w.AsSpan(0,gap).CopyTo(t);w.AsSpan(gap).CopyTo(t[(gap+1)..]);
   foreach(char c in alphabet){
    if(!char.IsLetter(c))continue;
    t[gap]=c;
    var candidate=t[..(n+1)];
    int freq=index.Lookup(candidate);
    if(freq<100||candidate.SequenceEqual(best))continue;
    int score=(int)(10*Math.Log2(freq))+Math.Min(28,Evidence(Hash(candidate))/2);
    if(score>first){second=first;first=score;best=candidate.ToString();}
    else if(score>second)second=score;
   }
  }
  if(best==null||first<81||first-second<30)return null;
  for(int j=0;j<n;j++){
   w.CopyTo(t);
   if(j+1<n){
    t[j]=w[j+1];t[j+1]=w[j];
    if(index.Lookup(t[..n])>=100)return null;
    t[j+1]=w[j+1];
   }
   foreach(char c in alphabet)if(c!=w[j]&&char.IsLetter(c)&&Horizontal(w[j],c,alphabet)){
    t[j]=c;
    if(index.Lookup(t[..n])>=420)return null;
   }
  }
  return best;
 }
 public int Usage(string w)=>Weight(Hash(w));
 public int Typical(string w)=>Common(Hash(w));
 public int Together(string left,string right)=>Evidence(Mix(Hash(left),Hash(right)));
 static ulong[] History(string context){
  if(context.Length==0)return Array.Empty<ulong>();
  return context.Split(' ',StringSplitOptions.RemoveEmptyEntries).TakeLast(7).Select(w=>Hash(w)).ToArray();
 }
 int Fit(ulong[] history,ulong h){
  int value=0;
  if(history.Length>0){
   int pair=Evidence(Mix(history[^1],h));
   if(pair>0)value=10+pair/2;
   if(history.Length>=2){
    int tri=Evidence(Mix(Mix(history[^2],history[^1]),h));
    if(tri>0)value+=16+tri/3;
    int topic=0;
    for(int i=0;i<history.Length-1;i++){
     if(history[i]==h)topic+=30;
     else topic+=Math.Min(14,Weight(Mix(history[i]^999,h))/2);
    }
    value+=Math.Min(31,topic);
   }
  }
  return value;
 }

 // Reconsider words with a possible missing letter only after the next word.
 // Both the untouched spelling and every candidate compete on the same scale.
 // Require a large frequency gap or a witnessed phrase before overriding
 // a reserved spelling. A weak candidate cannot win on context alone.
 public string Proven(string word,string context,string right,int frequency){
  int n=word.Length;
  if(n<3||n>18||word.Any(c=>Lexicon.Code(c)==255))return null;
  ulong h=Hash(word);
  int seen=Evidence(h);
  if(seen>=45||frequency>50000)return null;
  ulong[] history=History(context);
  ulong next=Hash(right);
  if(history.Length>0&&Evidence(Mix(history[^1],h))!=0||right.Length>0&&Evidence(Mix(h,next))!=0)return null;
  bool valid=grammar.Valid(word)||grammar.English(word);
  string alphabet=word[0]>'z'?Engine.Ru:Engine.En;
  int best=-100,second=-100;
  string result=null;
  using var index=lex.Open();
  void Offer(Lexicon.Index idx,ReadOnlySpan<char> option,int bias){
   if(option.SequenceEqual(word)||option.SequenceEqual(result))return;
   ulong key=Hash(option);
   int freq=Common(key);
   if(freq<26||freq<seen+24||idx.Lookup(option)<1)return;
   int left=history.Length==0?0:Evidence(Mix(history[^1],key));
   int tail=right.Length==0?0:Evidence(Mix(key,next));
   int tri=history.Length<2?0:Evidence(Mix(Mix(history[^2],history[^1]),key));
   int bridge=history.Length<1||right.Length==0?0:Evidence(Mix(Mix(history[^1],key),next));
   int support=left+tail+tri+bridge;
   if(support==0&&(valid||frequency>=0||seen!=0||n<=4||bias<20))return;
   int score=support+freq/2+bias;
   if(score>best){second=best;best=score;result=option.ToString();}
   else second=Math.Max(second,score);
  }
  ReadOnlySpan<char> s=word;
  Span<char> t=stackalloc char[20];
  for(int i=0;i<=n;i++){
   s[..i].CopyTo(t);s[i..].CopyTo(t[(i+1)..]);
   foreach(char c in alphabet)if(char.IsLetter(c)){t[i]=c;Offer(index,t[..(n+1)],i==0||i==n?4:14);}
   if(i==n)break;
   s.CopyTo(t);
   if(i>0&&s[i]!=s[i-1]){
    t[i-1]=s[i];t[i]=s[i-1];Offer(index,t[..n],30);t[i-1]=s[i-1];
   }
   foreach(char c in alphabet)if(char.IsLetter(c)&&Horizontal(s[i],c,alphabet)){
    t[i]=c;Offer(index,t[..n],13);
   }
  }
  int need=valid||frequency>0||seen>0?133:n<=4?91:65;
  return best>=need&&best-second>=22?result:null;
 }
 // A frequent word is not an error by itself. Compare observed usage
 // on both sides and require a margin over the next-best alternative.
 public string Neighbours(string word,string prefix,string right){
  if(prefix.Length==0||word.Length is <2 or >9||right.Length==0)return null;
  int p=prefix.LastIndexOf(' ');
  string left=prefix[(p+1)..];
  if(left.Length==0||!left.All(char.IsLetter)||word.Any(c=>Lexicon.Code(c)==255))return null;
  int n=word.Length;
  ulong a=Hash(left),b=Hash(right),orig=Hash(word);
  int first=Evidence(Mix(a,orig)),last=Evidence(Mix(orig,b));
  int seen=Evidence(orig);
  if(first>0&&last>0||seen>=135||first>=60||last>=60||Evidence(Mix(Mix(a,orig),b))!=0)return null;
  int highest=0,runner=0;
  string result=null;
  var alphabet=word[0]>'z'?Engine.Ru:Engine.En;
  void Check(ReadOnlySpan<char> candidate,int bonus){
   if(candidate.SequenceEqual(word)||candidate.SequenceEqual(result))return;
   ulong key=Hash(candidate);
   int f=Common(key);
   if(f<45||f<seen+25)return;
   int x=Evidence(Mix(a,key)),y=Evidence(Mix(key,b));
   if(x==0||y==0)return;
   int tri=Evidence(Mix(Mix(a,key),b));
   if(seen>=60&&tri==0||n==2&&tri==0)return;
   int score=x+y+tri+bonus+(f-seen)/3-first-last;
   if(score>highest){runner=highest;highest=score;result=candidate.ToString();}
   else runner=Math.Max(runner,score);
  }
  var s=word.AsSpan();
  Span<char> t=stackalloc char[12];
  for(int i=0;i<=n;i++){
   s[..i].CopyTo(t);s[i..].CopyTo(t[(i+1)..]);
   foreach(char c in alphabet)if(char.IsLetter(c)){t[i]=c;Check(t[..(n+1)],8);}
   if(i==n)break;
   s.CopyTo(t);
   if(i>0&&s[i]!=s[i-1]){
    t[i-1]=s[i];t[i]=s[i-1];Check(t[..n],12);t[i-1]=s[i-1];
   }
   foreach(char c in alphabet)if(char.IsLetter(c)&&Horizontal(s[i],c,alphabet)){
    t[i]=c;Check(t[..n],0);
   }
  }
  if(result==null||highest-runner<40||highest<(seen>=60?184:seen>0?146:104))return null;
  return lex.Lookup(result)>0?result:null;
 }
 public string Restore(string word,string context,string right,int freq){
  int n=word.Length;
  if(n<3||n>14||word.Any(c=>Lexicon.Code(c)==255))return null;
  ulong h=Hash(word),next=Hash(right);
  int usage=Evidence(h);
  if(usage>=56||freq>85000||Evidence(Mix(h,next))>0)return null;
  var history=History(context);
  if(history.Length>0&&Evidence(Mix(history[^1],h))>0)return null;
  int best=-1,second=-1,validity=0;
  string result=null;
  var alphabet=word[0]>'z'?Engine.Ru:Engine.En;
  using var index=lex.Open();
  void Offer(Lexicon.Index idx,ReadOnlySpan<char> option,int bias){
   ulong key=Hash(option);
   int seen=Evidence(key);
   if(seen<26||seen<usage+12)return;
   int count=idx.Lookup(option);
   if(count<50)return;
   int after=Evidence(Mix(key,next));
   int before=Fit(history,key);
   int bridge=history.Length==0?0:Evidence(Mix(Mix(history[^1],key),next));
   int support=before+after/2+(after>0?10:0)+(bridge>0?26:0);
   int score=support+seen/3+bias;
   if(option.SequenceEqual(result))return;
   if(score>best){
    result=option.ToString();validity=support;second=best;best=score;
   }else second=Math.Max(second,score);
  }
  ReadOnlySpan<char> s=word;
  Span<char> t=stackalloc char[16];
  for(int i=0;i<=n;i++){
   s[..i].CopyTo(t);s[i..].CopyTo(t[(i+1)..]);
   foreach(char c in alphabet)if(char.IsLetter(c)){t[i]=c;Offer(index,t[..(n+1)],8);}
   if(i==n)break;
   s.CopyTo(t);
   if(i>0&&s[i]!=s[i-1]){
    t[i-1]=s[i];t[i]=s[i-1];Offer(index,t[..n],12);t[i-1]=s[i-1];
   }
   foreach(char c in alphabet)if(char.IsLetter(c)&&Horizontal(s[i],c,alphabet)){
    t[i]=c;Offer(index,t[..n],2);
   }
  }
  bool known=usage>0||freq>0||grammar.Valid(word);
  return best-second>=(known?27:16)&&best>=(known?94:60)&&validity>=(known?55:23)?result:null;
 }
}

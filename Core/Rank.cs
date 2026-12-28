using System;
using System.Collections.Generic;

// The bit filter rejects most two-edit strings without a dictionary probe.
// A match is always checked against the exact spelling in lex.bin.
internal sealed partial class Repairs {
 const uint Factor=16777619;
 readonly uint[] filter=new uint[1<<19];
 static int Bit(uint key)=>(int)((key^(key>>17))&0xffffff);
 void BuildFilter(){
  using var index=lex.Open();
  for(int id=0;id<index.Size;id++){
   uint h=0;
   foreach(byte c in index.Word(id))h=unchecked(h*Factor+Lexicon.Decode(c));
   int bit=Bit(h);
   filter[bit>>5]|=1u<<(bit&31);
  }
 }
 bool Possible(uint key){
  int bit=Bit(key);
  return (filter[bit>>5]&(1u<<(bit&31)))!=0;
 }
 internal const int Width=47;
 internal sealed record Choice(string Word,byte[] X);
 const int Keep=0,Swap=1,Extra=2,Repeat=3,NearKey=4,Omitted=5,Double=6;
 static byte Clip(int n)=>(byte)Math.Clamp(n,0,255);
 static byte Log(int f)=>Clip((int)(8*Math.Log2(1+Math.Max(0,f))));
 public List<Choice> Options(string left,string prev,string w,string right,string after){
  int n=w.Length;
  bool ru=w[0]>'z';
  string keys=ru?Engine.Ru:Engine.En;
  string letters=ru?Engine.Ru:"qwertyuiopasdfghjklzxcvbnm";
  var rows=new List<Choice>(8);
  using var index=lex.Open();
  int original=index.Lookup(w);
  bool valid=grammar.Valid(w)||grammar.English(w);
  ulong l=Hash(left),a=Hash(prev),b=Hash(right),r=Hash(after);
  string context=left.Length==0?prev:left+" "+prev;
  void Add(ReadOnlySpan<char> option,int kind,int pos,int pos2=-1){
   int freq=lex.Lookup(option);
   if(kind!=Keep&&freq< -1)return;
   foreach(var row in rows)if(option.SequenceEqual(row.Word))return;
   var c=option.ToString();
   ulong h=Hash(c);
   int before=prev.Length==0?0:Evidence(Mix(a,h));
   int next=right.Length==0?0:Evidence(Mix(h,b));
   int triL=left.Length==0?0:Evidence(Mix(Mix(l,a),h));
   int triR=after.Length==0?0:Evidence(Mix(Mix(h,b),r));
   int middle=prev.Length==0||right.Length==0?0:Evidence(Mix(Mix(a,h),b));
   int distance=pos2<0?0:pos-pos2;
   byte[] x=[
    (byte)(ru?1:0),(byte)n,(byte)kind,(byte)(pos==0?1:pos>=n-1?2:0),
    (byte)(w[0]==c[0]?1:0),(byte)(w[^1]==c[^1]?1:0),Clip(distance+32),
    Log(freq),Clip(freq+2),Clip(Weight(h)),Clip(Common(h)),Clip(Count(h)),
    (byte)(grammar.Valid(c)||grammar.English(c)?1:0),
    Clip(before),Clip(next),Clip(triL),Clip(triR),Clip(middle),
    Clip(64+grammar.Agreement(prev,c)),Clip(64+(right.Length==0?0:grammar.Agreement(c,right))),
    Clip(64+grammar.Rank(context,prev,prev,c)),Clip(64+(right.Length==0?0:grammar.Rank(c,c,c,right))),
    Clip(prev.Length==0?0:PairCount(prev,c)),Clip(right.Length==0?0:PairCount(c,right)),
    Clip(prev.Length),Clip(right.Length),Log(original),Clip(original+2),(byte)(valid?1:0),
    Clip(Usage(w)),Clip(Typical(w)),Clip(Count(Hash(w))),
    0,0,0,0,0,0,0,
    (byte)(kind==Extra&&(pos>0&&Horizontal(w[pos],w[pos-1],keys)||pos+1<n&&Horizontal(w[pos],w[pos+1],keys))?1:0),
    Clip(n-pos),Clip(pos),Clip(Math.Min(pos,n-pos)),Clip(Math.Abs(distance)),
    (byte)(c.Length>=2&&w[^2..]==c[^2..]?1:0),Clip(pos2<0?0:pos2+1),
    Clip(pos2<0?0:n+1-pos2)];
   rows.Add(new(c,x));
  }
  Add(w,Keep,0);
  Span<char> t=stackalloc char[n+1];
  Span<uint> power=stackalloc uint[n+1];
  power[0]=1;
  for(int i=1;i<=n;i++)power[i]=unchecked(power[i-1]*Factor);
  Span<(int at,char key)> changes=stackalloc (int,char)[n*2];
  int size=0;
  for(int i=0;i<n;i++){
   w.CopyTo(t);
   if(i+1<n&&w[i]!=w[i+1]){
    t[i]=w[i+1];t[i+1]=w[i];Add(t[..n],Swap,i);t[i+1]=w[i+1];
   }
   int p=keys.IndexOf(w[i]);
   for(int j=p-1;j<=p+1;j+=2){
    if(j<0||j>=keys.Length||!char.IsLetter(keys[j])||!Horizontal(w[i],keys[j],keys))continue;
    changes[size++]=(i,keys[j]);t[i]=keys[j];Add(t[..n],NearKey,i);
   }
   w.AsSpan(i+1).CopyTo(t[i..]);
   bool repeated=i>0&&w[i-1]==w[i]||i+1<n&&w[i+1]==w[i];
   Add(t[..(n-1)],repeated?Repeat:Extra,i);
  }
  for(int gap=0;gap<=n;gap++){
   w.AsSpan(0,gap).CopyTo(t);t[gap]='\0';w.AsSpan(gap).CopyTo(t[(gap+1)..]);
   uint h=0;
   foreach(char c in t)h=unchecked(h*Factor+c);
   for(int j=-1;j<size;j++){
    int at=-1;
    uint key=h;
    char saved='\0';
    if(j>=0){
     var change=changes[j];
     at=change.at+(change.at>=gap?1:0);
     saved=t[at];t[at]=change.key;
     key=unchecked(h+(uint)(t[at]-saved)*power[n-at]);
    }
    foreach(char c in letters){
     if(!Possible(unchecked(key+c*power[n-gap])))continue;
     t[gap]=c;
     if(index.Lookup(t)>=-1)Add(t,j<0?Omitted:Double,gap,at);
    }
    if(at>=0)t[at]=saved;
   }
  }
  foreach(var row in rows){
   var x=row.X;
   int single=0,dual=0,f=0,pair=0,tri=0,common=0,same=0;
   foreach(var alt in rows){
    if(alt==row)continue;
    var y=alt.X;
    if(y[2]==Double)dual++;else if(y[2]!=Keep)single++;
    if(y[2]==x[2])same++;
    f=Math.Max(f,y[7]);pair=Math.Max(pair,y[13]+y[14]);
    tri=Math.Max(tri,y[15]+y[16]+y[17]);common=Math.Max(common,y[10]);
   }
   x[32]=Clip(single);x[33]=Clip(dual);x[34]=Clip(same);x[35]=Clip(128+x[7]-f);
   x[36]=Clip(128+x[13]+x[14]-pair);x[37]=Clip(128+x[15]+x[16]+x[17]-tri);x[38]=Clip(128+x[10]-common);
  }
  return rows;
 }
}

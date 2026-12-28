using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;

// A fixed six-letter prefix with two deletions. Every hit is verified against
// the full word. Word ids refer to the same packed lexicon used by Spelling.
internal sealed class NearIndex {
 const int Bits=19,Size=1<<Bits,Head=12+(Size+1)*4;
 readonly byte[] map;
 readonly byte[] shortMap;
 const int ShortStart=8+4*131073;
 static int Signatures(ReadOnlySpan<byte> word,Span<int> keys){
  int count=0;
  Span<byte> p=stackalloc byte[6];
  p.Clear();
  word[..Math.Min(6,word.Length)].CopyTo(p);
  for(int i=0;i<5;i++){
   for(int j=i+1;j<6;j++){
    uint h=0;
    for(int k=0;k<6;k++)if(k!=i&&k!=j)h=(h<<6)|p[k];
    int bucket=(int)(unchecked(h*2654435761u)>>(32-Bits));
    if(!keys[..count].Contains(bucket))keys[count++]=bucket;
   }
  }
  return count;
 }
#if TRAIN
 public static void Build(Lexicon lex,string path){
  using var ix=lex.Open();
  var heads=new int[Size+1];
  Span<int> keys=stackalloc int[15];
  if(ix.Size>=1<<24)throw new InvalidDataException();
  for(int id=0;id<ix.Size;id++){
   var w=ix.Word(id);
   if(w.Length is <3 or >20)continue;
   int n=Signatures(w,keys);
   for(int i=0;i<n;i++)heads[keys[i]]++;
  }
  for(int i=1;i<=Size;i++)heads[i]+=heads[i-1];
  var ids=new byte[heads[Size]*3];
  for(int id=ix.Size-1;id>=0;id--){
   var w=ix.Word(id);
   if(w.Length is <3 or >20)continue;
   int n=Signatures(w,keys);
   for(int i=0;i<n;i++){
    int at=3*--heads[keys[i]];
    ids[at]=(byte)id;ids[at+1]=(byte)(id>>8);ids[at+2]=(byte)(id>>16);
   }
  }
  using var file=new BinaryWriter(File.Create(path));
  file.Write("RND1"u8);file.Write(ix.Size);file.Write(ids.Length);
  file.Write(MemoryMarshal.AsBytes(heads.AsSpan()));file.Write(ids);
 }
#endif
 public NearIndex(string path,int words){
  shortMap=File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(path),"short.bin"));
  if(shortMap.Length<ShortStart||!shortMap.AsSpan(0,4).SequenceEqual("RGS1"u8)||BitConverter.ToInt32(shortMap,4)!=words||
     BitConverter.ToInt32(shortMap,ShortStart-4)!=shortMap.Length-ShortStart)throw new InvalidDataException("short.bin");
  map=File.ReadAllBytes(path);
  if(map.Length<Head||!map.AsSpan(0,4).SequenceEqual("RND1"u8)||BitConverter.ToInt32(map,4)!=words||
     BitConverter.ToInt32(map,8)!=map.Length-Head||BitConverter.ToInt32(map,Head-4)*3L!=map.Length-Head)
   throw new InvalidDataException("near.bin");
 }
 public readonly record struct Hit(int Id,int Cost,int Priority);
 // Sparse search for a third edit in long words using the existing trigram index.
 internal static int Search(NearIndex near,Lexicon.Index ix,string w,Span<Hit> best,bool wide=false){
  int n=w.Length,limit=n<5?1:n>=10?3:2;
  Span<byte> buf=stackalloc byte[24];
  Span<int> keys=stackalloc int[15];
  Span<ulong> visited=stackalloc ulong[512];
  visited.Clear();
  ulong mask=0;
  for(int i=0;i<n;i++){
   byte code=Lexicon.Code(w[i]);buf[i]=code;mask|=1UL<<code;
  }
  var input=buf[..n];
  int have=0;
  if(n<5){
   Span<byte> alt=stackalloc byte[6];
   int first=buf[0]<=26?1:27,end=first==1?26:59;
   Span<char> decoded=stackalloc char[6];
   for(int k=0;k<=n;k++){
    input[..k].CopyTo(alt);input[k..].CopyTo(alt[(k+1)..]);
    for(int b=first;b<=end;b++){
     alt[k]=(byte)b;
     Probe(ix,w,alt[..(n+1)],decoded,best,ref have);
    }
    if(k==n)break;
    input.CopyTo(alt);
    if(k+1<n){
     alt[k]=input[k+1];alt[k+1]=input[k];
     Probe(ix,w,alt[..n],decoded,best,ref have);
     alt[k+1]=input[k+1];
    }
    for(int b=first;b<=end;b++){
     alt[k]=(byte)b;
     Probe(ix,w,alt[..n],decoded,best,ref have);
    }
    input[(k+1)..].CopyTo(alt[k..]);
    Probe(ix,w,alt[..(n-1)],decoded,best,ref have);
   }
   if(wide&&n>=3){
    uint hash=0;
    foreach(byte c in input)hash=hash*64+c;
    int pos=8+(int)(unchecked(hash*2654435761u)>>15)*4;
    int lo=BitConverter.ToInt32(near.shortMap,pos),hi=BitConverter.ToInt32(near.shortMap,pos+4);
    var ids=near.shortMap.AsSpan(ShortStart+lo,hi-lo);
    for(int k=0;k<ids.Length;k+=3){
     int id=ids[k]|ids[k+1]<<8|ids[k+2]<<16;
     if((uint)id>=(uint)ix.Size)throw new InvalidDataException();
     Inspect(ix,w,mask,id,2,visited,best,ref have);
    }
   }
   return have;
  }
  int count=Signatures(input,keys);
  for(int i=0;i<count;i++){
   int pos=12+keys[i]*4;
   int start=BitConverter.ToInt32(near.map,pos),end=BitConverter.ToInt32(near.map,pos+4);
   var ids=near.map.AsSpan(Head+3*start,3*(end-start));
   for(int j=0;j<ids.Length;j+=3){
    int id=ids[j]|ids[j+1]<<8|ids[j+2]<<16;
    Inspect(ix,w,mask,id,2,visited,best,ref have);
   }
  }
  if(limit==3&& (have==0||best[0].Cost>=2048)){
   visited.Clear();
   for(int i=0;i<n-2;i++){
    int key=(input[i]*3721+input[i+1]*61+input[i+2])&65535;
    var ids=ix.Candidates(65536+key);
    if(ids.Length>1800)continue;
    foreach(int id in ids)Inspect(ix,w,mask,id,3,visited,best,ref have);
   }
  }
  return have;
 }
 static void Probe(Lexicon.Index ix,string w,ReadOnlySpan<byte> bytes,Span<char> chars,Span<Hit> best,ref int have){
  if(bytes.Length<3)return;
  var s=chars[..bytes.Length];
  for(int j=0;j<s.Length;j++)s[j]=Lexicon.Decode(bytes[j]);
  int id=ix.Find(s);
  if(id>=0&&!s.SequenceEqual(w))Offer(ix,id,w,s,1,best,ref have);
 }
 static void Inspect(Lexicon.Index ix,string w,ulong mask,int id,int limit,Span<ulong> visited,Span<Hit> best,ref int have){
  var bits=ix.Mask(id);
  if(BitOperations.PopCount(mask&~bits)>limit||BitOperations.PopCount(bits&~mask)>limit)return;
  var word=ix.Word(id);
  if(Math.Abs(w.Length-word.Length)>limit||word[0]<=26!=(w[0]<='z'))return;
  // The bitmap is only a hint. Collisions must not hide a different id.
  int bin=(id>>6)&511;
  ulong flag=1UL<<id;
  if((visited[bin]&flag)!=0){
   for(int i=0;i<have;i++)if(best[i].Id==id)return;
  }
  visited[bin]|=flag;
  Span<char> tmp=stackalloc char[24];
  var chars=tmp[..word.Length];
  for(int j=0;j<word.Length;j++)chars[j]=Lexicon.Decode(word[j]);
  Offer(ix,id,w,chars,limit,best,ref have);
 }
 static void Offer(Lexicon.Index ix,int id,string w,ReadOnlySpan<char> s,int limit,Span<Hit> best,ref int have){
  int cost=Spelling.Distance(w,s,limit);
  if(cost==0||cost/1024>limit)return;
  int score=ix.Prior(id)*2-(cost/1024)*110-cost%1024/2+(s[0]==w[0]?17:0)+(s[^1]==w[^1]?10:0);
  if(best.Length>24&&s.Length==w.Length+2){
   int i=0;
   while(i<w.Length&&s[i]==w[i])i++;
   score+=s[(i+2)..].SequenceEqual(w.AsSpan(i))?115:40;
  }
  if(have==best.Length&&score<=best[have-1].Priority)return;
  int pos=have;
  for(int i=0;i<have;i++){
   if(best[i].Id==id)return;
   if(best[i].Priority<score){pos=i;break;}
  }
  if(pos==best.Length)return;
  if(have<best.Length)have++;
  for(int k=have-1;k>pos;k--)best[k]=best[k-1];
  best[pos]=new(id,cost,score);
 }
}

internal sealed partial class Repairs {
 const int HumanWidth=45;
 readonly NearIndex near;
 readonly Forest human;
 readonly byte[] confusions;
 internal sealed record Alternative(string Word,byte[] Features);
 // Previous/next context is evidence for choosing a form, never a rule
 // requiring that the most frequent word replace a valid typed one.
 internal List<Alternative> Alternatives(string left,string prev,string w,string right,string after,bool wide=false,string extra=null){
  using var ix=lex.Open();
  Span<NearIndex.Hit> hits=stackalloc NearIndex.Hit[wide?33:24];
  int size=NearIndex.Search(near,ix,w,wide?hits[..32]:hits,wide);
  if(extra!=null&&extra!=w&&extra.Length is >=2 and <=20){
   int id=ix.Find(extra);
   if(id>=0){
    int i=0;while(i<size&&hits[i].Id!=id)i++;
    if(i==size)hits[size++]=new(id,Spelling.Distance(w,extra,3),0);
   }
  }
  var output=new List<Alternative>(size+1);
  if(size==0)return output;
  int f=ix.Lookup(w);
  bool valid=grammar.Valid(w)||grammar.English(w)||grammar.WithYo(w);
  int single=0,dual=0;
  for(int k=0;k<size;k++){
   if(hits[k].Cost<2048)single++;
   else dual++;
  }
  string history=left==""?prev:left+" "+prev;
  ulong l=Hash(left),a=Hash(prev),b=Hash(right),r=Hash(after);
  Span<char> buf=stackalloc char[24];
  for(int i=-1;i<size;i++){
   string c=w;
   int cost=0,frequency=f;
   if(i>=0){
    var bytes=ix.Word(hits[i].Id);
    for(int j=0;j<bytes.Length;j++)buf[j]=Lexicon.Decode(bytes[j]);
    c=buf[..bytes.Length].ToString();
    cost=hits[i].Cost;
    frequency=ix.Lookup(c);
   }
   int pre=0,suf=0,m=Math.Min(c.Length,w.Length);
   while(pre<m&&c[pre]==w[pre])pre++;
   while(suf<m-pre&&c[^(suf+1)]==w[^(suf+1)])suf++;
   int u=w.Length-pre-suf,v=c.Length-pre-suf;
   bool swap=u==2&&v==2&&w[pre]==c[pre+1]&&w[pre+1]==c[pre];
   int change=u==0?0:Lexicon.Code(w[pre]),dest=v==0?0:Lexicon.Code(c[pre]);
   int learned=confusions[change*64+dest];
   ulong h=Hash(c);
   int before=prev==""?0:Evidence(Mix(a,h)),next=right==""?0:Evidence(Mix(h,b));
   int triple=prev!=""&&right!=""?Evidence(Mix(Mix(a,h),b)):0;
   int phrase=prev!=""&&left!=""?Evidence(Mix(Mix(l,a),h)):0;
   int following=right!=""&&after!=""?Evidence(Mix(Mix(h,b),r)):0;
   int agree=grammar.Agreement(prev,c),post=right==""?0:grammar.Agreement(c,right);
   byte[] features=[
    (byte)(w[0]>'z'?1:0),Clip(w.Length),Clip(c.Length),Clip(cost/1024),Clip(cost%1024/2),
    Clip(pre),Clip(suf),Clip(u),Clip(v),Clip(change),Clip(dest),Clip(learned),Clip(swap?1:0),
    Clip(change!=0&&change==dest?1:0),Clip(v>0&&u>0&&Spelling.Near(w[pre],c[pre])?1:0),
    Log(frequency),Clip(frequency+2),Clip(Weight(h)),Clip(Common(h)),Clip(Count(h)),
    Clip(grammar.Valid(c)||grammar.English(c)?1:0),Clip(before),Clip(next),Clip(triple),Clip(phrase),Clip(following),
    Clip(64+agree),Clip(64+post),Clip(64+grammar.Rank(history,prev,prev,c)),Clip(Spelling.Agreement(prev,c)+64),
    Log(f),Clip(f+2),Clip(valid?1:0),Clip(Usage(w)),Clip(Typical(w)),Clip(Count(Hash(w))),
    Clip(single),Clip(dual),Clip(prev.Length),Clip(right.Length),
    0,0,0,0,0];
   output.Add(new(c,features));
  }
  for(int i=0;i<output.Count;i++){
   var x=output[i].Features;
   int best=0,pair=0,tri=0,agreement=0,common=0;
   for(int j=0;j<output.Count;j++)if(i!=j){
    var y=output[j].Features;
    best=Math.Max(best,y[15]);pair=Math.Max(pair,y[21]+y[22]);tri=Math.Max(tri,y[23]+y[24]+y[25]);
    agreement=Math.Max(agreement,y[26]+y[27]);common=Math.Max(common,y[18]);
   }
   x[40]=Clip(128+x[15]-best);x[41]=Clip(128+x[21]+x[22]-pair);
   x[42]=Clip(128+x[23]+x[24]+x[25]-tri);x[43]=Clip(128+x[26]+x[27]-agreement);x[44]=Clip(128+x[18]-common);
  }
  return output;
 }
}

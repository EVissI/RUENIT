using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;

// Immutable packed word table. No per-word managed objects or rebuilding on launch.
internal sealed class Lexicon {
 readonly MemoryMappedViewAccessor view;
 readonly int[] slots;
 public Lexicon(string path){
  using var map=MemoryMappedFile.CreateFromFile(path,FileMode.Open,null,0,MemoryMappedFileAccess.Read);
  view=map.CreateViewAccessor(0,new FileInfo(path).Length,MemoryMappedFileAccess.Read);
  using var index=Open();
  Count=index.Count;
  slots=index.BuildLookup();
 }
 public Index Open()=>new(view,slots);
 public int Lookup(ReadOnlySpan<char> word,bool prefix=false){
  using var index=Open();
  return index.Lookup(word,prefix);
 }
 public int Count{get;}
 const string Alphabet=" abcdefghijklmnopqrstuvwxyzабвгдежзийклмнопрстуфхцчшщъыьэюяё";
 public static byte Code(char c)=>(byte)Alphabet.IndexOf(c);
 public static char Decode(byte c)=>Alphabet[c];
 // A view lease keeps the OS mapping alive for the lifetime of every slice.
 public readonly ref struct Index {
 readonly MemoryMappedViewAccessor owner;
 readonly ReadOnlySpan<byte> bytes;
 readonly int freq,head,post,prior,blob,size,offset;
 public int Count{get;}
 int Number(int at)=>BitConverter.ToInt32(bytes[at..]);
 readonly int[] slots;
 public unsafe Index(MemoryMappedViewAccessor view,int[] slots){
  this.slots=slots;
  owner=view;
  byte* start=null;
  view.SafeMemoryMappedViewHandle.AcquirePointer(ref start);
  try{
  bytes=new ReadOnlySpan<byte>(start+view.PointerOffset,checked((int)view.Capacity));
  if(!BitConverter.IsLittleEndian||Number(0)!=0x30554e52)throw new InvalidDataException();
  Count=Number(4);size=Number(8);
  checked{
   offset=16+8*size;freq=offset+4*(size+1);head=freq+4*size;
   post=head+4*131073;prior=post+Number(12)*4;blob=prior+size;
   if(blob+Number(offset+4*size)!=bytes.Length)throw new InvalidDataException();
  }
  }catch{view.SafeMemoryMappedViewHandle.ReleasePointer();throw;}
 }
 public void Dispose()=>owner.SafeMemoryMappedViewHandle.ReleasePointer();
 public ReadOnlySpan<int> Candidates(int bucket){
  int from=Number(head+4*bucket),end=Number(head+4*bucket+4);
  return MemoryMarshal.Cast<byte,int>(bytes.Slice(post+from*4,(end-from)*4));
 }
 public int Size=>size;
 public int Prior(int id)=>(sbyte)bytes[prior+id];
 public ulong Mask(int id)=>BitConverter.ToUInt64(bytes[(16+id*8)..]);
 public ReadOnlySpan<byte> Word(int id){
  int at=Number(offset+4*id);
  return bytes.Slice(blob+at,Number(offset+4*id+4)-at);
 }
 static int Slot(ReadOnlySpan<byte> key,int mask){
  uint hash=2166136261;
  foreach(byte b in key)hash=unchecked((hash^b)*16777619);
  return (int)(hash^(hash>>16))&mask;
 }
 public int[] BuildLookup(){
  int n=1;
  while(n<size*2L)n=checked(n*2);
  var result=new int[n];
  for(int id=0;id<size;id++){
   int k=Slot(Word(id),n-1);
   while(result[k]!=0)k=(k+1)&(n-1);
   result[k]=id+1;
  }
  return result;
 }
 public int Find(ReadOnlySpan<char> word){
  if(word.Length is 0 or >32)return -1;
  Span<byte> key=stackalloc byte[word.Length];
  for(int i=0;i<key.Length;i++){
   key[i]=Code(word[i]);if(key[i]==255)return -1;
  }
  int mask=slots.Length-1;
  for(int k=Slot(key,mask);slots[k]!=0;k=(k+1)&mask){
   int id=slots[k]-1;
   if(Word(id).SequenceEqual(key))return id;
  }
  return -1;
 }
 public int Lookup(ReadOnlySpan<char> word,bool prefix=false){
  if(!prefix){
   int id=Find(word);
   return id<0?-2:Number(freq+4*id);
  }
  if(word.Length is 0 or >32)return -2;
  Span<byte> key=stackalloc byte[word.Length];
  for(int i=0;i<key.Length;i++){
   key[i]=Code(word[i]);if(key[i]==255)return -2;
  }
  int lo=0,hi=size;
  while(lo<hi){
   int mid=(lo+hi)>>1;
   int cmp=Word(mid).SequenceCompareTo(key);
   if(cmp<0)lo=mid+1;else hi=mid;
  }
  if(prefix){
   for(;lo<size&&Word(lo).StartsWith(key);lo++)
    if(Number(freq+4*lo)>=0)return 1;
   return -2;
  }
  return lo<size&&Word(lo).SequenceEqual(key)?Number(freq+4*lo):-2;
 }
}
}

using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Buffers.Binary;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
partial class Theme {
 public BitmapSource Skin;
 public byte[] Sound;
 byte[] png;
 const int Limit=20*1024*1024;
 static uint Crc(ReadOnlySpan<byte> span){
  uint c=0xffffffff;
  foreach(byte b in span){c^=b;for(int j=0;j<8;j++)c=(c>>1)^((c&1)==0?0:0xedb88320);}
  return ~c;
 }
 static BitmapSource Decode(byte[] data){
  var b=data.AsSpan();
  Require(b[..8].SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}));
  int pos=8,w=0,h=0;bool end=false;
  while(pos<b.Length){
   int n=BinaryPrimitives.ReadInt32BigEndian(b[pos..]);Require(n>=0&&n<=b.Length-pos-12);
   var tag=b.Slice(pos+4,4);
   Require(Crc(b.Slice(pos+4,n+4))==BinaryPrimitives.ReadUInt32BigEndian(b[(pos+n+8)..]));
   if(pos==8){
    Require(tag.SequenceEqual("IHDR"u8)&&n==13);
    w=BinaryPrimitives.ReadInt32BigEndian(b[16..]);h=BinaryPrimitives.ReadInt32BigEndian(b[20..]);
    Require(w is >0 and <=2048&&h is >0 and <=2048&&b[24]==8&&b[25] is 2 or 6&&b[28]==0);
   }else if(tag.SequenceEqual("IEND"u8)){Require(n==0&&pos+12==b.Length);end=true;}
   else Require(tag.SequenceEqual("IDAT"u8)||tag.SequenceEqual("pHYs"u8)&&n==9||tag.SequenceEqual("sRGB"u8)&&n==1||tag.SequenceEqual("gAMA"u8)&&n==4);
   pos+=12+n;
  }
  Require(end);
  var decoder=new PngBitmapDecoder(new MemoryStream(data),BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
  var f=decoder.Frames.Single();Require(f.PixelWidth==w&&f.PixelHeight==h);
  f.CopyPixels(new byte[w*h*4],w*4,0);f.Freeze();return f;
 }
 static void ValidateSound(byte[] data){
  var b=data.AsSpan();
  Require(b[..4].SequenceEqual("RIFF"u8)&&BitConverter.ToInt32(b[4..])==b.Length-8&&b[8..16].SequenceEqual("WAVEfmt "u8));
  Require(BitConverter.ToInt32(b[16..])==16&&BitConverter.ToInt16(b[20..])==1&&BitConverter.ToInt16(b[22..])==1);
  int rate=BitConverter.ToInt32(b[24..]);
  Require(rate is >=8000 and <=48000&&BitConverter.ToInt32(b[28..])==rate*2&&BitConverter.ToInt16(b[32..])==2&&BitConverter.ToInt16(b[34..])==16);
  Require(b[36..40].SequenceEqual("data"u8)&&BitConverter.ToInt32(b[40..])==b.Length-44&&b.Length>44&&b.Length%2==0&&b.Length-44<=rate*6);
 }
 public static Theme Import(string path){
  Local(path);Require(new FileInfo(path).Length<=Limit+65536);
  using var z=ZipFile.OpenRead(path);Require(z.Entries.Count is >=1 and <=3);
  var files=new Dictionary<string,byte[]>();int remaining=Limit;
  foreach(var e in z.Entries){
   int max=e.FullName switch{"manifest.json"=>32768,"assets/mascot.png"=>Limit,"assets/key.wav"=>288044,_=>0};
   Require(max>0&&e.Length>0&&e.Length<=max&&e.Length<=remaining&&(e.ExternalAttributes&0xf0000000) is 0 or 0x80000000&&(e.ExternalAttributes&1024)==0);
   using var stream=e.Open();var bytes=new byte[e.Length];stream.ReadExactly(bytes);
   Require(stream.ReadByte()==-1&&Crc(bytes)==e.Crc32);
   files.Add(e.FullName,bytes);remaining-=bytes.Length;
  }
  var theme=Parse(files["manifest.json"]);
  if(files.TryGetValue("assets/mascot.png",out theme.png))theme.Skin=Decode(theme.png);
  if(files.TryGetValue("assets/key.wav",out theme.Sound))ValidateSound(theme.Sound);
  return theme;
 }
 public byte[] Pack(){
  using var m=new MemoryStream();
  using(var zip=new ZipArchive(m,ZipArchiveMode.Create,true)){
   void Put(string name,byte[] data){if(data!=null){using var s=zip.CreateEntry(name).Open();s.Write(data);}}
   Put("manifest.json",Bytes);Put("assets/mascot.png",png);Put("assets/key.wav",Sound);
  }
  return m.ToArray();
 }
 public Theme Copy(){var t=Parse(Bytes);t.png=png;t.Skin=Skin;t.Sound=Sound;return t;}
 public void Export(string path){Local(path);var bytes=Pack();using var f=new FileStream(path,FileMode.CreateNew);f.Write(bytes);}
 public static Theme Current(){
  var journal=Journal();
  // Keep the original archive intact, including a custom sound if one was selected.
  Theme saved=null;
  var archive=Store.FileOf("theme.ruenit");
  if(File.Exists(archive))try{saved=Import(archive);journal.Sound=saved.Sound;}catch{}
  var file=Store.FileOf("journal.json");
  try{
   if(File.Exists(file)&&new FileInfo(file).Length<=32768)saved=Parse(File.ReadAllBytes(file));
  }catch{}
  if((string)saved?.Root["id"]=="journal"){
   journal.Layout["blocks"]=saved.Layout["blocks"].DeepClone();
   journal.Root["components"]=saved.Parts.DeepClone();
  }
  return journal;
 }
}

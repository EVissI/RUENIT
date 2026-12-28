using System;
using System.IO;
using System.Runtime.InteropServices;

// Original impacts. Each contact excites the switch, keycap and case for different durations.
static class KeyClips {
 const int Rate=48000;
 public static byte[] Render(int id,int level,int variation=0,bool space=false){
  bool bright=id==1;
  var random=new Random(1381+id*173+variation*31+(space?73:0));
  var pcm=new double[Rate*145/1000];
  double pitch=(space?.78:1)*(1+(variation-2)*.019);
  void Impact(double ms,double gain,double tuning,bool release){
   int start=(int)(ms*Rate/1000);
   double noise=0,previous=0;
   for(int i=start;i<pcm.Length;i++){
    double t=(i-start)/(double)Rate;
    if(t>.016)break;
    noise+=((random.NextDouble()*2-1)-noise)*(bright?.62:.33);
    pcm[i]+=gain*(noise-previous*.35)*Math.Exp(-t*385)*1.25;
    previous=noise;
   }
   void Mode(double hz,double amplitude,double decay){
    double radians=Math.Tau*hz*pitch*tuning*(.95+.10*random.NextDouble())/Rate;
    double radius=Math.Exp(-1000/(Rate*decay)),a=2*radius*Math.Cos(radians),b=radius*radius;
    double last=0,value=amplitude*gain*Math.Sin(radians);
    for(int i=start;i<Math.Min(pcm.Length,start+(int)(Rate*.007*decay));i++){
     pcm[i]+=value;double next=a*value-b*last;
     if(i-start<80)next+=amplitude*gain*Math.Sin(radians)*.26*(random.NextDouble()-.5);last=value;value=next;
    }
   }
   if(!release){
    Mode(bright?295:192,.24,10);Mode(bright?538:365,.32,7);
    Mode(bright?893:628,.23,5);Mode(158,.07,17);
   }
   Mode(bright?1520:978,.27,4);Mode(bright?2830:1730,.23,3);
   Mode(bright?4760:3140,.14,2);Mode(bright?7260:5320,.09,1.8);
  }
  Impact(0,bright?.84:.23,1.23,true);
  Impact((bright?5:1)+random.NextDouble()*1.7,1,1,false);
  Impact(8+random.NextDouble()*2,.31,.94,false);
  if(space)Impact(9,.41,.81,false);
  double up=48+random.NextDouble()*24;
  Impact(up,bright?.39:.35,1.12,true);
  Impact(up+2,.16,1.32,false);
  // A short diffuse tail from the plate and desk.
  for(int j=0;j<52;j++){
   int lag=random.Next(105,1800);
   double reflection=(random.NextDouble()-.5)*.24*Math.Exp(-lag/720.0);
   for(int i=pcm.Length-1;i>=lag;i--)pcm[i]+=pcm[i-lag]*reflection;
  }
  for(int i=0;i<pcm.Length;i++){
   double edge=Math.Min(1,Math.Min(i/9.0,(pcm.Length-i-1)/180.0));
   pcm[i]=Math.Tanh(pcm[i]*1.3)*edge;
  }
  double peak=.001;
  foreach(double sample in pcm)peak=Math.Max(peak,Math.Abs(sample));
  using var stream=new MemoryStream();using var w=new BinaryWriter(stream);
  w.Write("RIFF"u8);w.Write(36+pcm.Length*2);w.Write("WAVEfmt "u8);w.Write(16);w.Write((short)1);w.Write((short)1);
  w.Write(Rate);w.Write(Rate*2);w.Write((short)2);w.Write((short)16);w.Write("data"u8);w.Write(pcm.Length*2);
  foreach(double sample in pcm)w.Write((short)(sample/peak*level*176));
  return stream.ToArray();
 }
}

// XAudio2 2.9, Windows SDK xaudio2.h. All control calls run on the editor UI thread.
// XAudio2 owns the mixing thread. Each voice holds a pinned buffer until DestroyVoice returns.
sealed class KeyMixer:IDisposable {
 [DllImport("xaudio2_9.dll",ExactSpelling=true)]
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
 static extern int XAudio2Create(out IntPtr engine,uint flags,uint processor);
 [StructLayout(LayoutKind.Sequential,Pack=1)]
 struct Format {public ushort Tag,Channels;public int Rate,Bytes;public ushort Align,Bits,Extra;}
 [StructLayout(LayoutKind.Sequential,Pack=1)]
 struct Buffer {public int Flags,Bytes;public IntPtr Data;public int Begin,Length,LoopStart,LoopLength,Loops;public IntPtr Context;}
 [StructLayout(LayoutKind.Sequential,Pack=1)]
 struct State {public IntPtr Context;public uint Queued;public ulong Samples;}
 delegate int Master(IntPtr e,out IntPtr voice,int channels,int rate,int flags,IntPtr device,IntPtr effects,int category);
 delegate int Source(IntPtr e,out IntPtr voice,ref Format format,int flags,float ratio,IntPtr callback,IntPtr sends,IntPtr effects);
 delegate int Start(IntPtr voice,int flags,int operation);
 delegate int Submit(IntPtr voice,ref Buffer buffer,IntPtr wma);
 delegate void ReadState(IntPtr voice,out State state,int flags);
 delegate int Level(IntPtr voice,float gain,int operation);
 delegate void Destroy(IntPtr voice);
 static T Method<T>(IntPtr obj,int slot) where T:Delegate =>
  Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj),slot*IntPtr.Size));
 static void Check(int result){Marshal.ThrowExceptionForHR(result);}
 IntPtr engine,master;
 readonly IntPtr[] voices=new IntPtr[16];
 readonly GCHandle[] pins=new GCHandle[16];
 int cursor;
 internal int Playing {
  get {
   int count=0;
   foreach(var v in voices)if(v!=IntPtr.Zero){
    Method<ReadState>(v,25)(v,out var state,256);
    if(state.Queued!=0)count++;
   }
   return count;
  }
 }
 public KeyMixer(){
  try{
   Check(XAudio2Create(out engine,0,1));
   Check(Method<Master>(engine,7)(engine,out master,0,0,0,IntPtr.Zero,IntPtr.Zero,6));
  }catch{Dispose();throw;}
 }
 void Clear(int i){
  if(voices[i]!=IntPtr.Zero){Method<Destroy>(voices[i],18)(voices[i]);voices[i]=IntPtr.Zero;}
  if(pins[i].IsAllocated)pins[i].Free();
 }
 public void Play(byte[] wav,float gain){
  int i=0;
  for(;i<voices.Length;i++){
   if(voices[i]==IntPtr.Zero)break;
   Method<ReadState>(voices[i],25)(voices[i],out var state,256);
   if(state.Queued==0)break;
  }
  if(i==voices.Length){i=cursor;cursor=(cursor+1)%voices.Length;Clear(i);}
  if(voices[i]==IntPtr.Zero){
   int rate=BitConverter.ToInt32(wav,24);
   var format=new Format{Tag=1,Channels=1,Rate=rate,Bytes=rate*2,Align=2,Bits=16};
   Check(Method<Source>(engine,5)(engine,out voices[i],ref format,0,1,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero));
   Check(Method<Start>(voices[i],19)(voices[i],0,0));
  }
  var v=voices[i];
  if(pins[i].IsAllocated)pins[i].Free();
  pins[i]=GCHandle.Alloc(wav,GCHandleType.Pinned);
  var buffer=new Buffer{Flags=64,Bytes=wav.Length-44,Data=pins[i].AddrOfPinnedObject()+44};
  Check(Method<Level>(v,12)(v,gain,0));
  Check(Method<Submit>(v,21)(v,ref buffer,IntPtr.Zero));
 }
 public void Dispose(){
  for(int i=0;i<voices.Length;i++)Clear(i);
  if(master!=IntPtr.Zero){Method<Destroy>(master,18)(master);master=IntPtr.Zero;}
  if(engine!=IntPtr.Zero){Marshal.Release(engine);engine=IntPtr.Zero;}
 }
}



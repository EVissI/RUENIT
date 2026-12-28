using System;
using System.IO;

using System.Linq;
using System.Text;
using System.Threading;
using System.Text.Json;
using System.IO.MemoryMappedFiles;
using System.Diagnostics;
class Meter:IDisposable {
 public int Day{get;set;}
 public int Keys{get;set;}
 public int Changes{get;set;}
 public int Undos{get;set;}
 static long now=>Environment.TickCount64/1000;
 static MemoryMappedFile map;
 static MemoryMappedViewAccessor view;
 static Mutex mutex;
 static int Today=>DateOnly.FromDateTime(DateTime.Today).DayNumber;
 public static void Open(){
  mutex=new Mutex(false,Store.Gate("counts-lock"));
  map=MemoryMappedFile.CreateOrOpen(Store.Gate("counts"),1024);
  view=map.CreateViewAccessor();
 }
 public static int[] Update(int key=0,int fix=0,int undo=0,bool reset=false,long t=-1){
  if(t<0)t=now;
  try{if(!mutex.WaitOne(20))return new int[4];}catch(AbandonedMutexException){}
  try{
   int[] a=new int[4];
   if(reset||view.ReadInt32(0)!=Today){
    view.WriteArray(0,new byte[1024],0,1024);view.Write(0,Today);
   }
   for(int i=0;i<3;i++){int j=4+i*4;a[i]=view.ReadInt32(j)+(i==0?key:i==1?fix:undo);view.Write(j,a[i]);}
   for(int i=0;i<60;i++){
    int j=16+16*i;long stamp=view.ReadInt64(j);
    int count=view.ReadInt32(j+8);
    if(i==t%60){count=(stamp==t?count:0)+key;view.Write(j,t);view.Write(j+8,count);}
    if(i==t%60||stamp>t-60&&stamp<=t)a[3]+=count;
   }
   a[3]/=5;return a;
  }finally{mutex.ReleaseMutex();}
 }
 public static void Restore(){
  try{var a=JsonSerializer.Deserialize<int[]>(File.ReadAllBytes(Store.FileOf("day.json")));
   if(a.Length==4&&a[0]==Today){Update(reset:true);Update(0,a[2],a[3]);view.Write(4,a[1]);}
  }catch{}
 }
 public static void Flush(){
  var a=Update();Store.Save("day.json",JsonSerializer.SerializeToUtf8Bytes(new[]{Today,a[0],a[1],a[2]}));
 }
 public void Dispose(){view?.Dispose();map?.Dispose();mutex?.Dispose();}
}
static class Feedback {
 public static byte[] Custom;
 static KeyMixer mixer;
 internal static int Voices=>mixer?.Playing??0;
 static readonly byte[][] bank=new byte[20][];
 static int last=-1,variant;
 static long idle,retry;
 public static byte[] Wave(int id,int level)=>KeyClips.Render(id,level);
 static byte[] Clip(int id,char key){
  if(id==3)return Custom;
  bool space=key==' ';
  int index=(id-1)*10+(space?5:0)+(key+Random.Shared.Next(5))%5;
  if(index==last)index=index%5==4?index-4:index+1;
  last=index;
  return bank[index]??=KeyClips.Render(id,100,index%5,space);
 }
 public static void Stop(){mixer?.Dispose();mixer=null;}
 public static void Tick(){if(mixer!=null&&Environment.TickCount64>=idle)Stop();}
 public static bool ShouldPlay(Profile p,bool undo,bool external)=>
  !p.Pause&&!undo&&p.Sound!=0&&(p.Sound!=3||Custom!=null)&&p.Volume>0&&(!external||p.ExternalSound);
 public static void Act(char key,bool change,bool undo,bool external,bool preview=false){
  var p=Store.P;if(p.Pause)return;
  if(p.Stats&&!preview)Meter.Update(char.IsControl(key)?0:1,change?1:0,undo?1:0);
  if(!ShouldPlay(p,undo,external))return;
  if(Environment.TickCount64<retry)return;
  try{
   if(variant!=p.Sound){Stop();variant=p.Sound;}
   mixer??=new KeyMixer();
   mixer.Play(Clip(p.Sound,key),p.Volume/100f);
   idle=Environment.TickCount64+6000;
  }catch{Stop();retry=Environment.TickCount64+1000;}
 }
}
static class Support {
 public static readonly string Address="";
 public static bool Valid(string s)=>System.Text.RegularExpressions.Regex.IsMatch(s,@"\Ahttps://boosty\.to/[a-zA-Z0-9_-]+\z");
 public static void Click(string s,Action<string> open){if(Valid(s))open(s);}
}



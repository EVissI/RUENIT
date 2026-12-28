using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

// Test runs only. Read the owner column only and count matches for our own PID.
public sealed class SocketCheck:IDisposable {
 [DllImport("iphlpapi.dll")] static extern uint GetExtendedTcpTable(IntPtr buffer,ref int length,bool sort,int family,int type,uint flags);
 [DllImport("iphlpapi.dll")] static extern uint GetExtendedUdpTable(IntPtr buffer,ref int length,bool sort,int family,int type,uint flags);
 readonly Thread thread;
 readonly string mode;
 volatile bool stop;
 int capacity=65536, samples, matches, errors;
 IntPtr memory;
 public SocketCheck(string name){
  mode=name;
  thread=new Thread(Observe){IsBackground=true};
  thread.Start();
 }
 void Read(bool tcp,int family,int stride){
  int size=capacity;
  uint status=tcp?GetExtendedTcpTable(memory,ref size,false,family,5,0):GetExtendedUdpTable(memory,ref size,false,family,1,0);
  if(status==122&&size>capacity&&size<16777216){
   memory=Marshal.ReAllocHGlobal(memory,size);
   capacity=size;Read(tcp,family,stride);return;
  }
  if(status!=0){errors++;return;}
  int rows=Marshal.ReadInt32(memory);
  if(rows<0||rows>(capacity-4)/stride){errors++;return;}
  for(int row=1;row<=rows;row++)
   if(Marshal.ReadInt32(memory,row*stride)==Environment.ProcessId)matches++;
 }
 void Observe(){
  memory=Marshal.AllocHGlobal(capacity);
  try{
   do{
    Read(true,2,24);Read(true,23,56);
    Read(false,2,12);Read(false,23,28);
    samples++;Thread.Sleep(15);
   }while(!stop);
  }catch{errors++;}
  finally{Marshal.FreeHGlobal(memory);}
 }
 public void Dispose(){
  stop=true;thread.Join();
  File.AppendAllText("artifacts/socket-check.txt",$"{mode} samples={samples} matches={matches} errors={errors}\n");
 }
}

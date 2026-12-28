using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

partial class Journey {
 // Only read peak levels from this test process. No audio is recorded.
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Devices { void Skip(); void GetDefault(int flow,int role,out Device device); }
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Device { void Activate(ref Guid iid,int flags,IntPtr args,[MarshalAs(UnmanagedType.IUnknown)]out object result); }
 [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Manager { void Skip();void Skip2();void List(out Sessions result); }
 [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Sessions {void Count(out int n);void Get(int i,[MarshalAs(UnmanagedType.IUnknown)]out object session);}
 [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface SessionInfo {
  void A();void B();void C();void D();void E();void F();void G();void H();void I();void J();void K();void ProcessId(out uint pid);
 }
 [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Peak {void Value(out float level);}
 static Manager manager;
 static Peak meter;
 static float ReadLevel(){
  if(meter!=null){meter.Value(out float current);return current;}
  manager.List(out var sessions);sessions.Count(out int n);
  float level=0;
  for(int i=0;i<n;i++){
   sessions.Get(i,out object s);((SessionInfo)s).ProcessId(out uint id);
   if(id==Environment.ProcessId){meter=(Peak)s;meter.Value(out float v);level=Math.Max(level,v);}
  }
  return level;
 }
 static float Measure(Action input){
  meter=null;Thread.Sleep(320);Pump();var timer=Stopwatch.StartNew();float peak=0;int next=0;
  while(timer.ElapsedMilliseconds<1050){
   if(timer.ElapsedMilliseconds>=next&&next<900){input();next+=93;}
   peak=Math.Max(peak,ReadLevel());Thread.Sleep(2);
  }
  return peak;
 }
 static void AudioCheck(){
  var devices=(Devices)Activator.CreateInstance(System.Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
  devices.GetDefault(0,1,out var output);var iid=typeof(Manager).GUID;
  output.Activate(ref iid,23,IntPtr.Zero,out var service);manager=(Manager)service;
  float Run(string mode,int level){
   Click("Звук");Find<Slider>(home).Single().Value=level;Click(mode);Click("Главная");
   var profile=(Profile)Part("Store").GetField("P").GetValue(null);
   Console.WriteLine($"profile={profile.Volume} sound={profile.Sound}");
   var peak=Measure(()=>Type("a"));Console.WriteLine($"{mode} {level} peak {peak}");System.IO.File.AppendAllText("artifacts/audio-levels.txt",$"{mode} {level} peak {peak}\n");return peak;
  }
  var low=Run("Щелчок",8);var high=Run("Щелчок",24);var other=Run("Дерево",12);
  Check(low>0&&high>low*1.5&&other>0,"WASAPI session two sounds and volume");
  foreach(var name in new[]{"Щелчок","Дерево"}){
   Click("Звук");Click(name);Click("Главная");Pump();Thread.Sleep(250);
   meter=null;
   var field=Field();field.Clear();field.Focus();
   var before=field.Text.Length;
   var timer=Stopwatch.StartNew();int sent=0,active=0;
   while(timer.ElapsedMilliseconds<800){
    if(sent<30&&timer.ElapsedMilliseconds>=sent*25){Type("a");sent++;}
    if(ReadLevel()>.001)active++;
    Thread.Sleep(2);
   }
   Check(sent==30&&field.Text.Length==before+sent&&active>30,name+" rapid input with session audio");
  }
  Click("Пауза");Check(Measure(()=>Type("a"))==0,"paused session silent");Click("Возобновить");
  var password=new PasswordBox();var unknown=new TextBox();
  var panel=new StackPanel();panel.Children.Add(password);panel.Children.Add(unknown);
  var second=new Window{Content=panel,Width=300,Height=120,Title="RUENIT synthetic fields"};
  second.Show();second.Activate();Pump();
  foreach(Control box in new Control[]{password,unknown}){
   box.Focus();Pump();
   var peak=Measure(()=>{TextCompositionManager.StartComposition(new TextComposition(InputManager.Current,box,"a"));Pump();});
   Check(box.IsKeyboardFocused&&peak==0&&(box==password?password.SecurePassword.Length:unknown.Text.Length)>0,"protected or unbound field silent");
  }
  second.Close();home.Activate();Pump();
  Check(Run("Тишина",10)==0&&Run("Дерево",0)==0,"mute and zero silent");
 }
}


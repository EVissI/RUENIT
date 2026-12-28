# Run on the host while stage 12 runs on the offline test DVD in RUENIT-Win11.
# The scene uses 1024x768 at 125% scaling. The raw framebuffer stays in memory.
param([ValidateRange(35,90)][int]$Seconds=45)
$ErrorActionPreference='Stop'
$box=New-Object -ComObject 'VirtualBox.VirtualBox'
$vm=$box.FindMachine('RUENIT-Win11')
$session=New-Object -ComObject 'VirtualBox.Session'
Add-Type -TypeDefinition @"
using System;
public static class SpriteSample{
 public static int Pixel(byte[] b,int x,int y){
  int i=4*(y*1024+x);return b[i]|(b[i+1]<<8)|(b[i+2]<<16);
 }
 public static string Row(byte[] b,long t){
  if(b.Length!=3145728)throw new InvalidOperationException();
  int hash=17;
  for(int y=309;y<=414;y+=2)for(int x=606;x<734;x+=2)hash=unchecked(hash*31+Pixel(b,x,y));
  return t+" "+Pixel(b,706,445)+" "+Pixel(b,685,445)+" "+hash;
 }
}
"@
$vm.LockMachine($session,1)
try{
 $display=$session.Console.Display
 $clock=[Diagnostics.Stopwatch]::StartNew()
 $out=[Collections.Generic.List[string]]::new()
 while($clock.Elapsed.TotalSeconds -lt $Seconds){
  $b=$display.TakeScreenShotToArray(0,1024,768,0x30524742)
  $out.Add([SpriteSample]::Row($b,$clock.ElapsedMilliseconds))
 }
 $folder=Join-Path $PSScriptRoot '../artifacts/real0211'
 [IO.Directory]::CreateDirectory($folder) | Out-Null
 [IO.File]::WriteAllLines((Join-Path $folder 'screen.txt'),$out)
}finally{$session.UnlockMachine()}

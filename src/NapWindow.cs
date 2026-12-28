using System;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using F=System.Windows.Forms;

// A short repeating sleep cycle. Rasterize one pose at a time, never block the
// input dispatcher to build the full sequence. Use WPF directly at very high DPI.
internal sealed class NapWindow:F.NativeWindow,IDisposable {
 [StructLayout(LayoutKind.Sequential)]struct XY {public int x,y;}
 [StructLayout(LayoutKind.Sequential)]struct BitmapInfo {
  public uint header;
  public int width,height;
  public ushort planes,bits;
  public uint compression,size,x,y,used,important;
 }
 [DllImport("gdi32.dll")]static extern nint CreateCompatibleDC(nint dc);
 [DllImport("gdi32.dll")]static extern nint CreateDIBSection(nint dc,ref BitmapInfo info,uint usage,out nint pixels,nint section,uint offset);
 [DllImport("gdi32.dll")]static extern nint SelectObject(nint dc,nint obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(nint obj);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(nint dc);
 [DllImport("user32.dll")]static extern bool UpdateLayeredWindow(nint hwnd,nint dest,ref XY pos,ref XY size,nint src,ref XY origin,uint key,ref uint blend,uint flags);
 [DllImport("user32.dll")]static extern bool ShowWindow(nint hwnd,int cmd);
 const int Count=104;
 readonly byte[][] frames=new byte[Count][];
 readonly double dpi;
 readonly int facing;
 readonly RenderTargetBitmap buffer;
 readonly DrawingVisual visual=new();
 readonly Excursion pose=new(default,0);
 readonly Bunny artist=new(()=>false,()=>default,Brushes.MediumSlateBlue,Brushes.White,true);
 nint dc,dib,previous,pixels;
 int shown=-1;
 XY size;
 public bool Matches(double scale,int side)=>dpi==scale&&side==facing;
 public bool Visible{get;private set;}
 readonly System.Windows.Interop.HwndSourceHook mouse;
 protected override void WndProc(ref F.Message m){
  if(mouse!=null){
   bool handled=false;
   m.Result=mouse(m.HWnd,m.Msg,m.WParam,m.LParam,ref handled);
   if(handled)return;
  }
  base.WndProc(ref m);
 }
 public NapWindow(double scale,int side,System.Windows.Interop.HwndSourceHook mouse){
  this.mouse=mouse;
  dpi=scale;facing=side;
  size=new XY{x=(int)Math.Ceiling(120*scale),y=(int)Math.Ceiling(92*scale)};
  if((long)size.x*size.y*4*Count>12*1024*1024)return;
  pose.Rest(Pastime.Nap,100);pose.Facing=facing;
  buffer=new RenderTargetBitmap(size.x,size.y,96*scale,96*scale,PixelFormats.Pbgra32);
  dc=CreateCompatibleDC(0);
  if(dc==0)return;
  var info=new BitmapInfo{header=40,width=size.x,height=-size.y,planes=1,bits=32};
  dib=CreateDIBSection(dc,ref info,0,out pixels,0,0);
  if(dib==0)return;
  previous=SelectObject(dc,dib);
  if(previous==0)return;
  try{
   CreateHandle(new F.CreateParams{Style=unchecked((int)0x80000000),ExStyle=mouse==null?0x080800a8:0x08080088,
    Width=size.x,Height=size.y,Caption="RUENIT · сон"});
  }catch(System.ComponentModel.Win32Exception){Dispose();}
 }
 public bool Paint(Excursion route){
  if(Handle==0)return false;
  int i=(int)(route.Age/Bunny.NapCycle*Count)%Count;
  if(frames[i]==null){
   pose.Age=pose.Clock=Bunny.NapCycle*(1+i/(double)Count);
   using(var d=visual.RenderOpen())artist.PaintFree(d,pose,60,84);
   buffer.Clear();buffer.Render(visual);
   frames[i]=new byte[size.x*size.y*4];
   buffer.CopyPixels(frames[i],size.x*4,0);
  }
  if(shown!=i){
   Marshal.Copy(frames[i],0,pixels,frames[i].Length);shown=i;
  }
  var pos=new XY{x=(int)Math.Round(route.Feet.X-60*dpi),y=(int)Math.Round(route.Feet.Y-84*dpi)};
  var origin=new XY();
  uint blend=0x01ff0000; // AC_SRC_ALPHA, full opacity
  if(!UpdateLayeredWindow(Handle,0,ref pos,ref size,dc,ref origin,0,ref blend,2))return false;
  if(!Visible){ShowWindow(Handle,4);Visible=true;}
  return true;
 }
 public void Dispose(){
  Visible=false;
  if(Handle!=0)DestroyHandle();
  if(previous!=0)SelectObject(dc,previous);
  if(dib!=0)DeleteObject(dib);
  if(dc!=0)DeleteDC(dc);
  previous=dib=dc=0;
 }
}

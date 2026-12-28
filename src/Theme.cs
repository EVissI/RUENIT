using System;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Windows.Media;
partial class Theme {
 public JsonObject Root;
 public JsonNode Layout=>Root["layout"];
 public JsonNode Parts=>Root["components"];
 public string Get(string k)=>(string)Parts[k];
 public string[] Blocks=>Layout["blocks"].AsArray().Select(x=>(string)x).ToArray();
 public SolidColorBrush Brush(string k)=>new((Color)ColorConverter.ConvertFromString((string)Root["colors"][k]));
 public static Theme Journal()=>new(){Root=JsonSerializer.SerializeToNode(new {
  schemaVersion=1,id="journal",name="Журнал",author="RUENIT",@base="light",
  colors=new{background="#FCF2E6",foreground="#311D16",accent="#96394C",onAccent="#FFFFFF"},
  layout=new{navigation="top",blocks=new[]{"preview","controls","keyboard","stats"}},
  components=new{switches="round",keycaps="raised",mascot="accent",motion="normal"}}).AsObject()};
 static void Require(bool good){if(!good)throw new InvalidDataException();}
 static void Fields(JsonNode n,string fields)=>Require(n.AsObject().Select(x=>x.Key).Order().SequenceEqual(fields.Split(' ').Order()));
 static double L(Color c){
  double F(double x)=>x<=.04045?x/12.92:Math.Pow((x+.055)/1.055,2.4);
  return .05+.2126*F(c.R/255d)+.7152*F(c.G/255d)+.0722*F(c.B/255d);
 }
 public static Theme Parse(byte[] data){
  Require(data.Length<=32768);
  var r=JsonNode.Parse(data,documentOptions:new(){MaxDepth=5,AllowDuplicateProperties=false}).AsObject();
  Fields(r,"schemaVersion id name author base colors layout components");
  Fields(r["colors"],"background foreground accent onAccent");
  Fields(r["layout"],"navigation blocks");Fields(r["components"],"switches keycaps mascot motion");
  Require((int)r["schemaVersion"]==1&&Regex.IsMatch((string)r["id"],@"\A[a-zA-Z0-9_-]{1,48}\z"));
  foreach(var k in new[]{"name","author"})Require(Regex.IsMatch((string)r[k],@"\A[\p{L}\p{Nd} _-]{1,60}\z"));
  var t=new Theme{Root=r};
  foreach(var pair in r["colors"].AsObject())Require(Regex.IsMatch((string)pair.Value,@"\A#[0-9a-fA-F]{6}\z"));
  void Contrast(string a,string b,double min){var ratio=L(t.Brush(a).Color)/L(t.Brush(b).Color);Require(Math.Max(ratio,1/ratio)>=min);}
  Contrast("background","foreground",4.5);Contrast("accent","onAccent",4.5);Contrast("accent","background",3);
  Require((string)r["base"] is "light" or "dark"&&(string)t.Layout["navigation"] is "top" or "side" or "auto");
  var blocks=t.Blocks;
  Require(blocks.Distinct().Count()==blocks.Length&&blocks.Contains("preview")&&blocks.Contains("controls")&&blocks.All(x=>x is "keyboard" or "preview" or "controls" or "stats"));
  Require(t.Get("switches") is "round" or "square"&&t.Get("keycaps") is "flat" or "raised"&&t.Get("mascot") is "ink" or "accent"&&t.Get("motion") is "normal" or "reduced");
  return t;
 }
 public byte[] Bytes=>JsonSerializer.SerializeToUtf8Bytes(Root);
 public static void Local(string file){
  var path=Path.GetFullPath(file);
  Require(path.Length<240&&path[1]==':'&&!path[2..].Contains(':')&&new DriveInfo(path[..3]).DriveType==DriveType.Fixed);
  for(string p=path;p!=null;p=Path.GetDirectoryName(p))
   if(File.Exists(p)||Directory.Exists(p))Require(!File.GetAttributes(p).HasFlag(FileAttributes.ReparsePoint));
 }
}

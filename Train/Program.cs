using System;
using System.IO;
using System.Linq;

if(args.Length>0&&args[0]=="union"){UnionTraining.Build();return;}
if(args.Length>0&&args[0]=="policy"){
 var judge=new Repairs("data",new Language("data"),new Lexicon("data/lex.bin"));
 using var target=File.Create("artifacts/real011/policy.bin");
 foreach(string row in File.ReadLines("artifacts/real011/policy.tsv")){
  var item=row.Split('\t');
  var f=judge.PolicyFeatures(item[1],item[2],item[3]);
  if(f.Length!=33)throw new InvalidDataException();
  target.WriteByte(byte.Parse(item[0]));target.Write(f);
 }
 return;
}
if(args.Length>0&&args[0]=="styles"){StyleTraining.Build();return;}
if(args.Length>0&&args[0]=="natural"){
 NaturalTraining.Build();
 return;
}
var repairs=new Repairs("data",new Language("data"),new Lexicon("data/lex.bin"));
string root="artifacts/boost/";
using var stream=File.Create(root+"rows.bin");
int count=0,hits=0;
foreach(var batch in File.ReadLines(root+"input.tsv").Chunk(2048).AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(lines=>{
 using var output=new MemoryStream();
 int found=0;
 foreach(string line in lines){
  string[] t=line.Split('\t');
  var rows=repairs.Options(t[0],t[1],t[2],t[3],t[4]);
  if(rows.Count==1)continue;
  foreach(var row in rows){
   bool hit=row.Word==t[5];
   if(hit)found++;
   if(row.X.Length!=Repairs.Width)throw new InvalidDataException();
   output.WriteByte((byte)(hit?1:0));output.Write(row.X);
  }
 }
 return (data:output.ToArray(),found,n:lines.Length);
})){
 stream.Write(batch.data);count+=batch.n;hits+=batch.found;
 if(count%204800==0)Console.WriteLine(count);
}
Console.WriteLine($"queries {count}, matched {hits}, rows {stream.Length/(Repairs.Width+1)}");

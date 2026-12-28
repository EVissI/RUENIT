using System;
using System.Linq;
using System.IO;
static class UnionTraining {
 public static void Build(){
  string path="artifacts/real012/";
  var model=new Repairs("data",new Language("data"),new Lexicon("data/lex.bin"));
  using var file=File.Create(path+"features.bin");
  int count=0;
  foreach(var block in File.ReadLines(path+"train.tsv").Chunk(512).AsParallel().AsOrdered().WithDegreeOfParallelism(5).Select(lines=>{
    using var bytes=new MemoryStream();
    foreach(string row in lines){
     var t=row.Split('\t');
     var list=model.Union(t[0],t[1],t[2],t[3],t[4]);
     if(list.Count<2)continue;
     int k=0;
     foreach(var item in list){
      if(k++>10&&item.Word!=t[5]&&k%6!=0)continue;
      bytes.WriteByte((byte)(item.Word==t[5]?1:0));
      bytes.Write(item.Features);
     }
    }
    return (raw:bytes.ToArray(),n:lines.Length);
  })){
   file.Write(block.raw);count+=block.n;
   if(count%51200==0)Console.WriteLine(count);
  }
  Console.WriteLine($"{count} inputs, {file.Length/68} candidates");
 }
}

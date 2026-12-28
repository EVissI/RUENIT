using System;
using System.IO;
using System.Linq;
internal static class NaturalTraining {
 internal static void Build(){
  string path="artifacts/real010/";
  var lex=new Lexicon("data/lex.bin");
  NearIndex.Build(lex,"data/near.bin");
  var repairs=new Repairs("data",new Language("data"),lex);
  using var file=File.Create(path+"features.bin");
  int count=0,found=0;
  foreach(var block in File.ReadLines(path+"train.tsv").Chunk(512).AsParallel().AsOrdered().WithDegreeOfParallelism(6).Select(lines=>{
    int hits=0;
    using var bytes=new MemoryStream();
    foreach(string row in lines){
     var t=row.Split('\t');
     if(t.Length!=6||t[2].Length is <3 or >17)continue;
     var list=repairs.Alternatives(t[0],t[1],t[2],t[3],t[4]);
     foreach(var item in list){
      bool right=item.Word==t[5];
      if(right)hits++;
      if(item.Features.Length!=45)throw new InvalidDataException();
      bytes.WriteByte((byte)(right?1:0));
      bytes.Write(item.Features);
     }
    }
    return (raw:bytes.ToArray(),n:lines.Length,hits);
  })){
   file.Write(block.raw);count+=block.n;found+=block.hits;
   if(count%25600==0)Console.WriteLine($"{count} input, {found} matches");
  }
  Console.WriteLine($"{count} total, {found} hits, {file.Length/46} rows");
 }
}

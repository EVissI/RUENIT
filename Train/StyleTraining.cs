using System;
using System.IO;
using System.Text.Json;

internal static class StyleTraining {
 internal static void Build(){
  const string root="artifacts/real011/";
  using var f=File.Create(root+"styles.bin");
  int count=0;
  foreach(string line in File.ReadLines(root+"train.jsonl")){
   string[] r=JsonSerializer.Deserialize<string[]>(line);
   var s=new Scene();
   string[] tokens=r[1].Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
   for(int i=0;i<tokens.Length;i++){
    string word=tokens[i];
    char end=".,!?;:".Contains(word[^1])?word[^1]:' ';
    if(end!=' ')word=word[..^1];
    if(word=="")continue;
    s.Add(Scene.Cues(word,end,false));
    if(i==tokens.Length-1||i is 3 or 9 or 16){
     f.WriteByte(byte.Parse(r[0]));f.Write(s.Features);count++;
    }
    if(i==47)break;
   }
  }
  Console.WriteLine($"{count} labelled windows");
 }
}

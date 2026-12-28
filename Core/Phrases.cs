using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

// Short-context counts with additive smoothing and backoff to the last word.
internal sealed class Phrases {
 readonly Dictionary<string,Dictionary<string,int>> counts=new();
 readonly Dictionary<string,string> splits=new();
 readonly Dictionary<string,string> omissions=new();
 readonly HashSet<string> fragments=new();
 public Phrases(IEnumerable<string> lines){
  foreach(string line in lines){
   var words=line.Split(' ',StringSplitOptions.RemoveEmptyEntries);
   for(int i=1;i<words.Length;i++){
    Add(words[i-1],words[i]);
    if(i>1)Add(words[i-2]+" "+words[i-1],words[i]);
   }
   for(int i=0;i<words.Length;i++)for(int j=i+2;j<=words.Length;j++){
    string phrase=string.Join(" ",words,i,j-i);
    string key=phrase.Replace(" ","");
    if(key.Length>=5&&key.Length<=32){
     if(!splits.TryAdd(key,phrase)&&splits[key]!=phrase)splits[key]="";
    }
   }
   foreach(string word in words){
    if(word.Length<4)continue;
    for(int i=1;i<word.Length;i++){
     if(!"аеёиоуыэюяaeiou".Contains(word[i]))continue;
     Register(word.Remove(i,1),word);
     for(int j=i+1;j<word.Length;j++)
      if("аеёиоуыэюяaeiou".Contains(word[j]))Register(word.Remove(j,1).Remove(i,1),word);
    }
   }
   foreach(string word in words)
    if(word.Length>=5)for(int j=2;j<=word.Length-2;j++)fragments.Add(word[..j]+" "+word[j..]);
  }
 }
 void Register(string key,string word){
  if(!omissions.TryAdd(key,word)&&omissions[key]!=word)omissions[key]="";
 }
 public string Complete(string key)=>omissions.GetValueOrDefault(key,"");
 void Add(string prefix,string word){
  if(!counts.TryGetValue(prefix,out var next))counts[prefix]=next=new();
  next[word]=next.GetValueOrDefault(word)+1;
 }
 public int Bonus(string context,string previous,string word){
  if(context.Length>previous.Length&&counts.TryGetValue(context,out var tri)&&tri.ContainsKey(word))
   return Weight(tri,word,88);
  if(counts.TryGetValue(previous,out var bi)&&bi.ContainsKey(word))return Weight(bi,word,56);
  return 0;
 }
 static int Weight(Dictionary<string,int> group,string word,int max){
  double probability=(group[word]+.5)/(group.Values.Sum()+.5*group.Count);
  return Math.Max(12,max+(int)(11*Math.Log(probability)));
 }
 public string Split(string word)=>splits.GetValueOrDefault(word,"");
 public bool Join(string left,string right)=>fragments.Contains(left+" "+right);
 public static string Context(string text)=>Regex.Match(text,@"(?:^|\s)((?:\p{L}+ ){0,6}\p{L}+) $").Groups[1].Value.ToLowerInvariant();
 public static string Restore(string word,string raw)=>raw==raw.ToUpperInvariant()?word.ToUpperInvariant():
  char.IsUpper(raw[0])?char.ToUpperInvariant(word[0])+word[1..]:word;
 public static string Homoglyphs(string word){
  const string en="aceopxykmtbh",ru="асеорхукмтвн";
  int latin=word.Count(c=>c<='z');
  if(latin==0||latin==word.Length||Math.Min(latin,word.Length-latin)>2||word.Length<5)return word;
  var from=latin<=2?en:ru;var to=latin<=2?ru:en;
  for(int i=0;i<from.Length;i++)word=word.Replace(from[i],to[i]);
  return word;
 }
 public static string Shift(string w,int delta){
  string keyboard=w[0]<='z'?Engine.En:Engine.Ru;
  Span<char> s=stackalloc char[w.Length];
  for(int j=0;j<w.Length;j++){
   int pos=keyboard.IndexOf(w[j]);
   if(pos<0||pos==32||delta<0&&pos is 0 or 12 or 23||delta>0&&pos is 11 or 22 or 31)return w;
   s[j]=keyboard[pos+delta];
  }
  return new(s);
 }
}

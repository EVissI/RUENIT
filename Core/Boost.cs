using System;
using System.IO;
using System.Linq;

internal sealed partial class Repairs {
 readonly Forest forest;
 sealed class Forest {
  readonly int[] roots;
  readonly record struct Node(int Column,int Cut,int Right,float Value);
  readonly Node[] nodes;
  public Forest(string path,int width=Width){
   using var input=new BinaryReader(File.OpenRead(path));
   if(input.ReadUInt32()!=0x31544252||input.ReadInt32()!=width)throw new InvalidDataException();
   int count=input.ReadInt32(),size=input.ReadInt32();
   if(count is <1 or >512||size is <1 or >100000||input.BaseStream.Length!=16+4*count+16*size)
    throw new InvalidDataException();
   roots=new int[count];nodes=new Node[size];
   for(int i=0;i<count;i++){
    roots[i]=input.ReadInt32();
    if((uint)roots[i]>=size)throw new InvalidDataException();
   }
   for(int i=0;i<size;i++){
    Node node=new(input.ReadInt32(),input.ReadInt32(),input.ReadInt32(),input.ReadSingle());
    if(node.Column < -1||node.Column>=width||node.Column>=0&&(node.Right<=i||node.Right>=size)||!float.IsFinite(node.Value))
     throw new InvalidDataException();
    nodes[i]=node;
   }
  }
  public double Score(byte[] features){
   double sum=0;
   foreach(int root in roots){
    int i=root;
    while(nodes[i].Column>=0){
     ref readonly var node=ref nodes[i];
     i=features[node.Column]<=node.Cut?i+1:node.Right;
    }
    sum+=nodes[i].Value;
   }
   return sum;
  }
 }
 public string Pick(string left,string prev,string w,string right,string after,string fallback,Profile p,TopicMemory memory,bool requireTopic){
  var rows=Options(left,prev,w,right,after);
  if(rows.Count==1){
   if(requireTopic)return fallback;
   if(w==fallback&&w[0]>'z'&&w.Length>=7&&right==""&&lex.Lookup(w)<-1&&
     !grammar.Valid(w)&&!grammar.WithYo(w)&&!Attested(w)&&Typical(w)==0)
    return grammar.RecoverDouble(w);
   return fallback;
  }
  if(fallback!=w&&Spelling.Agreement(prev,fallback)>=26)return fallback;
  bool useTopic=memory!=null&&lex.Lookup(w)<0&&!grammar.Valid(w)&&!grammar.English(w)&&!Attested(w);
  int support=0,alternative=0;
  var original=useTopic?topics.Identity(w).family:0;
  // If two candidate families were both discussed, prefer the one
  // repeated in the newest sentence or paragraph.
  int focus=0;
  if(useTopic&&memory.HasRepeats){
   foreach(var row in rows)
    if(row.X[2]==Omitted&&row.X[8]>2)
     focus=Math.Max(focus,memory.Focus(topics.Identity(row.Word).family));
  }
  Choice first=null;
  double top=double.NegativeInfinity,second=top;
  foreach(var row in rows){
   double score=forest.Score(row.X)+p.Preference(w,row.Word)*.08;
   int boost=0;
   if(useTopic&&row.Word!=w&&row.Word.Length>=4&&row.X[8]>2){
    var (family,id)=topics.Identity(row.Word);
    int exact=memory.Exact(id);
    if(family!=original&&row.X[18]>=64&&row.X[19]>=64&&memory.Focus(family)>=focus)
     boost=topics.Support(memory,family,exact);
    if(boost>=6){
     // Strong evidence may outweigh the much higher corpus frequency
     // of a different noun with the same missing letter pattern.
     bool omission=row.X[2]==Omitted;
     if(omission&&boost>=9&&exact<4){
      foreach(var other in rows)
       if(other!=row&&other.X[2]==Omitted&&other.X[8]>2&&topics.Identity(other.Word).family==family){
        // Context identifies a lemma but cannot choose its grammatical ending.
        omission=false;break;
       }
     }
     score+=omission&&boost>=9?Math.Min(13,8.5+(boost-9)*.42):Math.Min(3,boost*.24);
    }
   }
   if(score>top){
    alternative=Math.Max(alternative,support);support=boost;
    second=top;top=score;first=row;
   }else if(score>second){second=score;alternative=Math.Max(alternative,boost);}
   else alternative=Math.Max(alternative,boost);
  }
  if(support>=9&&support-alternative>=4&&top-second>=1.15&&first.X[2]==Omitted)return first.Word;
  if(requireTopic&&support<9)return fallback;
  bool revision=right.Length>0&&fallback!=w;
  if(revision){
   if(top<.9||top-second<1.6||first.Word==w||first.X[14]+first.X[17]+first.X[23]==0&&first.X[19]<=64)return fallback;
  }
  if(!revision&&prev.Length>0&&fallback!=w&&rows.Any(row=>row.Word==fallback)){
   if(first.Word==w&&top>1.7&&rows[0].X[12]!=0)return w;
   if(top<.68&&top-second<1.25&&w.Length>=4)return w;
  }
  if(first.Word==w||first.Word==fallback)return fallback;
  if(first.X[8]<=1&&first.X[12]==0&&first.X[9]+first.X[10]==0&&fallback!=w)return fallback;
  bool known=rows[0].X[27]>=2||rows[0].X[12]!=0;
  bool shortWord=w.Length<=4;
  double threshold=known?4:shortWord?1.55:.88;
  if(!known&&w.Length>=5&&first.X[12]!=0&&first.X[2]==Double)threshold=.63;
  if(fallback!=w)threshold=.05;
  if(top<threshold||top-second<(known?3:1.04)||first.Word.Length<3)return fallback;
  if(w.Length==3&&first.Word.Length<4)return fallback;
  return first.Word;
 }
}

public partial class Engine {
 static bool Plain(string s){
  if(s.Length==0)return false;
  bool ru=s[0]>'z';
  foreach(char c in s)if(!char.IsLower(c)||Lexicon.Code(c)==255||(c>'z')!=ru)return false;
  return true;
 }
 bool Eligible(string w,Profile p)=>w.Length is >=3 and <=17&&Plain(w)&&!Protected(p,w)&&
  !terms.Contains(w)&&!colloquial.Contains(w)&&!fused.ContainsKey(w);
 // Reconsider unresolved input after one or two new words. Changes are a
 // single verified suffix so F8 restores exactly what the editor contained.
 internal Change Boost(string text,Profile p,Change baseline,string prior,TopicMemory memory){
  if(!p.Spell||p.Strength!=1||text.Length<4||!" .,?!;:".Contains(text[^1])||
     baseline!=null&&baseline.Language!="")return baseline;
  char tail=text[^1];
  var tokens=text[..^1].Split(' ');
  int last=tokens.Length-1;
  string current=tokens[last];
  if(!Plain(current)||Protected(p,current)||terms.Contains(current)||colloquial.Contains(current))return baseline;
  if(baseline!=null&&(baseline.Before!=current+tail||!Plain(baseline.After[..^1])||
     Protected(p,baseline.After[..^1])||colloquial.Contains(baseline.After[..^1])))return baseline;
  tokens[last]=baseline?.After[..^1]??current;
  int start=text.Length-1,changed=-1;
  string At(int i){
   if(i<0||i>last)return "";
   string word=tokens[i].ToLowerInvariant();
   return Plain(tokens[i])&&(word[0]>'z')==(current[0]>'z')?word:"";
  }
  for(int i=last;i>=0&&i>=last-2;i--){
   string w=i==last?current:tokens[i];
   start-=w.Length;
   bool revision=i==last-1&&prior.Length>0;
   if(revision)w=prior;
   if(!Plain(w)||(w[0]>'z')!=(current[0]>'z')||Protected(p,w)||terms.Contains(w)||colloquial.Contains(w))break;
   string fallback=tokens[i],prev=At(i-1),right=At(i+1);
   if(revision&&PastPlural(text[..start],fallback)){start--;continue;}
   if(fallback!=w&&prev!=""&&model.Bonus(At(i-2)+" "+prev,prev,fallback)>0){start--;continue;}
   bool requireTopic=last==0&&w.Length>=7||prev==""&&right==""&&w.Length<5;
   if(last==0&&w.Length>=7&&memory==null)return baseline;
   if(prev==""&&right==""&&fallback!=w&&fallback.Length==w.Length+1&&
      Enumerable.Range(1,fallback.Length-1).Any(j=>fallback[j]==fallback[j-1]&&fallback.Remove(j,1)==w))return baseline;
   if(fallback!=w&&i>0&&tokens[i-1].Length>0&&char.IsUpper(tokens[i-1][0])&&
     corpus.Rank("",tokens[i-1].ToLowerInvariant(),tokens[i-1].ToLowerInvariant(),fallback)>=34){start--;continue;}
   if(Eligible(w,p)&&(prev!=""||right!=""||w.Length>=5||memory!=null&&i==last)&&
      (fallback!=w||words.Lookup(w)<4500&&repairs.Typical(w)<52&&!corpus.English(w)&&!corpus.WithYo(w))&&
      (i==last||revision||words.Lookup(w)<120&&repairs.Usage(w)<16)&&
      !(w.Length>=5&&w[0]==w[^1]&&(w[1]==w[0]||w[^2]==w[0]))){
    string pick=repairs.Pick(prev==""?"":At(i-2),prev,w,right,At(i+2),fallback,p,i==last||revision?memory:null,requireTopic);
    if(revision&&pick!=fallback&&fallback!=w&&repairs.Together(pick,right)<=repairs.Together(fallback,right)&&
       corpus.Agreement(pick,right)<=corpus.Agreement(fallback,right)){
     var decision=repairs.Select(At(i-2),prev,w,right,"",fallback,p);
     if(decision.Word==fallback&&decision.Score>.1)pick=fallback;
    }
    if(pick!=fallback&&!Protected(p,pick)&&!colloquial.Contains(pick)&&!terms.Contains(pick)){
     tokens[i]=pick;changed=start;
    }
   }
   start--;
  }
  if(changed<0)return baseline;
  string result=string.Join(' ',tokens)+tail;
  return result==text?null:new(text[changed..],result[changed..]);
 }
}

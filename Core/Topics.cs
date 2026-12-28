using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

// Immutable tables indexed by the exact word positions from lex.bin.
internal sealed class TopicMap {
 const int Mask=(1<<20)-1;
 readonly byte[] bytes;
 readonly int size,count;
 readonly Lexicon lex;
 ReadOnlySpan<int> Data=>MemoryMarshal.Cast<byte,int>(bytes.AsSpan(48));
 public TopicMap(string dir,Lexicon lex){
  this.lex=lex;
  bytes=File.ReadAllBytes(Path.Combine(dir,"topics.bin"));
  using var file=File.OpenRead(Path.Combine(dir,"lex.bin"));
  using var index=lex.Open();
  if(bytes.Length<48||!bytes.AsSpan(0,4).SequenceEqual("TPC1"u8)||
     !bytes.AsSpan(16,32).SequenceEqual(SHA256.HashData(file)))
   throw new InvalidDataException("topics.bin");
  size=BitConverter.ToInt32(bytes,4);
  count=BitConverter.ToInt32(bytes,8);
  int edges=BitConverter.ToInt32(bytes,12);
  if(size!=index.Size||count<1||count>Mask||edges<0||
     bytes.Length!=48+4L*(size+count+2L+edges))throw new InvalidDataException("topics.bin");
  var data=Data;
  for(int i=0;i<size;i++)if((data[i]&Mask)>count)throw new InvalidDataException();
  for(int i=size;i<=size+count;i++)
   if(data[i]<0||data[i+1]<data[i]||data[i+1]>edges||data[i+1]-data[i]>48)throw new InvalidDataException();
 }
 public (int family,int exact) Identity(string w){
  using var index=lex.Open();
  int id=index.Find(w);
  return id<0?(0,0):(Data[id]&Mask,id+1);
 }
 public int Support(TopicMemory memory,int id,int exact){
  if(id==0)return 0;
  int score=memory.Weight(id)+exact;
  var data=Data;
  int start=data[size+id],end=data[size+id+1];
  int best=0,next=0,third=0;
  foreach(int item in data.Slice(size+count+2+start,end-start)){
   int strength=memory.Recent(item&Mask);
   if(strength==0)continue;
   int weight=(item>>20)*strength/4;
   if(weight>best){third=next;next=best;best=weight;}
   else if(weight>next){third=next;next=weight;}
   else third=Math.Max(third,weight);
  }
  // An isolated association never suffices.
  return score+(next>=4?(best+next+third)/2:score>=4&&best>=9?5:0);
 }
 // A different but valid noun is a suggestion only. Require a matching
 // grammatical form, repeated mentions, and an unambiguous alternative.
 public string Rival(TopicMemory memory,string word){
  if(!memory.HasRepeats||word.Length is <3 or >12)return null;
  using var index=lex.Open();
  int at=index.Find(word);
  if(at<0)return null;
  var data=Data;
  int entry=data[at],form=entry&~Mask,original=entry&Mask;
  if(form==0||memory.Weight(original)>0)return null;
  Span<char> t=stackalloc char[word.Length];
  word.CopyTo(t);
  string answer=null;
  int best=0,runner=0;
  for(int i=0;i<t.Length;i++){
   foreach(char c in word[0]>'z'?Engine.Ru:Engine.En){
    if(c==word[i]||!char.IsLetter(c))continue;
    t[i]=c;
    int id=index.Find(t);
    if(id<0||(data[id]&form)==0)continue;
    int family=data[id]&Mask;
    if(memory.Count(family)<2)continue;
    int score=memory.Weight(family);
    if(score>best){
     runner=best;best=score;answer=t.ToString();
    }else runner=Math.Max(runner,score);
   }
   t[i]=word[i];
  }
  return best>=10&&best-runner>=5?answer:null;
 }
}

// Counts only dictionary families. Each block is an unordered multiset.
// Expire entire blocks early so no window can exceed its word budget.
internal sealed class TopicMemory {
 sealed class Window(int blockLength,int blocks){
  readonly Dictionary<int,int> totals=new();
  readonly Dictionary<int,int>[] groups=new Dictionary<int,int>[blocks];
  int block,used;
  public int Count(int id)=>totals.GetValueOrDefault(id);
  public int Repeated{get;private set;}
  public void Add(int id){
   if(used==blockLength){
    block=(block+1)%blocks;used=0;
    var expired=groups[block];
    if(expired!=null){
     foreach(var pair in expired){
      int old=totals[pair.Key],remaining=old-pair.Value;
      if(old>=2&&remaining<2)Repeated--;
      if(remaining==0)totals.Remove(pair.Key);
      else totals[pair.Key]=remaining;
     }
     expired.Clear();
    }
   }
   used++;
   if(id==0)return;
   var current=groups[block]??=new();
   current[id]=current.GetValueOrDefault(id)+1;
   int count=Count(id)+1;
   if(count==2)Repeated++;
   totals[id]=count;
  }
  public void Clear(){
   foreach(var group in groups)group?.Clear();
   totals.Clear();used=block=Repeated=0;
  }
 }
 readonly Window sentence=new(5,6),paragraph=new(15,10),document=new(100,15),forms=new(100,15);
 readonly int[] localNames=new int[32];
 int position;
 public void NoteName(string name){
  int hash=StringComparer.OrdinalIgnoreCase.GetHashCode(name);
  if(hash!=0){localNames[position]=hash;position=(position+1)%localNames.Length;}
 }
 public bool Recognized(string name){
  int hash=StringComparer.OrdinalIgnoreCase.GetHashCode(name);
  return hash!=0&&Array.IndexOf(localNames,hash)>=0;
 }
 public bool HasRepeats=>document.Repeated!=0;
 public int Count(int id)=>document.Count(id);
 public int Exact(int id)=>Math.Min(2,forms.Count(id))*2;
 public int Focus(int id)=>sentence.Count(id)>=2?2:paragraph.Count(id)>=2?1:0;
 public int Recent(int id)=>sentence.Count(id)>0?4:paragraph.Count(id)>0?3:0;
 public int Weight(int id){
  int n=Count(id);
  if(n==0)return 0;
  int p=paragraph.Count(id);
  return (n>=2?9:2)+Math.Min(p,2)*2+Math.Min(sentence.Count(id),2)*2;
 }
 (int family,int exact) pending;
 bool ready,sentenceEnd;
 public void Save((int family,int exact) id){pending=id;ready=true;}
 public void Step(){
  if(!ready)return;
  sentence.Add(pending.family);paragraph.Add(pending.family);document.Add(pending.family);forms.Add(pending.exact);
  ready=false;pending=default;
  if(sentenceEnd){sentence.Clear();sentenceEnd=false;}
 }
 public void FinishSentence(){if(ready)sentenceEnd=true;else sentence.Clear();}
 public void FinishParagraph(){Step();sentence.Clear();paragraph.Clear();}
}

internal sealed partial class Repairs {
 internal readonly TopicMap topics;
}

public partial class Engine {
 internal (int,int) TopicId(string raw,Profile p){
  if(raw.Length is <3 or >24)return default;
  string word=raw.ToLowerInvariant();
  if(!Plain(word)||Protected(p,word)||colloquial.Contains(word)||raw[1..]!=word[1..])return default;
  return repairs.topics.Identity(word);
 }
 internal Change TopicHint(string context,Profile p,TopicMemory memory){
  if(memory==null||!p.Topics||!p.Hints||!p.Spell||p.Pause||p.Strength!=1||context.Length<4)return null;
  int at=context.LastIndexOf(' ',context.Length-2)+1;
  string word=context[at..^1];
  if(!Eligible(word,p)||words.Lookup(word)<0)return null;
  string rival=repairs.topics.Rival(memory,word);
  return rival!=null&&Eligible(rival,p)&&words.Lookup(rival)>0?new(word+context[^1],rival+context[^1]):null;
 }
}

public partial class Session {
 TopicMemory memory;
 long topicUntil;
 static bool Enabled(Profile p)=>p.Topics&&p.Spell&&!p.Pause&&p.Strength==1;
 public void CheckTopics(Profile p,long now){
  if(!Enabled(p)||now>=topicUntil)memory=null;
 }
 void BeforeInput(Profile p,long now){
  CheckTopics(p,now);
  if(!Enabled(p))return;
  topicUntil=now+15000;
  memory?.Step();
 }
 void Remember(Profile p,char c){
  if(!Enabled(p)||!" .,?!;:".Contains(c)||context.Length<2)return;
  int at=context.LastIndexOf(' ',context.Length-2)+1;
  var raw=context[at..^1];
  if(raw.Length>0&&char.IsLetter(raw[^1])){
   memory??=new();
   if(Last==null&&raw.Length>=4&&char.IsUpper(raw[0])&&raw.All(char.IsLetter))memory.NoteName(raw);
   memory.Save(Last==null?engine.TopicId(raw,p):default);
  }
  if(".?!".Contains(c))memory?.FinishSentence();
 }
 public void NewLine(Profile p,long now,bool allowed){
  if(!allowed||p.Pause){Clear();return;}
  Observe(p,now,'\n');scene?.NextLine();
  if(!Enabled(p)){var keep=scene;Clear();scene=keep;return;}
  BeforeInput(p,now);
  string raw=context[(context.LastIndexOf(' ')+1)..];
  if(raw.Length!=0&&char.IsLetter(raw[^1])){
   memory??=new();
   memory.Save(engine.TopicId(raw,p));
  }
  memory?.FinishParagraph();
  context=fragment="";Last=Hint=pendingHint=null;
 }
 Change Suggestion(Profile p){
  if(literal)return null;
  if(context.Length>1&&memory!=null&&memory.Recognized(context[(context.LastIndexOf(' ',context.Length-2)+1)..^1]))return null;
  return engine.TopicHint(context,p,memory)??engine.Suggest(context,p)??engine.Pending(context,p,pendingHint);
 }
}

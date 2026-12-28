using System;
using System.IO;
using System.Linq;
using System.Numerics;

[Flags]
public enum WritingMode { None=0, Chat=1, Game=2, Formal=4, Code=8, Prose=16, Emotion=32, Mixed=64, Fast=128 }
public enum FieldKind { Sample, Note, Pad }
public enum RabbitAct { Normal, Chase=4, Nerves, Coffee, Overwhelmed }
public partial class Profile {
 public bool Scenarios{get;set;}=true;
}

// Only the last 24 sets of numeric cues live here. No word, key log or wall clock history.
internal sealed class Scene {
 internal const int Width=20;
 readonly uint[] ring=new uint[24];
 readonly byte[] totals=new byte[Width];
 readonly byte[] score=new byte[8];
 int cursor,size,quick,strokes,corrections,backtracks,declines;
 long last,expires;
 public bool Expired(long at)=>at>=expires;
 public int Score(WritingMode mode)=>score[BitOperations.TrailingZeroCount((uint)mode)];
 public int Words=>size;
 bool lineStart=true,command,inline;
 public bool Literal=>command||inline;
 public void NextLine(){command=false;inline=false;lineStart=true;}
 public void Token(string raw,char end){
  if(lineStart&&end==' '&&raw is "git" or "npm" or "pip" or "dotnet" or "python" or "node" or "cargo" or "yarn" or "pnpm")command=true;
  if(end==' ')lineStart=false;
 }
 public int Caution=>Math.Min(3,declines);
 public void Back(){backtracks=Math.Min(backtracks+1,6);}
 public void Corrected(){corrections=Math.Min(corrections+3,15);}
 public void Returned(long now,int count){expires=now+15000;declines=count;}
 public void Key(char c,long at){
  if(last!=0&&at>last&&at-last<1500&&char.IsLetterOrDigit(c)){
   quick=Math.Clamp(quick+(at-last<66?2:-1),0,24);
   strokes=Math.Min(64,strokes+1);
  }
  if(c=='`')inline=!inline;
  last=at;expires=at+15000;
 }
 internal static bool IsGame(string w)=>w is "gg" or "wp" or "afk" or "glhf" or "fps" or "mmr" or "raid" or "raids" or
  "nerf" or "buff" or "gank" or "noob" or "respawn" or "dota" or "ranked" or "matchmaking" or "gameplay" or "pvp" or "pve" or "xp" or
  "tank" or "hp" or "mana" or "loot" or "guild" or "healer" or "mobs" or "boss" or "cooldown" or "esports" or "dps" or "spawn" or
  "гг" or "вп" or "глхф" or "афк" or "фпс" or "пинг" or "рейд" or "рейда" or "рейде" or "танк" or "танка" or "хил" or "хила" or "лут" or
  "ганк" or "ульт" or "ульта" or "ульту" or "баф" or "нерф" or "мана" or "босс" or "босса" or "катка" or "катку" or "матчмейкинг" or
  "зарейджу" or "скилл" or "мид" or "миде" or "спавн" or "дота" or "доту" or "пати" or "нуб" or "квест" or "хп" or "мобы" or "лвл" or "тиммейт";
 internal static bool Slang(string w)=>w is "лол" or "кек" or "щас" or "чё" or "че" or "чо" or "спс" or "пж" or "имхо" or "ваще" or
  "чел" or "блин" or "чет" or "чёт" or "ага" or "ок" or "прив" or "норм" or "рофл" or "плиз" or "мб" or "хз" or "оч" or "лан" or "збс" or "кста" or
  "lol" or "lmao" or "haha" or "omg" or "idk" or "brb" or "nah" or "yep" or "btw" or "thx" or "pls" or "ur" or "imho" or "tbh" or "gonna" or "wanna" or "wtf" or "rn";
 internal static bool Symbol(string s){
  bool lower=false;
  foreach(char c in s){
   if(lower&&char.IsUpper(c)||"_=\\/\u0060{}[]<>@#$|~".Contains(c)||char.IsDigit(c))return true;
   lower|=char.IsLower(c);
  }
  return s.Contains("()")||s.StartsWith("--",StringComparison.Ordinal);
 }
 internal static bool Coding(string w)=>w is "def" or "public" or "void" or "function" or "class" or "const" or "var" or "return" or "async" or "await" or "git" or "npm" or "pip" or "sql" or "html" or "css" or "sdk" or "api" or "json" or "python" or "javascript" or "docker" or "linux" or "коммит" or "коде" or "функция" or "сервер" or "баг" or "деплой" or "крашится" or "скрипт" or "компилятор" or "метод" or "переменная";
 internal static uint Cues(string raw,char end,bool strong){
  string w=raw.Trim('(',')','«','»','"','.',',',':','!','?',';','\'').ToLowerInvariant();
  bool ru=false,en=false,shout=w.Length>=3,stretch=false,emoji=false,letter=false,num=false;
  for(int i=0;i<raw.Length;i++){
   char c=raw[i];ru|=c is >= 'А' and <= 'я' or 'ё' or 'Ё';en|=c is >= 'A' and <= 'Z' or >= 'a' and <= 'z';
   shout&=!char.IsLower(c);letter|=char.IsLetter(c);num|=char.IsDigit(c);
   emoji|=char.IsSurrogate(c)||c is '♥' or '❤' or '☺';
   stretch|=i>=2&&c==raw[i-1]&&c==raw[i-2]&&char.IsLetter(c);
  }
  uint f=0;
  void Mark(int bit,bool value){if(value)f|=1u<<bit;}
  Mark(0,true);Mark(1,ru);Mark(2,en);Mark(3,letter&&w.Length>=7);
  Mark(4,w.Length<=3);Mark(5,letter&&shout);Mark(6,emoji||stretch||strong||raw.Contains("!!")||raw.Contains("??"));
  Mark(7,end is '!' or '?');Mark(8,Slang(w));Mark(9,IsGame(w));Mark(10,Coding(w));
  Mark(11,Symbol(raw)&&(!num||letter)||raw.Contains("()"));
  Mark(12,w is "regards" or "sincerely" or "dear" or "invoice" or "attached" or "agreement" or "contract" or "payment" or "kindly" or "request" or "meeting" or "enclosed" or "deadline" or
   "прошу" or "коллеги" or "уважаемые" or "уважаемый" or "уважаемая" or "добрый" or "направляю" or "направляем" or "договор" or "согласование" or "документы" or "вложении" or "оплату" or "счёт" or "счет" or "заявку" or "заявление" or "подтвердите" or "предоставить" or "уважением");
  Mark(13,w is "hi" or "hey" or "hello" or "yeah" or "guys" or "dude" or "you" or "привет" or "слушай" or "давай" or "тебе" or "ты" or "бро" or "ну" or "короче");
  Mark(14,end is '.' or ',' or ';');Mark(15,w is "however" or "according" or "research" or "analysis" or "data" or "during" or "although" or "therefore" or "также" or "однако" or "таким" or "образом" or "данных" or "исследования" or "является" or "которые" or "между" or "поэтому");
  Mark(16,raw.Length>0&&char.IsUpper(raw[0]));Mark(17,num);Mark(18,raw.Contains('(')||raw.Contains(')'));Mark(19,letter);
  return f;
 }
 internal void Add(uint bits){
  if((cursor+1)%4==0)declines=Math.Max(0,declines-1);
  uint old=ring[cursor];ring[cursor]=bits;cursor=(cursor+1)%ring.Length;size=Math.Min(size+1,24);
  for(int i=0;i<totals.Length;i++)totals[i]=(byte)(totals[i]+(int)((bits>>i)&1)-(int)((old>>i)&1));
 }
 internal byte[] Features=>totals;
 internal void Boundary(string raw,char end,Engine engine,FieldKind field,WritingMode? known){
  if(raw.Length==0)return;
  var cues=Cues(raw,end,engine.IsStrongWord(raw));
  Add(cues);
  if(cursor%4==0)backtracks=Math.Max(0,backtracks-1);
  corrections=Math.Max(0,corrections-1);
  var v=totals;
  for(int i=0;i<8;i++){
   int strength=i switch{
    0=>Math.Min(98,66*v[8]+33*v[13]+35*v[6]),
    1=>Math.Min(99,73*v[9]),
    2=>Math.Min(99,72*v[12]),
    3=>Math.Min(99,71*v[10]+43*v[11]+16*v[18]),
    4=>Math.Min(98,Math.Max(0,size-6)*4+v[3]*3+v[15]*18+(field==FieldKind.Note?7:0)),
    5=>Math.Min(100,v[6]*72+v[7]*18+Math.Max(0,v[5]-1)*22),
    6=>v[1]>0&&v[2]>0?Math.Min(99,57+16*Math.Min((int)v[1],v[2])):0,
    _=>strokes>=6?Math.Min(100,quick*5+backtracks*5):0
   };
   if(i<5&&known==null){
    int learned=engine.Style(i,v);
    int prior=field==FieldKind.Pad&&i==3?5:field==FieldKind.Note&&i==4?4:0;
    strength=Math.Min(100,Math.Max(strength,learned*Math.Min(10,size)/13)+prior);
   }
   score[i]=(byte)(known.HasValue?(((int)known.Value&(1<<i))!=0?100:0):
     Math.Max(strength,(score[i]*3+strength)/4));
  }
 }
 public WritingMode Active{
  get{
   int bits=0;for(int i=0;i<8;i++)if(score[i]>=55)bits|=1<<i;
   return (WritingMode)bits;
  }
 }
 public RabbitAct Act{
  get{
   if(corrections>=6||declines>=2||backtracks>=5)return RabbitAct.Overwhelmed;
   if(score[5]>=64)return RabbitAct.Nerves;
   if(score[7]>=74)return RabbitAct.Chase;
   return size>=20?RabbitAct.Coffee:RabbitAct.Normal;
  }
 }
}
internal sealed partial class Repairs {
 readonly Forest[] styles=new Forest[5];
 void LoadStyles(string dir){
#if !TRAIN
  for(int i=0;i<5;i++)styles[i]=new(Path.Combine(dir,"style"+i+".bin"),Scene.Width);
#endif
 }
 internal int Style(int id,byte[] features)=>(int)(100/(1+Math.Exp(-styles[id].Score(features))));
}
public partial class Engine {
 internal int Style(int id,byte[] features)=>repairs.Style(id,features);
}
public partial class Session {
 Scene scene;
 public FieldKind Field{get;set;}
 public WritingMode? Preset{get;set;}
 public WritingMode Modes=>scene?.Active??WritingMode.None;
 bool reactions;
 public RabbitAct Act=>reactions?scene?.Act??RabbitAct.Normal:RabbitAct.Normal;
 internal void Observe(Profile p,long now,char c){
  reactions=p.Scenarios;
  if(!p.Spell||p.Strength!=1||p.Pause){scene=null;return;}
  if(scene==null||scene.Expired(now))scene=new Scene();
  scene.Key(c,now);
  if(!" .,?!;:\r\n\t".Contains(c)||context.Length==0)return;
  int end=c is '\r' or '\n'?context.Length:context.Length-1;
  if(end<1)return;
  int start=context.LastIndexOf(' ',end-1)+1;
  if(start>=end)return;
  if(c==' '&&".,?!;:".Contains(context[end-1]))return;
  var raw=context[start..end];
  scene.Token(raw,c);
  if(p.Scenarios)scene.Boundary(raw,c,engine,Field,Preset);
  else scene.Add(0);
 }
}

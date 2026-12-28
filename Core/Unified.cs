using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

internal sealed partial class Repairs {
 const int UnifiedWidth=67;
 internal List<Alternative> Union(string left,string prev,string w,string right,string after,string extra=null){
  var rows=Alternatives(left,prev,w,right,after,true,extra);
  if(rows.Count==0)return rows;
  var orig=rows[0].Features;
  int pre=prev==""?0:PairCount(prev,w),post=right==""?0:PairCount(w,right);
  for(int i=0;i<rows.Count;i++){
   var row=rows[i];var s=row.Word;var a=row.Features;
   var f=new byte[UnifiedWidth];a.CopyTo(f,0);
   int u=prev==""?0:PairCount(prev,s),v=right==""?0:PairCount(s,right);
   int extraLetters=s.Length-w.Length;
   int gap=0,behind=0;
   if(extraLetters==2){
    int j=0;
    for(int k=0;k<s.Length;k++){
     if(j<w.Length&&s[k]==w[j])j++;
     else if(gap==0)gap=k+1;
     else behind=k+1-gap;
    }
    if(j!=w.Length)gap=behind=0;
   }
   int q=45;
   f[q++]=Clip(u);f[q++]=Clip(v);f[q++]=Clip(pre);f[q++]=Clip(post);
   f[q++]=Clip(128+u+v-pre-post);
   f[q++]=Clip(128+a[26]-orig[26]);f[q++]=Clip(128+a[27]-orig[27]);
   f[q++]=Clip(128+a[21]+a[22]-orig[21]-orig[22]);
   f[q++]=Clip(128+a[23]+a[24]+a[25]-orig[23]-orig[24]-orig[25]);
   f[q++]=Clip(128+a[15]-orig[15]);
   f[q++]=Clip(gap);f[q++]=Clip(behind);
   f[q++]=Clip(s[0]==w[0]?1:0);f[q++]=Clip(s[^1]==w[^1]?1:0);
   f[q++]=Clip(a[7]==1&&a[8]==0&&a[5]>0&&w[a[5]]==w[a[5]-1]?1:0);
   f[q++]=Clip(a[7]==1&&a[8]==0&&a[5]+1<w.Length&&w[a[5]]==w[a[5]+1]?1:0);
   f[q++]=Clip(64+(right==""?0:Spelling.Agreement(s,right)));
   f[q++]=Clip(64+(right==""?0:grammar.Rank(s,s,s,right)));
   f[q++]=Clip(128+a[18]-orig[18]);f[q++]=Clip(128+a[19]-orig[19]);
   f[q++]=Clip(128+a[17]-orig[17]);f[q++]=Clip(after.Length);
   if(q!=UnifiedWidth)throw new InvalidDataException();
   rows[i]=new(s,f);
  }
  return rows;
 }
}


internal sealed partial class Repairs {
 Forest rankAll,acceptAll;
 void LoadUnion(string dir){
#if !TRAIN
  rankAll=new Forest(Path.Combine(dir,"union.bin"),UnifiedWidth);
  acceptAll=new Forest(Path.Combine(dir,"decision.bin"),UnifiedWidth+3);
#endif
 }
 internal readonly record struct Selection(string Word,double Score,double Margin,int Steps,bool Linked,bool DoubleGap,bool Familiar);
 internal Selection Select(string left,string prev,string w,string right,string after,string extra,Profile p){
  var rows=Union(left,prev,w,right,after,extra);
  if(rows.Count==0)return default;
  double best=double.NegativeInfinity,keep=rankAll.Score(rows[0].Features),second=keep;
  Alternative winner=null;
  for(int i=1;i<rows.Count;i++){
   var row=rows[i];
   double value=rankAll.Score(row.Features)+p.Preference(w,row.Word)*.09;
   if(value>best){second=Math.Max(second,best);best=value;winner=row;}
   else second=Math.Max(second,value);
  }
  var x=winner.Features;
  var f=new byte[UnifiedWidth+3];
  x.CopyTo(f,0);
  f[^3]=Clip((int)Math.Floor(128+8*best));
  f[^2]=Clip((int)Math.Floor(128+8*(best-second)));
  f[^1]=Clip((int)Math.Floor(128+8*(best-keep)));
  bool linked=x[21]+x[22]+x[23]+x[24]+x[25]+x[45]+x[46]>0||x[26]>=78||x[27]>=78;
  return new(winner.Word,acceptAll.Score(f),best-second,x[3],linked,x[56]==1,x[15]>=55||x[17]>=12||x[18]>=21||x[19]>=10);
 }
}

public partial class Engine {
 Change ResolveWord(string text,Profile p,Scene state,Change proposal,ref Change hint,string left,string prev,string w,string raw,bool known){
  var tail=text[^1];
  string candidate=proposal?.After[..^1].ToLowerInvariant();
  // A language switch starts a new phrase for short ambiguous words.
  if(prev!=""&&(prev[0]>'z')!=(w[0]>'z')){
   if(proposal!=null&&w.Length<=4)return proposal;
   left=prev="";
  }
  bool supported=candidate!=null&&(repairs.Together(prev,candidate)>0||Spelling.Agreement(prev,candidate)>=20);
  if(known&&proposal!=null){
   if(!supported&&state.Words>=3&&repairs.Utility(prev,w,candidate)<-.45){hint=proposal;return null;}
   return proposal;
  }
  if(raw!=w&&proposal==null||state.Caution>0||w.Length<3)return proposal;
  var pick=repairs.Select(left,prev,w,"","",candidate,p);
  if(pick.Word==null||!EligibleNatural(pick.Word,p)||technical.Contains(pick.Word))return proposal;
  if(known){
   if(pick.Score>=2.6&&pick.Linked&&pick.Margin>=2&&pick.Familiar&&words.Lookup(pick.Word)>1000&&
      (repairs.Together(prev,pick.Word)>=10||corpus.Agreement(prev,pick.Word)-corpus.Agreement(prev,w)>=20)){
    var option=new Change(raw+tail,Phrases.Restore(pick.Word,raw)+tail);
    if(!Respect(text,option,null,p))return option;
   }
   return null;
  }
  bool same=pick.Word==candidate;
  bool two=pick.Steps>=2;
  double need=two?(pick.DoubleGap?1.00:1.75):.85;
  if(pick.Linked)need-=.4;
  if(pick.DoubleGap)need-=.40;
  if(!pick.Familiar)need+=.6;
  if(w.Length<5)need+=.35;
  if(pick.Steps>2)need+=1.3;
  if(same)need-=.8;
  if(pick.DoubleGap&&w.Length>=4)need-=.65;
  if(two&&w.Length<=4&&prev==""&&!same)need=Math.Max(need,1.4);
  if(!two&&pick.Margin>=1.8&&w.Length>=5)need-=.65;
  var change=new Change(raw+tail,Phrases.Restore(pick.Word,raw)+tail);
  if(pick.Score>=need&&pick.Margin>=(two?.45:.35)&&
     (same||candidate==null||pick.Score>=1.55||!supported&&pick.Margin>.75)&&!Respect(text,change,null,p))return change;
  if(candidate!=null){
   if(supported||state.Words<3)return proposal;
   if(!same&&pick.Margin<.75&&pick.Score<.15&&repairs.Utility(prev,w,candidate)<.9){hint=proposal;return null;}
   if(!same&&pick.Margin>.45&&pick.Score>-.65&&pick.Steps!=1){hint=change;return null;}
   double utility=repairs.Utility(prev,w,candidate);
   if(utility<-.5||!same&&w.Length<=5&&pick.Score>-.65||same&&pick.Score<-.65){
    hint=proposal;return null;
   }
   return proposal;
  }
  if(pick.Score>-.8&&pick.Margin>-.8&&pick.Familiar)hint=change;
  return null;
 }

 // Re-evaluate only a contiguous suffix. The editor checks focus, text and
 // caret once more before the entire suffix is replaced in one undo step.
 internal Change Later(string text,Profile p,Scene state,TopicMemory memory,Change current,bool literal){
  if(literal||state.Caution>0||text.Length<6||!" .,?!;:".Contains(text[^1])||
     current!=null&&current.Language!="")return current;
  string body=text[..^1];
  int cut=body.LastIndexOf(' ');
  if(cut<3||cut>=body.Length-1)return current;
  var raw=body[(cut+1)..];
  if(current!=null&&current.Before!=raw+text[^1]||!Plain(raw)||Protected(p,raw)||p.Rules.ContainsKey(raw)||KeepToken(raw))return current;
  string right=current?.After[..^1]??raw,after="";
  if(!Plain(right)||Protected(p,right)||words.Lookup(right)<5)return current;
  for(int pass=0;pass<2&&cut>=3;pass++){
   int start=body.LastIndexOf(' ',cut-1)+1;
   var w=body[start..cut];
   if(!Plain(w)||Protected(p,w)||p.Rules.ContainsKey(w)||KeepToken(w)||technical.Contains(w)||
      memory?.Recognized(w)==true||(w[0]>'z')!=(right[0]>'z'))break;
   bool known=Established(w);
   if(EligibleNatural(w,p)&&!Inflection(w)&&!DrawnOut(w)&&(!known||words.Lookup(w)<100&&w.Length>=4)&&repairs.Together(w,right)==0){
    var head=start>0?body[..(start-1)]:"";
    var k=head.LastIndexOf(' ')+1;
    var prev=LowerWord(head[k..]);
    var prior=k>0?head[..(k-1)]:"";
    var left=LowerWord(prior[(prior.LastIndexOf(' ')+1)..]);
    if(prev==""||repairs.Together(prev,w)==0){
     var pick=repairs.Select(left,prev,w,right,after,null,p);
     var y=pick.Word;
     if(y!=null&&pick.Familiar&&EligibleNatural(y,p)&&!technical.Contains(y)&&pick.Margin>(known?2.3:.85)){
      int support=repairs.Together(y,right)+repairs.Together(prev,y);
      int gain=corpus.Agreement(prev,y)+corpus.Agreement(y,right)-corpus.Agreement(prev,w)-corpus.Agreement(w,right);
      double need=known?2.2:pick.Steps==1?.35:.85;
      if(pick.Score>=need&&(!known?pick.Linked||pick.Score>=1.55:
         support>=22&&gain>=12&&pick.Steps==1&&words.Lookup(y)>500)){
       var fix=new Change(text[start..],y+" "+right+(pass==1?" "+after:"")+text[^1]);
       if(!Respect(text,fix,memory,p))return fix;
      }
     }
    }
   }
   if(!known||start==0)break;
   after=right;right=w;cut=start-1;
  }
  return current;
 }
}

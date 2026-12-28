using System;
using System.IO;

internal sealed partial class Repairs {
 const int PolicyWidth=33;
 readonly Forest policy;
 internal byte[] PolicyFeatures(string prev,string from,string to){
  int i=0,m=Math.Min(from.Length,to.Length);
  while(i<m&&from[i]==to[i])i++;
  int j=0;
  while(j<m-i&&from[^(j+1)]==to[^(j+1)])j++;
  int a=lex.Lookup(from),b=lex.Lookup(to);
  int d=Spelling.Distance(from,to,3);
  ulong x=Hash(from),y=Hash(to);
  int before=prev==""?0:Together(prev,from),after=prev==""?0:Together(prev,to);
  int rank=grammar.Agreement(prev,to),original=grammar.Agreement(prev,from);
  bool adjacent=i<m&&Spelling.Near(from[i],to[i]);
  int replace=from.Length-i-j,insert=to.Length-i-j;
  byte[] features=[
    Clip(from[0]>'z'?1:0),Clip(from.Length),Clip(to.Length),Clip(i),Clip(j),Clip(d/1024),Clip((d%1024)/4),
    Clip(replace),Clip(insert),Clip(adjacent?1:0),Log(a),Log(b),Clip(a+2),Clip(b+2),
    Clip(grammar.Valid(from)||grammar.WithYo(from)||grammar.English(from)?1:0),
    Clip(grammar.Valid(to)||grammar.WithYo(to)||grammar.English(to)?1:0),
    Clip(Common(x)),Clip(Common(y)),Clip(Weight(x)),Clip(Weight(y)),Clip(Count(x)),Clip(Count(y)),
    Clip(before),Clip(after),Clip(original+64),Clip(rank+64),Clip(Spelling.Agreement(prev,to)+64),
    Clip(128+rank-original),Clip(128+after-before),Clip(128+Log(b)-Log(a)),
    Clip(i==0?1:0),Clip(j==0?1:0),Clip(prev.Length)
  ];
  return features;
 }
 internal double Utility(string prev,string from,string to)=>policy.Score(PolicyFeatures(prev,from,to));
}

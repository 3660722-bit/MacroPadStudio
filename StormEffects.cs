using System;
using System.Collections.Generic;
namespace MacroPadStudio {
internal sealed class StormEvent {
 internal double Start,Duration,Travel,Pause;internal int[] Path,Branch;internal double[] Flashes,Strengths;
}
internal static class StormEffects {
 static readonly StormEvent[] Events=Build();
 static readonly double Period=Events[Events.Length-1].Start+Events[Events.Length-1].Duration+Events[Events.Length-1].Pause;
 static uint Hash(int value){unchecked{uint x=(uint)value+0x9e3779b9;x=(x^(x>>16))*0x85ebca6b;x=(x^(x>>13))*0xc2b2ae35;return x^(x>>16);}}
 static int Pick(int seed,int limit){return (int)(Hash(seed)%(uint)limit);}
 static List<int> Neighbors(int key){var n=new List<int>();if(key%4>0)n.Add(key-1);if(key%4<3)n.Add(key+1);if(key/4>0)n.Add(key-4);if(key/4<3)n.Add(key+4);return n;}
 static StormEvent[] Build(){var all=new StormEvent[256];double start=.8;
  for(int n=0;n<all.Length;n++){
   int seed=n*101+5301;var path=new List<int>{Pick(seed,16)};int length=1+Pick(seed+1,6);
   for(int step=1;step<length;step++){var options=Neighbors(path[path.Count-1]);options.RemoveAll(path.Contains);if(options.Count==0)break;path.Add(options[Pick(seed+step+2,options.Count)]);}
   var branch=new List<int>();int parent=path[Pick(seed+13,path.Count)];int branchLength=Pick(seed+14,3);
   for(int step=0;step<branchLength;step++){var options=Neighbors(parent);options.RemoveAll(k=>path.Contains(k)||branch.Contains(k));if(options.Count==0)break;parent=options[Pick(seed+step+15,options.Count)];branch.Add(parent);}
   int flashes=1+Pick(seed+21,5);var offsets=new double[flashes];var strengths=new double[flashes];offsets[0]=.8;strengths[0]=1;
   for(int f=1;f<flashes;f++){offsets[f]=offsets[f-1]+.43+Pick(seed+f+22,63)/100.0;strengths[f]=.88+Pick(seed+f+32,13)/100.0;}
   double travel=.09+Pick(seed+42,12)/100.0,pause=.8+Pick(seed+43,821)/100.0;
   double duration=offsets[flashes-1]+(path.Count+branch.Count)*travel+1.8;
   all[n]=new StormEvent{Start=start,Duration=duration,Travel=travel,Pause=pause,Path=path.ToArray(),Branch=branch.ToArray(),Flashes=offsets,Strengths=strengths};
   start+=duration+pause;
  }return all;
 }
 static double Pulse(double delta,double width){double d=Math.Abs(delta)/width;if(d>=3)return 0;double edge=d<=2?1:(3-d)*(3-d)*(1+2*(d-2));return Math.Exp(-d*d*.5)*edge;}
 internal static double Level(int physical,double phase){
  double at=(phase%Period+Period)%Period;int lo=0,hi=Events.Length-1,index=-1;
  while(lo<=hi){int mid=(lo+hi)/2;if(Events[mid].Start<=at){index=mid;lo=mid+1;}else hi=mid-1;}
  if(index<0)return 0;var e=Events[index];double age=at-e.Start;if(age>e.Duration)return 0;
  int rank=Array.IndexOf(e.Path,physical);bool branch=rank<0;
  if(branch){rank=Array.IndexOf(e.Branch,physical);if(rank<0)return 0;rank+=Math.Max(1,e.Path.Length/2);}
  double level=0;
  for(int f=0;f<e.Flashes.Length;f++){
   double delta=age-e.Flashes[f]-rank*e.Travel;double strength=e.Strengths[f]*(branch?.90:1);
   level=Math.Max(level,strength*Pulse(delta,.18+(Hash(index*31+f)%9)/100.0));
   level=Math.Max(level,.12*Pulse(delta-.42,.40));
  }
  return Math.Pow(level,.70);
 }
}
}

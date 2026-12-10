using System;

namespace MacroPadStudio {
static class KineticEffects {
 // Physical positions in clockwise order, starting at the top-left corner.
 static readonly int[] Perimeter={0,1,2,3,11,5,0,4,10,0,0,5,9,8,7,6};
 static readonly double[] RainIntervals={11,14,12,15};

 public static double Level(WavePattern pattern,int row,int col,double phase) {
  if(pattern>=WavePattern.Campfire)return ShowcaseEffects.Level(pattern,row,col,phase);
  switch(pattern) {
   case WavePattern.Radar:
    double angle=Math.Atan2(row-1.5,col-1.5);
    double age=Wrap(phase*.45-angle,2*Math.PI);
    return Math.Max(Pulse(age,0,.14,2.0),Pulse(age,2*Math.PI,.35,.14));
   case WavePattern.Checkerboard:
    double pulse=.5+.5*Math.Cos(phase*.65+((row+col)%2)*Math.PI);
    return .08+.92*pulse*pulse;
   case WavePattern.Comets:
    if(row>0&&row<3&&col>0&&col<3)return .03;
    int rank=Perimeter[row*4+col];
    double head=Wrap(phase*.82,12);
    return Math.Max(Pulse(Wrap(head-rank,12),.40,.40,2.65),Pulse(Wrap(head-(6-rank),12),.40,.40,2.65));
   case WavePattern.Beacon:
    int corner=Corner(row,col);
    double distance=Math.Min(row,3-row)+Math.Min(col,3-col);
    return Pulse(Wrap(phase-corner*3,12),1.7+distance*.35,1.3,2.0)*Math.Pow(.57,distance);
   case WavePattern.RainDrops:
    double time=Wrap(phase+col*3.3,RainIntervals[col]);
    return Pulse(time,1.1+row*1.15,.7,2.0);
   case WavePattern.NeonShutters:
    double blade=.5+Math.Abs(Math.Sin(phase*.36));
    return Pulse(Math.Abs(col-1.5),blade,.77,.77)*(.6+.4*Math.Cos(row*.8-phase*.45)*Math.Cos(row*.8-phase*.45));
   case WavePattern.ArcadeBlocks:
    return Math.Max(Block(row,col,phase,false),Block(row,col,phase-6,true));
   default:throw new InvalidOperationException(L10n.T("Неизвестный рисунок эффекта"));
  }
 }

 public static double ColorPosition(WavePattern pattern,int row,int col,double phase) {
  if(pattern>=WavePattern.Campfire)return ShowcaseEffects.ColorPosition(pattern,row,col,phase);
  switch(pattern) {
   case WavePattern.Radar:return Math.Abs(row-1.5)*.45+Math.Abs(col-1.5)*.25;
   case WavePattern.Checkerboard:return (row+col)%2;
   case WavePattern.Comets:return Wrap(phase*.18+(row+col)*.22,3);
   case WavePattern.Beacon:return Corner(row,col);
   case WavePattern.RainDrops:return col;
   case WavePattern.NeonShutters:return col<2?0:2;
   case WavePattern.ArcadeBlocks:return (col/2)*2+row/2;
   default:throw new InvalidOperationException(L10n.T("Неизвестный рисунок эффекта"));
  }
 }

 static int Corner(int row,int col){return row<2?col/2:3-col/2;}
 static double Block(int row,int col,double phase,bool right) {
  if((col>=2)!=right)return 0;
  double progress=Wrap(phase,12);
  return Pulse(progress,1.8+(row/2)*2.4,1.05,1.9);
 }
 static double Wrap(double value,double period){return (value%period+period)%period;}
 static double Pulse(double value,double peak,double rise,double fall) {
  double progress=1-Math.Abs(value-peak)/(value<peak?rise:fall);
  progress=Math.Max(0,progress);
  return progress*progress*(3-2*progress);
 }
}
}

using System;
using System.Drawing;

namespace MacroPadStudio {
static class PixelFigureEffects {
 static readonly int[] Ufo={
  Pose(".##.","####",".##.","#..#"),Pose(".##.","####",".##.",".#.."),
  Pose(".##.","####",".##.","..#."),Pose(".##.","####",".##.","#..#")
 };
 static readonly int[] Rocket={
  Pose("....",".##.","####",".##."),Pose(".##.",".##.","####",".#.."),
  Pose(".##.","####",".##.","..#."),Pose(".##.",".##.",".##.","####"),
  Pose("....",".##.",".##.",".##.")
 };
 static readonly int[] Satellite={
  Pose("#...","###.",".###","...#"),Pose("..#.","####",".##.",".#.."),
  Pose("...#",".###","###.","#..."),Pose(".#..",".##.","####","..#.")
 };
 static readonly int[] Jellyfish={
  Pose(".##.","####","#.#.",".#.#"),Pose(".##.","####",".#.#","#.#."),
  Pose("....",".##.","####","#..#"),Pose(".##.","####","#..#",".##.")
 };
 static readonly int CatOpen=Pose("#..#","####","#..#",".##.");
 static readonly int[] Cat={
  CatOpen,CatOpen,CatOpen,Pose("#..#","####","####",".##."),
  CatOpen,Pose(".#.#","####","#..#",".##.")
 };
 static readonly int[] Butterfly={
  Pose("#..#","####","####","#..#"),Pose(".##.","####","####",".##."),
  Pose("....",".##.",".##.",".##."),Pose(".##.","####","####",".##.")
 };
 static readonly int HeartRest=Pose("#..#","####",".##.","....");
 static readonly int HeartBeat=Pose("#..#","####","####",".##.");
 static readonly int[] Heart={HeartRest,HeartBeat,HeartRest,HeartBeat,HeartRest,HeartRest,HeartRest,HeartRest};
 static readonly int[] Ghost={
  Pose(".##.","#..#","####","#.#."),Pose(".##.","#..#","####",".#.#"),
  Pose("....",".##.","#..#","####"),Pose(".##.","#..#","####","#..#")
 };

 internal const double InvaderStride=.69;
 const int PosesPerInvader=3;
 static readonly int[] Invader={
  Pose("#..#",".##.","####","#..#"),Pose(".##.","####","####","#..#"),Pose("#..#",".##.","####","#.##"),
  Pose(".##.","####","#..#",".##."),Pose(".##.","####","#..#","#..#"),Pose(".##.","####","#..#","###."),
  Pose(".##.","#..#","####",".#.#"),Pose(".##.","#..#","####","#.#."),Pose(".##.","#..#","####","#.##")
 };
 static readonly int[] InvaderShots={-1,-1,14,-1,-1,12,-1,-1,15};
 static readonly int[] Chomper={
  Pose(".#..","##.#","##..",".#.."),Pose(".#..","###.","##.#",".#.."),
  Pose(".#..","###.","###.",".#.."),Pose(".#..","##..","###.",".#..")
 };
 static readonly int[] GhostLantern={
  Pose(".#..","###.","#.#.","##.#"),Pose(".#..","####","#.#.","#.#."),
  Pose("...#",".#..","###.","#.#."),Pose(".#..","###.","#.##","##..")
 };

 static readonly int[] Cyclops={
  Pose(".##.","####","####","#..#"),Pose(".##.","####","####","#..#"),
  Pose(".##.","####","#..#","#..#"),Pose(".##.","####","####","#..#")
 };
 static readonly int[] Crab={
  Pose("#...","##.#",".###","#.#."),Pose("#..#","####",".##.","#..#"),
  Pose("...#","#.##","###.",".#.#"),Pose("#..#","####",".##.","#..#")
 };
 static readonly int[] Bat={
  Pose("#..#","####",".##.",".##."),Pose(".##.","####","####",".##."),
  Pose(".##.",".##.","####","#..#"),Pose(".##.","####","####",".##.")
 };
 static readonly int[] Robot={
  Pose(".#..","####","####",".##."),Pose("..#.","####","####",".##."),
  Pose("....","####","#..#",".##."),Pose(".#..","####","####",".##.")
 };
 static readonly int[] Frog={
  Pose("#..#","####",".##.","#..#"),Pose("#..#","####","####","#..#"),
  Pose("#..#","####","####",".##."),Pose("#..#","####",".##.","#..#"),
  Pose("....","####",".##.","#..#")
 };
 static readonly int[] Portal={
  Pose(".##.","#..#","#..#",".##."),Pose(".##.","##.#","#.##",".##."),
  Pose(".##.","#.##","##.#",".##."),Pose("....",".##.",".##.","...."),
  Pose(".##.","#..#","#..#",".##.")
 };
 static readonly int[] Dice={
  Pose("#...","....","....","...#"),Pose("#..#","....","....","#..#"),
  Pose("#..#","#..#","....","#..#"),Pose("#...","....","..#.","...#"),
  Pose("#..#",".#..","....","#..#"),Pose("....",".##.",".##.","...."),
  Pose("....",".##.",".##.","....")
 };

 public static bool IsFigure(WavePattern pattern){return pattern>=WavePattern.PixelUfo&&pattern<=WavePattern.PixelDice;}

 public static Color Background(WavePattern pattern) {
  switch(pattern){
   case WavePattern.PixelUfo:return Color.FromArgb(26,5,42);
   case WavePattern.PixelRocket:return Color.FromArgb(7,22,48);
   case WavePattern.PixelSatellite:return Color.FromArgb(14,7,34);
   case WavePattern.PixelJellyfish:return Color.FromArgb(4,28,42);
   case WavePattern.PixelInvader:return Color.FromArgb(5,14,28);
   case WavePattern.PixelGhostLantern:return Color.FromArgb(12,5,24);
   case WavePattern.PixelCrab:return Color.FromArgb(2,10,17);
   case WavePattern.PixelFrog:return Color.FromArgb(2,12,19);
   case WavePattern.PixelDice:return Color.FromArgb(12,4,20);
   default:return Color.Black;
  }
 }

 public static double Level(WavePattern pattern,int physical,double phase) {
  int[] poses;
  double stride;
  switch(pattern){
   case WavePattern.PixelYinYang:return (physical/4==0||physical/4==3)&&(physical%4==0||physical%4==3)?0:1;
   case WavePattern.PixelUfo:poses=Ufo;stride=.44;break;
   case WavePattern.PixelRocket:poses=Rocket;stride=.52;break;
   case WavePattern.PixelSatellite:poses=Satellite;stride=.35;break;
   case WavePattern.PixelJellyfish:poses=Jellyfish;stride=.41;break;
   case WavePattern.PixelCat:poses=Cat;stride=.43;break;
   case WavePattern.PixelButterfly:poses=Butterfly;stride=.63;break;
   case WavePattern.PixelHeart:poses=Heart;stride=.86;break;
   case WavePattern.PixelGhost:poses=Ghost;stride=.45;break;
   case WavePattern.PixelInvader:poses=Invader;stride=InvaderStride;break;
   case WavePattern.PixelChomper:poses=Chomper;stride=.75;break;
   case WavePattern.PixelGhostLantern:poses=GhostLantern;stride=.48;break;
   case WavePattern.PixelCyclops:poses=Cyclops;stride=.43;break;
   case WavePattern.PixelCrab:poses=Crab;stride=.68;break;
   case WavePattern.PixelBat:poses=Bat;stride=.75;break;
   case WavePattern.PixelRobot:poses=Robot;stride=.55;break;
   case WavePattern.PixelFrog:poses=Frog;stride=.51;break;
   case WavePattern.PixelPortal:poses=Portal;stride=.56;break;
   case WavePattern.PixelDice:poses=Dice;stride=.58;break;
   default:throw new InvalidOperationException(L10n.T("Неизвестная пиксельная фигура"));
  }
  double position=PosePosition(phase,stride,poses.Length);
  int slot=(int)position;
  double blend=PoseBlend(position-slot);
  int from=(poses[slot]>>physical)&1;
  int to=(poses[(slot+1)%poses.Length]>>physical)&1;
  return from+(to-from)*blend;
 }

 public static double ColorPosition(WavePattern pattern,int physical,double phase) {
  int row=physical/4,col=physical%4;
  switch(pattern){
   case WavePattern.PixelUfo:return row==3?2:col==1||col==2?.85:0;
   case WavePattern.PixelRocket:return row>=2?.30+.28*Math.Sin(phase*2.2+col):2;
   case WavePattern.PixelSatellite:return row==col?2:.40+.35*Math.Sin(phase*.8);
   case WavePattern.PixelJellyfish:return row<2?.36+col*.22:1.58+.34*Math.Sin(phase*.75+col);
   case WavePattern.PixelCat:return row<2?0:row==3?2:.8;
   case WavePattern.PixelButterfly:return col==0||col==3?.28+.25*Math.Sin(phase*.9):1.66;
   case WavePattern.PixelHeart:return .38+.34*Math.Sin(phase*.88);
   case WavePattern.PixelGhost:return row<2?2:1.06+.49*Math.Sin(phase*.7+col);
   case WavePattern.PixelInvader:return InvaderColorPosition(physical,phase);
   case WavePattern.PixelChomper:return col==3?2:row==0||row==3?.82:0;
   case WavePattern.PixelGhostLantern:return col==3?2:row==0?.85:.22;
   case WavePattern.PixelYinYang:return YinYangColor(row,col,phase);
   case WavePattern.PixelCyclops:return row==2&&(col==1||col==2)?1+.75*Math.Sin(phase*.8+col*2):0;
   case WavePattern.PixelCrab:return row==0?2:row==1?1:0;
   case WavePattern.PixelBat:return row==1&&(col==1||col==2)?2:col==0||col==3?1:0;
   case WavePattern.PixelRobot:return row==0?2:row==2&&(col==1||col==2)?1+.45*Math.Sin(phase+col*2):0;
   case WavePattern.PixelFrog:return row==0?2:row==2?1:0;
   case WavePattern.PixelPortal:return row>0&&row<3&&col>0&&col<3?2:phase*.22+(row+col)*.26;
   case WavePattern.PixelDice:return .55+.45*Math.Sin(phase*.68);
   default:throw new InvalidOperationException(L10n.T("Неизвестная пиксельная фигура"));
  }
 }

 static double InvaderColorPosition(int physical,double phase) {
  double position=PosePosition(phase,InvaderStride,Invader.Length);
  int slot=(int)position,next=(slot+1)%Invader.Length;
  double blend=PoseBlend(position-slot);
  int from=InvaderShots[slot]==physical?3:slot/PosesPerInvader;
  int to=InvaderShots[next]==physical?3:next/PosesPerInvader;
  return from+(to-from)*blend;
 }

 static double YinYangColor(int row,int col,double phase) {
  double angle=Math.PI/4+phase*.38;
  double cos=Math.Cos(angle),sin=Math.Sin(angle);
  double x=((col-1.5)*cos+(row-1.5)*sin)/1.9;
  double y=((row-1.5)*cos-(col-1.5)*sin)/1.9;
  double upper=Math.Sqrt(x*x+(y+.47)*(y+.47));
  double lower=Math.Sqrt(x*x+(y-.47)*(y-.47));
  double value=Smooth(.5+x/.23);
  value+=(1-value)*Smooth(.5+(.48-upper)/.23);
  value*=1-Smooth(.5+(.48-lower)/.23);
  value*=1-Smooth(.5+(.27-upper)/.20);
  value+=(1-value)*Smooth(.5+(.27-lower)/.20);
  return value;
 }

 static double Smooth(double value) {
  value=Math.Max(0,Math.Min(1,value));
  return value*value*(3-2*value);
 }

 static double PosePosition(double phase,double stride,int count){return (phase*stride%count+count)%count;}
 static double PoseBlend(double progress){
  return Smooth((progress-.62)/.38);
 }

 static int Pose(params string[] rows) {
  int mask=0;
  for(int row=0;row<4;row++)
   for(int col=0;col<4;col++)
    if(rows[row][col]=='#')mask|=1<<(row*4+col);
  return mask;
 }
}
}

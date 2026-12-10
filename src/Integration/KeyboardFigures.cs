using System;

namespace MacroPadStudio {
sealed partial class KeyboardScene {
 const double FrogFlyHue=-1,FrogTongueHue=-2,FrogSplashHue=-3;
 // Authored at five keys tall so the main keyboard retains a readable silhouette.
 static readonly string[] FigureMasks={
  "..#...###.#####.###...#..", // shape
  "..#...###.#####.#.#...#..", // UFO
  "..#...###..###.#.#.#.#.#.", // rocket
  "#...#.#.#...#...#.#.#...#", // satellite
  ".###.##########.#.#.#.#.#", // jellyfish
  "#...#######.#.##...#.###.", // cat
  "##.#######..#..#####.#.#.", // butterfly
  ".#.#.##########.###...#..", // heart
  ".###.##.########...##.#.#", // ghost
  ".#.#..###.#.#.######.#.#.", // invader
  ".###.####.###..####..###.", // chomper
  ".###.##.########...##.#.#", // lantern ghost
  ".###.##...##.##...##.###.", // yin-yang fallback
  ".###.#######.#######.###.", // cyclops
  "#...##.#.###########.#.#.", // crab
  "#...####.######.###...#..", // bat
  "..#...###.#.#.######.#.#.", // robot
  ".#.#..###.#####.#.#..###.", // frog
  ".###.#...##.#.##...#.###.", // portal
  ".###.#...#.....#...#.###."  // die
 };

 double Figure(int row,int col,out double hue) {
  hue=.5;
  double t=phase;
  switch(pattern){
   case WavePattern.PixelChomper: return Chomper(row,col,out hue);
   case WavePattern.PixelInvader: return Invaders(row,col,out hue);
   case WavePattern.PixelYinYang: return YinYang(row,col,out hue);
   case WavePattern.PixelFrog: return Frog(row,col,out hue);
  }
  int index=(int)pattern-(int)WavePattern.PixelShapes;
  double sway=Math.Sin(t*.62);
  int left=FigureLeft(t);
  int top=1;
  switch(pattern){
   case WavePattern.PixelRocket:top=5-(int)Math.Floor(Wrap(t*1.15,11));break;
   case WavePattern.PixelCat:top=1-(int)Math.Round(Pulse(t*1.85)*.78);break;
   case WavePattern.PixelButterfly:top=(int)Math.Round(Pulse(t*.83));break;
   case WavePattern.PixelBat:top=(int)Math.Round(1.65*Pulse(t*.87));break;
   case WavePattern.PixelJellyfish:top=(int)Math.Round(1.6*Pulse(t*.75));break;
   case WavePattern.PixelDice:top=1-(int)Math.Round(Pulse(t*2.25)*.85);break;
  }
  int y=row-top,x=col-left;
  int dy=y-2;

  if(pattern==WavePattern.PixelUfo&&row>=4&&Math.Abs(col-left-2-(int)Math.Round(2*sway))<=row-4){
   hue=2;return .32+.28*Pulse(t*3+row);
  }
  if(pattern==WavePattern.PixelGhostLantern&&row==4&&col==left+6){hue=2.4;return .65+.35*Pulse(t*1.4);}
  if(pattern==WavePattern.PixelRocket&&y>=4&&y<=6&&Math.Abs(x-2)<=1){
   hue=2.5;return (.52+.48*Pulse(t*4+row+col))*(x==2?1:.55);
  }
  if(x<0||x>4||y<0||y>4)return 0;
  hue=y*.28+x*.18;
  int dx=x-2;
  switch(pattern){
   case WavePattern.PixelShapes:
    int shape=(int)Wrap(t*.46,4);
    return shape==0&&Math.Abs(dx)+Math.Abs(dy)==2||shape==1&&(dx==0||dy==0)||
     shape==2&&Math.Max(Math.Abs(dx),Math.Abs(dy))==2||shape==3&&Math.Abs(dx)==Math.Abs(dy)?1:0;
   case WavePattern.PixelSatellite: hue=(x+y)%2==0?.2:1.6;break;
   case WavePattern.PixelJellyfish:
    if(y>=3)return (x+(int)Math.Floor(t*.9))%2==0?1:.12;break;
   case WavePattern.PixelCat:
    if(y==2&&(x==1||x==3))return Pulse(t*.39)>.95?1:0;break;
   case WavePattern.PixelButterfly:
    if(Math.Abs(dx)==2&&Pulse(t*1.4)<.45)return .02;break;
   case WavePattern.PixelHeart:
    hue=.18;double beat=Wrap(t,7);return Mask(index,x,y)*(.38+.62*Math.Max(G(beat-1,.32),G(beat-1.9,.31)));
   case WavePattern.PixelGhost: if(y==4)return (x+(int)Math.Floor(t))%2==0?1:0;break;
   case WavePattern.PixelCyclops:
    if(y==2){hue=2;return x==2+(int)Math.Round(sway)&&Pulse(t*.65)<.95?1:.15;}break;
   case WavePattern.PixelCrab:
    if(y<2&&Math.Abs(dx)==2)return Pulse(t*1.1+dx)>.38?1:.1;break;
   case WavePattern.PixelBat:
    if(y==2&&(x==1||x==3)){hue=2;return 1;}
    if(Math.Abs(dx)==2&&y==0)return Pulse(t*1.7)>.42?1:0;break;
   case WavePattern.PixelRobot:
    if(y==0){hue=2;return x==2?Pulse(t*1.9):0;}
    if(y==2&&(x==1||x==3)){hue=.1+1.4*Pulse(t+x);return 1;}break;
   case WavePattern.PixelPortal:
    hue=Wrap((Math.Atan2(y-2,dx)-t*.72)*.9,3);
    return G(Math.Sqrt(dx*dx+(y-2)*(y-2))-(1.35+.7*Pulse(t)),.45);
   case WavePattern.PixelDice:
    int face=1+(int)Wrap(Math.Floor(t*.65),6);
    if(Math.Abs(dx)==2||Math.Abs(y-2)==2)return .48;
    hue=2.15;
    return x==2&&y==2&&face%2==1||face>=2&&y==3&&x==1||face>=2&&y==1&&x==3||
     face>=4&&y==1&&x==1||face>=4&&y==3&&x==3||face==6&&y==2&&x!=2?1:0;
  }
  return Mask(index,x,y);
 }

 int FigureLeft(double time) {
  double travel;
  switch(pattern){
   case WavePattern.PixelRocket: travel=Hash((int)Math.Floor(time*1.15/11)+723);break;
   case WavePattern.PixelShapes: travel=.5+.33*Math.Sin(time*.45);break;
   case WavePattern.PixelUfo: travel=.5+.47*Math.Sin(time*.39);break;
   case WavePattern.PixelSatellite: travel=.5+.43*Math.Sin(time*.29);break;
   case WavePattern.PixelCat: travel=.5+.43*Math.Sin(time*.37);break;
   case WavePattern.PixelButterfly: travel=.5+.47*Math.Sin(time*.64);break;
   case WavePattern.PixelJellyfish: travel=.5+.37*Math.Sin(time*.48);break;
   case WavePattern.PixelGhost: travel=.5+.47*Math.Sin(time*.54);break;
   case WavePattern.PixelGhostLantern: travel=.42+.34*Math.Sin(time*.46);break;
   case WavePattern.PixelCyclops: travel=.5+.33*Math.Sin(time*.44);break;
   case WavePattern.PixelCrab: travel=.5+.48*Math.Sin(time*.58);break;
   case WavePattern.PixelBat: travel=.5+.48*Math.Sin(time*.82);break;
   case WavePattern.PixelRobot: travel=Wrap(time*.125,1);break;
   case WavePattern.PixelPortal: travel=.5+.28*Math.Sin(time*.34);break;
   case WavePattern.PixelDice:
    double roll=Wrap(time,12);
    travel=(.12+.76*Clamp(roll/6));
    if(((int)Math.Floor(time/12)&1)!=0)travel=1-travel;
    break;
   default: travel=.5;break;
  }
  return (int)Math.Round(travel*(width-5));
 }

 static int FrogWaypoint(int step,int width) {
  int stop=(int)Wrap(step,4);
  if(stop==0)return 2;
  if(stop==2)return width-3;
  return width/2;
 }

 double Frog(int row,int col,out double hue) {
  int hop=(int)Math.Floor(phase/7);
  double time=Wrap(phase,7);
  int start=FrogWaypoint(hop,width), finish=FrogWaypoint(hop+1,width);
  int direction=Math.Sign(finish-start);
  double progress=Clamp(time/2.05);
  double lift=Math.Sin(progress*Math.PI);
  int center=(int)Math.Round(start+(finish-start)*progress);
  int top=1-(int)Math.Round(lift);
  int facing=finish<=3?1:finish>=width-4?-1:direction;
  int mouth=finish+facing*2;
  int target=Math.Max(0,Math.Min(width-1,mouth+facing*3));
  double fly=Clamp((time-2.10)/2.08);
  int flyRow=(int)Math.Round(1.1+2.0*fly+.42*Math.Sin(time*3));
  int flyCol=(int)Math.Round(target-facing*(1-fly)*1.42);
  hue=FrogFlyHue;
  if(time<4.24&&col==flyCol&&row==flyRow)return .80+.20*Pulse(time*7);
  double tongue=1-Math.Abs(time-4.23)/.62;
  int reach=(int)Math.Ceiling(Clamp(tongue)*Math.Abs(target-mouth));
  if(row==3&&reach>0&&(col-mouth)*facing>=0&&(col-mouth)*facing<=reach){
   hue=FrogTongueHue;return .98;
  }
  double x=col-center;
  int localRow=row-top;
  if(Math.Abs(x)<=2&&localRow>=0&&localRow<=4){
   hue=localRow*.23;
   if(localRow==0&&Math.Abs(x)==1&&Pulse(time*.84)<.94){hue=2.1;return 1;}
   if(localRow==2&&Math.Abs(x)==2)return .40+.60*Pulse(time*1.1);
   if(localRow==4&&lift>.65&&x*direction<0)return .08;
   double body=Mask(17,(int)x+2,localRow);
   if(body>0)return body;
  }
  double splash=time-2.05;
  if(splash>0&&splash<1.8&&row>=4){
   hue=FrogSplashHue;return .57*G(Math.Abs(col-finish)-splash*2.45,.62)*(1-splash/1.8)*(row==5?1:.55);
  }
  hue=FrogFlyHue;
  return .78*G(time-4.3,.2)*G(col-target,.67)*G(row-3,.60);
 }

 double Chomper(int row,int col,out double hue) {
  int gap=width>=20?9:8;
  double loop=width+gap+4;
  double travel=Wrap(phase*2.15,loop);
  int head=(int)Math.Floor(travel)-4;
  hue=0;
  double power=0;
  for(int runner=0;runner<2;runner++){
   int position=(int)Wrap(head-runner*gap+4,loop)-4;
   int x=col-position,y=row-1;
   if(x<0||x>4||y<0||y>4)continue;
   bool open=Pulse(phase*3.8-runner*.86)>.38;
   if(open&&x>=3&&Math.Abs(y-2)<=x-3)continue;
   power=Math.Max(power,Mask(10,x,y)+(open?0:x==4&&y>=1&&y<=3?.86:0));
  }
  if(power>0)return Clamp(power);
  hue=2;
  return row==3&&col>head+4&&col%2==0?.39+.33*Pulse(phase*1.25-col*.3):0;
 }

 double Invaders(int row,int col,out double hue) {
  int ships=width>=20?3:2;
  int lane=width/ships;
  int group=Math.Min(ships-1,col/lane);
  double local=phase-group*.62;
  int x=col-group*lane-(lane-5)/2-(int)Math.Round(.85*Math.Sin(local*.63));
  int y=row-(int)Math.Round(.65*Pulse(local*.55));
  hue=group+Math.Floor(Wrap(local*.24,3));
  if(x==2&&y==4+(int)Wrap(local*1.4,3)){hue=2.8;return .95;}
  if(x<0||x>4||y<0||y>4)return 0;
  if(y==4&&Pulse(local*2.1)>.54)return x==0||x==4?1:0;
  return Mask(9,x,y);
 }

 double YinYang(int row,int col,out double hue) {
  double x=(col-(width-1)*.5)/3.4,y=(row-2.5)/2.75;
  double angle=phase*.64;
  double dx=x*Math.Cos(angle)-y*Math.Sin(angle),dy=x*Math.Sin(angle)+y*Math.Cos(angle);
  bool first=dx>=0;
  if(dx*dx+(dy-.5)*(dy-.5)<.25)first=true;
  if(dx*dx+(dy+.5)*(dy+.5)<.25)first=false;
  if(Math.Abs(dx)<.18&&Math.Abs(Math.Abs(dy)-.53)<.18)first=!first;
  hue=first?0:1.45;
  return G(Math.Max(0,Math.Sqrt(x*x+y*y)-.94),.16);
 }

 static double Mask(int index,int x,int y){return FigureMasks[index][y*5+x]=='#'?1:0;}
}
}

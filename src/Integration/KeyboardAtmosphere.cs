using System;

namespace MacroPadStudio {
sealed partial class KeyboardScene {
 double Atmosphere(int row,int col,out double hue) {
  double t=phase,x=col/(width-1.0),y=row/5.0;
  double nx=(x-.5)*2,ny=(y-.5)*2;
  double r=Math.Sqrt(nx*nx+ny*ny);
  double shimmer=.5+.5*Pulse(col*.73-row*.62+t*.72);
  hue=1;
  switch(pattern){
   case WavePattern.Rows:
   case WavePattern.Snake:
    double track=pattern==WavePattern.Rows?Wrap(t*3/width,6):
     Wrap(t*3/width+col/(width-1.0)*(row%2==0?-1:1),6);
    hue=.75+x*.7;return .08+.28*G(Distance(row,track-1,6),.66)*shimmer;
   case WavePattern.Random:
    hue=Hash(col*21+row)*2.4;return .07+.29*Streak(row,col,1.1,true)+.055*Pulse(t*.57+x*7-y*7);
   case WavePattern.Starfield:
    hue=.8;return .04+.105*G(ny-.33*Math.Sin(x*7-t*.18),.40)+.025*shimmer;
   case WavePattern.Lightning:
    hue=.58;
    return .06+.075*Pulse(x*11+t*.53+y*6)+.29*StormPulse(.16,.36,1)*G(x-Hash(stormIndex+33),.31);
   case WavePattern.Radar:
    hue=0;return .06+.24*G(Distance(r,t*.22,1.55),.095)+.07*G(ny,.13);
   case WavePattern.Comets:
    hue=x*1.4+.48;return .07+.22*G(Distance(x+t*.11+y*.14,.5,1),.17)*G(ny,.74)+.08*Streak(row,col,1.2,false);
   case WavePattern.FourOrbitLights:
    hue=x*1.4+.48;return .055+.11*G(Distance(x+t*.11+y*.14,.5,1),.20)+.035*Pulse(x*6-t*.53);
   case WavePattern.Beacon:
    hue=(y>.5?2:0)+(x>.5?1:0);
    return .09+.25*G(Distance(r,Wrap(t,3)*.47,1.6),.18);
   case WavePattern.RainDrops:
    hue=1.45;return .085+.18*Streak(row,col,1.6,false)+.18*G(row-5,.6)*Pulse(x*17-t*2);
   case WavePattern.ArcadeBlocks:
    hue=1.8;return row==5?.24+.11*Pulse(t+col*.7):col%4==3?.22:.065;
   case WavePattern.ReflectingScanner:
    hue=x*1.8;return .07+.22*G(x-.5-.47*Math.Cos(t*.64)+ny*.16,.042)*shimmer;
   case WavePattern.ArrowMarquee:
    hue=.9;return (row==1||row==4)?.09+.28*Math.Pow(Pulse(col*.55-t*1.9),3):.06;
   case WavePattern.TeslaArc:
    hue=.8;return .09+.31*G(nx-.48*Math.Sin(y*6+t),.27)*Pulse(t*5-y*10)+.08*Streak(row,col,1.1,true);
   case WavePattern.PixelShapes:
    hue=Wrap(x*3+t*.28,3);return .07+.33*G(Distance(r,t*.31,1.55),.13)+.19*Streak(row,col,1.4,true);
   case WavePattern.PixelUfo:
    hue=1.9;return Sky(row,col)+.16*G(y-.88,.15)*shimmer;
   case WavePattern.PixelRocket:
    hue=1.65;return Sky(row,col)+.19*Streak(row,col,2.3,false)+.16*G(y-1,.20)*Pulse(t+x*12);
   case WavePattern.PixelSatellite:
    hue=1.4;return Sky(row,col)+.23*G(Distance(x+t*.15+y*.22,.5,1),.11)*shimmer;
   case WavePattern.PixelJellyfish:
    hue=.8+x*1.6;return .10+.24*G(Distance(y-t*.13+.23*Math.Sin(x*9+t),.5,1),.15)+.28*Streak(row,col,.8,true);
   case WavePattern.PixelCat:
    hue=1.05;return .06+Sky(row,col)*.67+.22*G(y-1,.16)*shimmer+.22*Streak(row,col,.79,true);
   case WavePattern.PixelButterfly:
    hue=Wrap(x*3.7+t*.22,3);
    return .06+.27*G(y-(.68-.44*Math.Sin(x*Math.PI)),.17)*shimmer+.23*Streak(row,col,1.35,true);
   case WavePattern.PixelHeart:
    hue=.7;double beat=Wrap(t,7);
    return .09+.33*G(r-Math.Max(0,beat-.9)*.45,.15)+.23*G(r-Math.Max(0,beat-1.8)*.44,.12)+.10*Streak(row,col,.96,true);
   case WavePattern.PixelGhost:
   case WavePattern.PixelGhostLantern:
    hue=pattern==WavePattern.PixelGhostLantern?1.75:1.36;
    return .08+.24*G(y-.8+.12*Math.Sin(x*9-t),.25)*Pulse(t*.89-x*8)+.25*Streak(row,col,1.15,true);
   case WavePattern.PixelInvader:
    hue=1.6;return Sky(row,col)+.23*Streak(row,col,2.1,false)+.18*G(y-1,.15)*Pulse(t+x*13);
   case WavePattern.PixelChomper:
    hue=1.82;return (row==0||row==5)?.18+.16*Pulse(t+x*16):.04;
   case WavePattern.PixelYinYang:
    hue=x<.5?.9:1.8;return .07+.25*G(Distance(r,t*.16,1.5),.15)*Pulse(t*.5+Math.Atan2(ny,nx)*2)+.13*Streak(row,col,1.16,true);
   case WavePattern.PixelCyclops:
    hue=1.84;double eye=FigureLeft(t)+2;
    return .10+.34*G(row-(3+Math.Sin(t)*.34),.82)*G(col-eye-3.1*Math.Sin(t*.92),2.5)+.15*Streak(row,col,1.1,true);
   case WavePattern.PixelCrab:
    hue=1.42;return .09+.24*G(y-.83-.12*Math.Sin(x*9-t),.20)*shimmer+.28*Streak(row,col,.75,true);
   case WavePattern.PixelBat:
    hue=1.82;return Sky(row,col)+.23*G(row-.8,.82)*G(col-(width-3),1.5)+.12*Streak(row,col,1.75,false);
   case WavePattern.PixelRobot:
    hue=1.26;return .08+.28*G(Distance(col,t*2,width),1.8)*shimmer+.16*Math.Pow(Pulse(x*24+t*.82),3)*G(row-5,.85);
   case WavePattern.PixelFrog:
    hue=.92;return .075+.19*G(y-1,.6)*Pulse(t*1.4+x*16)+.22*Streak(row,col,.85,true);
   case WavePattern.PixelPortal:
    hue=Wrap(r*2-t*.53,3);
    return .08+.28*G(Distance(r,t*.26,1.52),.16)*shimmer+.23*Streak(row,col,1.38,true);
   case WavePattern.PixelDice:
    hue=1.4;return .065+.26*G(y-1,.26)*Pulse(col*.88-t*1.66)+.18*Streak(row,col,1.3,true);
   default:return 0;
  }
 }

 double Sky(int row,int col) {
  return .055+.18*Streak(row,col,1.03,false)+.23*G(row-(1.3+.75*Math.Sin(col*.20-phase*.11)),1)*Pulse(col*.43+phase*.42);
 }

 double Streak(int row,int col,double rate,bool rises) {
  double travel=phase*rate;
  double spark=0;
  for(int n=0;n<4;n++){
   double t=travel+n*3.1;
   int cycle=(int)Math.Floor(t/10);
   double age=Wrap(t,10);
   double x=Hash(cycle*137+n*173+21)*(width-1);
   double y=rises?6-age*.81:age*.82-1.2;
   double offset=(age-2)*(Hash(n+64)>.5?.42:-.44);
   double tail=G(col-x-offset,.57)*G(row-y,.76);
   spark=Math.Max(spark,tail*(.56+.44*Pulse(phase*2.7+n)));
  }
  return spark;
 }
}
}

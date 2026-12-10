using System;

namespace MacroPadStudio {
sealed partial class KeyboardScene {
 // PaletteName is the original, language-independent catalog key saved with a wave.
 // Coordinates follow physical rows (top = 0) and the selected keyboard's full width.
 double PaletteLandscape(int row,int col,double x,double y,out double hue) {
  double t=phase;
  hue=x*2+y*.7+t*.08;
  switch(config.PaletteName){
   case "Дракон": return Dragon(row,col,out hue);
   case "Феникс": return Phoenix(row,col,out hue);
   case "Закат":
    double sunY=.32+.54*Pulse(t*.18);
    double sunX=.5+.27*Math.Sin(t*.09);
    double sun=G(x-sunX,.10)*G(y-sunY,.19);
    double reflection=G(x-sunX,.19)*Math.Pow(Pulse(col*.67+t-row*3),2)*y*y;
    hue=.2+1.75*y+.3*Pulse(t*.18);
    return .21+.71*sun+.48*reflection+.19*G(y-.65,.11);
   case "Персиковый рассвет":
    double valley=.71+.15*Math.Cos(x*9)+.08*Math.Sin(x*16);
    double rising=.50+.33*Math.Cos(t*.29);
    double shafts=Math.Pow(Pulse((x-.28)*(8+y*9)+t*.25),3);
    hue=1.75-y*1.6+.22*Math.Sin(x*5+t*.16);
    return y>valley?.16+.19*G(y-valley,.16):.25+.44*shafts+.49*G(x-.28,.17)*G(y-rising,.23);
   case "Спектр":
    double prism=x-.46;
    double ribbon=prism<0?G(y-.5,.12):G(Distance(y-.5,prism*Math.Sin(t*.27)*1.35,.47),.10);
    hue=x*5.6+y*2+.8*Math.Sin(t*.3);
    return .19+.70*ribbon*(.67+.33*Pulse(col*.89-t));
   case "Северное сияние":
    double curtain=.34+.22*Math.Sin(x*7-t*.36)+.10*Math.Cos(x*13+t*.23);
    hue=x*1.8+.64*Math.Sin(t*.24+x*4);
    return .14+.58*G(y-curtain,.18)+.4*G(y-curtain-.25,.13)*Pulse(col*.61+t*.53);
   case "Полярная ночь":
    double horizon=.72+.14*Math.Sin(x*9+.4*Math.Sin(t*.15));
    hue=.35+1.65*(1-y);
    return .14+.40*G(y-horizon,.14)+.70*G(x-(.5+.41*Math.Sin(t*.14)),.065)*G(y-.25,.18)
     +.38*Math.Pow(Pulse(col*2.7+row*4.2+t*.7),11)*(1-y);
   case "Лес":
    double trunk=Distance(col,2,5);
    double canopy=.38+.21*Math.Sin(x*9+t*.45);
    hue=.45+.95*y+.5*Pulse(t*.54+x*7);
    return .17+.35*G(trunk,.66)*y+.41*G(y-canopy,.19)+.67*Streak(row,col,.78,true);
   case "Лава":
    double river=.46+.27*Math.Sin(x*6+t*.33)+.12*Math.Sin(x*13-t*.25);
    hue=.25+1.7*G(y-river,.21);
    return .16+G(y-river,.17)*(.47+.37*Pulse(x*17-t*1.5))+.18*G(y-river+.28,.13);
   case "Медь":
    double trace=2+Math.Round(Math.Sin(col*.46)*1.45);
    double charge=Distance(col,t*1.6,width);
    hue=.5+1.5*G(charge,3);
    return .23+.31*G(row-trace,.65)+.63*G(charge,1.8)*G(row-trace,.9)+.17*G(row+trace-5,.46);
   case "Лёд":
    double shard=Wrap(col+2.1*row,6);
    double frost=Pulse(t*.32-Math.Abs(x-.5)*9);
    hue=1.7-frost*1.38;
    return .20+.33*frost+.49*G(Distance(shard,0,6),.65)*frost+.25*G(Distance(col-row,0,8),.7);
   case "Океан":
    double swell=.44+.23*Math.Sin(x*8-t*.65);
    hue=1.8*y+.37*Math.Sin(x*5-t*.3);
    return .21+.48*G(y-swell,.18)+.39*G(y-.76-.18*Math.Cos(x*11+t*.49),.14);
   case "Морская пена":
    double beach=.32+.20*Math.Sin(x*5)+.30*Pulse(t*.55-x*3);
    double spray=Math.Pow(Pulse(col*1.2-row*2.1+t*1.6),3);
    hue=2-1.7*Math.Min(1,Math.Abs(y-beach)*2);
    return .18+.70*G(y-beach,.13)+.38*spray*G(y-beach+.19,.23);
   case "Аркада":
    double ballX=Pulse(t*.72),ballY=Pulse(t*1.27);
    double paddleY=col<width/2?Pulse(t*1.27+.46):Pulse(t*1.27-.46);
    hue=col<2?0:col>width-3?2:1;
    return .13+.78*G(x-ballX,.055)*G(y-ballY,.16)
     +.65*G(Math.Min(col,width-1-col),.67)*G(y-paddleY,.25)+.15*G(x-.5,.035);
   case "Ретро 80":
    double roadX=Math.Abs(x-.5)/(.18+y*.72);
    hue=y*1.7+.36*Math.Cos(t*.3);
    return .18+.53*G(Distance(roadX,0,.41),.075)*y+.47*G(Distance(y*y,t*.12, .38),.068)*y
     +.64*G(x-.50,.18)*G(y-.24,.19);
   case "Лазер":
    double sweep=.5+.43*Math.Sin(t*.72);
    hue=1.4+.6*Math.Sin(t*.52+col*.31);
    return .15+.67*G(x-sweep-(y-.5)*.30,.054)+.53*G(x+sweep-1+(y-.5)*.34,.045);
   case "Сахарная вата":
    double twist=y-.50-.28*Math.Sin(x*9-t*.54);
    hue=1+.9*Math.Cos(x*6+y*2+t*.30);
    return .27+.55*G(twist,.19)+.38*G(y-.50+.28*Math.Sin(x*9-t*.54),.20);
   case "Облачный атлас":
    double cloud=Distance(x,t*.043,1);
    double highCloud=Distance(x,-t*.028+.38,1);
    hue=.65+y+.28*Math.Sin(t*.27+x*6);
    return .25+.65*G(cloud,.16)*G(y-.62+.10*Math.Cos(cloud*19),.21)
     +.53*G(highCloud,.22)*G(y-.22,.13);
   case "Черника со льдом":
    double tileX=Distance(col+row*.62,1,5),tileY=Distance(row-col*.23,1,4);
    double glint=G(Distance(col+row,t*1.24,width),1.45);
    hue=.27+1.62*glint+.36*y;
    return .20+.34*G(tileX,1.10)*G(tileY,.95)+.62*glint*(.35+.65*G(Math.Abs(tileX)-1.7,.50));
   case "Сакура":
    double bough=.21+.12*Math.Sin(x*6);
    hue=1.36+.58*Math.Cos(col*.72+row*1.6-t*.46);
    return .21+.37*G(y-bough,.14)+.80*Streak(row,col,1.02,false);
   case "Слива":
    double branch=.36+.20*Math.Sin(x*8+t*.17);
    double fruit=G(Distance(col,.75+Math.Sin(t*.47),5),.86)*G(y-branch-.26,.19);
    hue=.50+1.4*fruit;
    return .24+.35*G(y-branch,.13)+.63*fruit*(.64+.36*Pulse(col*.62-t*.7));
   case "Чёрная смородина":
    double bunch=G(Distance(col+row*.69,2,6),1.45)*G(y-.58,.33);
    double berry=Pulse(col*1.7+row*2.4+t*.57);
    hue=1.35+.6*berry;
    return .27+.59*bunch*(.4+.6*berry)+.32*G(y-.23-.13*Math.Sin(x*9+t*.24),.14);
   case "Песчаная буря":
    double dune=.69+.19*Math.Sin(x*8-t*.35);
    double gust=G(Distance(x+y*.35,t*.14,1),.12);
    hue=.45+1.4*gust+.26*y;
    return .21+.44*G(y-dune,.14)+.64*gust*(.45+.55*Pulse(col*1.19-row*1.7-t*1.9));
   case "Тропики":
    double frond=Distance(col+(1-y)*Math.Sin(t*.55+col*.23)*2.5,2,7);
    hue=1+.88*Math.Sin(col*.29+row*.74+t*.23);
    return .21+.58*G(Math.Abs(frond)-y*2.8,.68)*(1-.44*y)+.38*G(y-.82-.13*Math.Sin(x*11+t*.7),.15);
   case "Фиолетовая ночь":
    double skyline=.68+.12*Math.Sin(Math.Floor(col*.44)*2.9);
    hue=.65+1.1*(1-y)+.18*Math.Sin(t*.24);
    return .19+.43*G(y-skyline,.15)+.49*G(Distance(x+y*.40,t*.13,1),.076)*G(y-.24,.26)
     +.20*Pulse(col*2.1+t*.53)*y*y;
   case "Рубин и сапфир":
    double left=G(Math.Abs(x-.28)-.18*Pulse(t*.58)*(1.1-Math.Abs(y-.5)),.066);
    double right=G(Math.Abs(x-.72)-.23*Pulse(t*.58+Math.PI)*(1.1-Math.Abs(y-.5)),.067);
    hue=2*x+.28*Math.Sin(t*.45+y);
    return .22+.64*Math.Max(left,right)+.30*G(y-.5,.16)*G(x-.5,.26)*Pulse(t*1.16);
   case "Лимон и лайм":
    double radialX=Distance(x,.25,.5)*4,radialY=(y-.5)*1.7;
    double wheel=Math.Atan2(radialY,radialX)+(x<.5?1:-1)*t*.44;
    double rind=Math.Sqrt(radialX*radialX+radialY*radialY);
    hue=x<.5?.23+ .4*Pulse(wheel):1.3+.4*Pulse(wheel);
    return .23+.48*G(rind-.82,.14)+.47*Math.Pow(Pulse(wheel*5),3)*G(rind-.45,.31);
   default:
    hue=x*2.6+y*.37+t*.19;
    return .85+.15*Pulse(x*7-t*.28);
  }
 }

 double Dragon(int row,int col,out double hue) {
  // The head sweeps from side to side; the body follows its previous positions.
  double level=.17+.16*G(row-4.6,.90)*Pulse(col*.6+phase*.46);
  hue=.4;
  for(int segment=6;segment>=0;segment--){
   double time=phase-segment*.36;
   double headX=(width-1)*(.50+.35*Math.Sin(time*.34));
   double headY=2.45+1.15*Math.Sin(time*.79);
   double scale=1-segment*.07;
   double body=scale*G(col-headX,.65+scale*.37)*G(row-headY,.55+scale*.19);
   if(body>level){level=body;hue=1.7-segment*.17;}
   if(segment!=0)continue;
   double forward=(col-headX)*(Math.Cos(time*.34)>=0?1:-1);
   double breath=G(forward-3.1,1.5)*G(row-headY,.54+Math.Max(0,forward)*.10)
    *Math.Pow(Pulse(time*.96),3);
   if(breath>level){level=breath;hue=2;}
  }
  return level;
 }

 double Phoenix(int row,int col,out double hue) {
  double x=col/(width-1.0);
  double center=.50+.27*Math.Sin(phase*.28);
  double span=Math.Abs(x-center);
  double lift=2.45+.90*Math.Cos(phase*.49);
  double wing=lift+span*(6+8*Math.Sin(phase*.85));
  double feathers=G(row-wing,.63)*G(span-.13,.096);
  double body=G(x-center,.047)*G(row-lift,.92);
  double sparks=Streak(row,col,1.47,true);
  hue=.42+1.5*Math.Max(body,feathers);
  return .17+.76*Math.Max(body,feathers)+.46*sparks;
 }

 double LiquidMetal(double x,double y,out double hue) {
  double fold=Math.Sin(x*8+phase*.41)+.67*Math.Cos(y*6-x*3-phase*.34);
  double shine=G(fold,.21);
  hue=.45+1.48*shine+.30*Pulse(fold*4);
  return .20+.65*shine+.24*G(fold-.85,.27);
 }

 double Magma(double x,double y,out double hue) {
  double fault=Math.Sin(x*11+y*3+phase*.32)*Math.Cos(y*6-x*4-phase*.23);
  double crack=G(fault,.13);
  hue=.45+1.53*crack;
  return .20+.68*crack*(.55+.45*Pulse(x*8-y*5-phase*.88))+.19*Pulse(fault*4);
 }
}
}

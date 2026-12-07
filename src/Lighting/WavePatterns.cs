using System;
namespace MacroPadStudio {
public enum WavePattern { Rows,Snake,Diagonal,Random,Horizontal,Vertical,Rings,Spiral,Stars,PaletteFlow,Spiral2,CyberpunkFlow,Plasma,Vortex,ColorRain,Interference,LavaFlow,AuroraFlow,Starfield,Lightning,Radar,Checkerboard,Comets,Beacon,RainDrops,NeonShutters,ArcadeBlocks,Campfire,Hourglass,Equalizer,Kaleidoscope,Sos,ReflectingScanner,ArrowMarquee,TeslaArc,CityWindows,PixelShapes,PixelUfo,PixelRocket,PixelSatellite,PixelJellyfish,PixelCat,PixelButterfly,PixelHeart,PixelGhost,PixelInvader,PixelChomper,PixelGhostLantern,PixelYinYang,PixelCyclops,PixelCrab,PixelBat,PixelRobot,PixelFrog,PixelPortal,PixelDice,FourOrbitLights }
public static class WavePatterns {
 public static readonly string[] Names={"Бегущая волна","Змейка","Диагональная волна","Случайные огоньки","Волна слева направо","Волна сверху вниз","Круги от центра","Спираль","Звёздное мерцание","Перелив палитры","Спираль 2","Киберпанк · неоновые потоки","Плазма","Цветной вихрь","Цветной дождь","Пересечение волн","Лавовая лампа","Ленты сияния","Звёзды","Молнии","Радар","Шахматный пульс","Встречные кометы","Маяки","Капли дождя","Неоновые створки","Блоки аркады","Пиксельный костёр","Песочные часы","Эквалайзер","Калейдоскоп","Сигнальный огонь SOS","Сканер с отражением","Бегущая стрелка","Дуга Теслы","Городские окна","Пиксельные фигуры","НЛО в ночи","Старт ракеты","Спутник на орбите","Медуза","Пиксельный кот","Бабочка","Живое сердце","Пиксельный призрак","Космический захватчик","Аркадный прожора","Привидение с огоньком","Инь-ян","Циклоп","Краб","Летучая мышь","Робот-маяк","Лягушка","Пиксельный портал","Игральный кубик",OrbitLights.PresetName};
 public static readonly string[] Descriptions={"Слева направо, ряд за рядом.","Ваш цикл: вниз по рядам, затем от * через 123/ и +654 к 7.","Свет движется по диагонали из верхнего левого угла.","Огоньки плавно появляются на случайных клавишах.","Световой фронт проходит по столбцам.","Световой фронт проходит по рядам сверху вниз.","Световые кольца расходятся от центра.","Ваш маршрут: четыре разных захода в центр по замкнутому циклу.","Независимые плавные мерцания на всех клавишах.","Плавные переливы между цветами выбранной схемы.","Четыре коротких захода в центр: после каждого угла — новый вход.","Бирюзовые, фиолетовые и розовые потоки плавно пересекают клавиши.","Мягкие цветовые облака перетекают друг в друга.","Цветовые рукава вращаются вокруг центра.","По столбцам текут разноцветные струи с разной скоростью.","Две цветовые волны пересекаются и меняют рисунок.","Тёплые цветовые пятна медленно поднимаются вверх.","Изогнутые ленты света плавно движутся по клавишам.","Одинокие звёзды долго пульсируют на фоне ночного неба. Одновременно не больше четырёх.","Хаотичная гроза: разряды в разных местах, неравные паузы и от одной до пяти вспышек.","Луч обходит сетку по кругу и оставляет затухающий след.","Две группы клавиш дышат в противофазе, как клетки шахматной доски.","Две кометы летят навстречу друг другу по внешнему контуру.","Свет по очереди разгорается в каждом из четырёх углов.","Отдельные капли падают по столбцам с разными паузами.","Две полосы света расходятся от центра и сходятся обратно.","Разноцветные блоки 2 × 2 по очереди падают и затухают.","Угли остаются тёплыми, языки огня поднимаются с разной высотой.","Песок уходит из верхней чаши и постепенно собирается в нижней.","Четыре столбца света набирают и сбрасывают высоту в своём ритме.","Движение повторяется зеркально во всех четырёх углах.","Три коротких, три длинных и три коротких сигнала с паузой.","Узкая диагональная полоса отскакивает от края и меняет свой цвет.","Пиксельная стрелка проплывает через поле слева направо.","Светящаяся дуга извивается между верхним и нижним краями.","Окна загораются по одному и гаснут через несколько секунд.","Крест, ромб, рамка и другие фигуры плавно сменяют друг друга.","Тарелка парит на фиолетовом фоне и водит лучом.","Ракета поднимается над меняющимся пламенем на синем фоне.","Спутник разворачивает панели на фоне тёмного космоса.","Медуза сжимает купол и перебирает щупальцами на морском фоне.","Кот двигает ушами и моргает. Вокруг темно.","Бабочка раскрывает и складывает крылья на тёмном паде.","Сердце делает два удара и выдерживает паузу. Вокруг темно.","Призрак покачивается и перебирает краями плаща. Вокруг темно.","Зелёный, голубой и розовый захватчики сменяют друг друга, двигают лапками и выпускают янтарные залпы.","Зубастый герой раскрывает пасть и ловит светящиеся точки.","Фиолетовое привидение качается рядом с блуждающим янтарным огоньком.","Две контрастные половины с точками плавно вращаются внутри круга.","Циклоп водит глазом и время от времени моргает.","Краб по очереди поднимает клешни на тёмном морском фоне.","Летучая мышь взмахивает крыльями, глаза остаются красными.","Робот смотрит по сторонам и мигает антенной.","Лягушка моргает и надувает щёки.","Рамка раскрывается вокруг светящегося центра.","Грани кубика по очереди мелькают и останавливаются.","Два огонька бегут по противоположным сторонам периметра. За каждым одна клавиша на половине яркости."};
 static readonly int[] Snake={0,1,2,3,7,6,5,4,8,9,10,11,15,14,13,12,8,9,10,11,7,6,5,4};
 static readonly int[] SpiralLoop={0,1,2,6,10,9,5,1,2,3,7,11,10,9,5,6,7,11,15,14,13,9,5,6,10,14,13,12,8,4,5,6,10,9,8,4};
 static readonly int[] Spiral2Loop={0,1,5,6,2,3,7,6,10,11,15,14,10,9,13,12,8,9,5,4};
 // One birth per eight phase units; lifetimes stay below four birth intervals.
 // Even fading stars count towards the strict four-star limit.
 static readonly int[] StarOrder={0,15,3,12,5,10,6,9,1,14,2,13,4,11,7,8};
 static double StarfieldLevel(int physical,double phase){
  int latest=(int)Math.Floor(phase/8.0);
  for(int birth=latest-3;birth<=latest;birth++){
   int target=StarOrder[(birth%16+16)%16];if(target!=physical)continue;
   double age=phase-birth*8.0,duration=20+(Hash(birth+171)%501)/100.0;
   if(age<=0||age>=duration)return 0;
   double rise=Math.Min(1,age/2.0),fall=Math.Min(1,(duration-age)/2.0);
   rise=rise*rise*(3-2*rise);fall=fall*fall*(3-2*fall);
   double pulse=.55+.45*(1+Math.Sin(age*Math.PI*2/3.4+(Hash(birth+71)%100)/100.0))/2;
   return rise*fall*pulse;
  }
  return 0;
 }
 static double Gaussian(double distance,double width){width*=.85;return Math.Exp(-distance*distance/(2*width*width));}
 static double Wrapped(double coordinate,double head,double period){return (coordinate-head+period*1.5)%period-period*.5;}
 static uint Hash(int value){unchecked{uint x=(uint)value+0x9e3779b9;x=(x^(x>>16))*0x85ebca6b;x=(x^(x>>13))*0xc2b2ae35;return x^(x>>16);}}
 public static double Level(WavePattern pattern,int physical,double phase){if(PixelFigureEffects.IsFigure(pattern))return PixelFigureEffects.Level(pattern,physical,phase);int row=physical/4,col=physical%4;switch(pattern){
  case WavePattern.Rows:double d=Wrapped(physical,phase%16,16);return Gaussian(d,d>0?1:1.6);
  case WavePattern.Snake:double snakeLevel=0;for(int rank=0;rank<Snake.Length;rank++)if(Snake[rank]==physical){double snake=Wrapped(rank,phase%Snake.Length,Snake.Length);snakeLevel=Math.Max(snakeLevel,Gaussian(snake,snake>0?1:1.6));}return snakeLevel;
  case WavePattern.Diagonal:return Gaussian(Wrapped(row+col,phase%8,8),.7);
  case WavePattern.Horizontal:return Gaussian(Wrapped(col,(phase*.5)%4,4),.65);
  case WavePattern.Vertical:return Gaussian(Wrapped(row,(phase*.5)%4,4),.65);
  case WavePattern.Rings:double radius=Math.Sqrt((row-1.5)*(row-1.5)+(col-1.5)*(col-1.5));return Gaussian(Wrapped(radius,(phase*.45)%4,4),.38);
  case WavePattern.Spiral:case WavePattern.Spiral2:var loop=pattern==WavePattern.Spiral?SpiralLoop:Spiral2Loop;double spiralLevel=0;for(int rank=0;rank<loop.Length;rank++)if(loop[rank]==physical||15-loop[rank]==physical){double spiral=Wrapped(rank,phase%loop.Length,loop.Length);spiralLevel=Math.Max(spiralLevel,Gaussian(spiral,.85));}return spiralLevel;
  case WavePattern.Random:double at=phase*.8,level=0;int center=(int)Math.Floor(at);for(int n=center-4;n<=center+4;n++)if(Hash(n)%16==physical)level=Math.Max(level,Gaussian(at-n,.6));return level;
  case WavePattern.Stars:double shift=(Hash(physical)%10000)/10000.0*Math.PI*2;double rate=.35+(Hash(physical+71)%1000)/1600.0;return Math.Pow((1+Math.Sin(phase*rate+shift))*.5,5);
  case WavePattern.Starfield:return StarfieldLevel(physical,phase);
  case WavePattern.FourOrbitLights:return OrbitLights.Level(physical,phase);
  case WavePattern.Lightning:return StormEffects.Level(physical,phase);
  case WavePattern.PaletteFlow:case WavePattern.CyberpunkFlow:case WavePattern.Plasma:case WavePattern.Vortex:case WavePattern.ColorRain:case WavePattern.Interference:case WavePattern.LavaFlow:case WavePattern.AuroraFlow:return 1;
  default:return KineticEffects.Level(pattern,row,col,phase);
 }}
}
}

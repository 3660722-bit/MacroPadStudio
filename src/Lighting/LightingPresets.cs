using System;
using System.Drawing;
using System.Collections.Generic;
namespace MacroPadStudio {
public sealed class LightingPreset {
 public string Name,Description;public bool SoftwareWave;public WaveConfig SavedWave;public int Mode,Speed=2;public Color[] Colors;public byte[] CustomLight;public Color[] PerKeyColors;
 public override string ToString(){return Name;}
 public byte[] Light(byte[] basis){if(CustomLight!=null)return (byte[])CustomLight.Clone();var a=(byte[])basis.Clone();a[2]=(byte)Mode;a[3]=4;a[4]=(byte)Speed;a[5]=0;a[6]=(byte)(Mode>0&&Mode<5?1:0);if(Colors.Length>0&&Mode>0&&Mode<5)LightingColor.Encode(Colors[0],a);SettingsCodec.ValidateLight(a);return a;}
 public Color KeyColor(int position){if(PerKeyColors!=null&&PerKeyColors.Length>=16)return PerKeyColors[position%16];double t=(position%16)/15.0*(Colors.Length-1);int i=Math.Min(Colors.Length-2,(int)t);if(Colors.Length==1)return Colors[0];double f=t-i;var a=Colors[i];var b=Colors[i+1];return Color.FromArgb((int)(a.R+(b.R-a.R)*f),(int)(a.G+(b.G-a.G)*f),(int)(a.B+(b.B-a.B)*f));}
 public static List<LightingPreset> All(){var list=new List<LightingPreset>();string[] names={"Матрица","Ледяное дыхание","Пульс лавы","Дыхание лаванды","Золотое дыхание","Розовый пульс","Бирюзовый прилив","Алый прилив","Лунный прилив","Зелёный отклик","Фиолетовый отклик","Янтарный отклик","Чистый белый","Тихий изумруд","Синий час","Без подсветки"};int[] modes={2,2,2,2,2,2,4,4,4,3,3,3,1,1,1,0};Color[] colors={Color.Lime,Color.Cyan,Color.OrangeRed,Color.MediumPurple,Color.Gold,Color.DeepPink,Color.Turquoise,Color.Crimson,Color.LightSteelBlue,Color.LimeGreen,Color.BlueViolet,Color.Orange,Color.White,Color.MediumSeaGreen,Color.RoyalBlue,Color.Black};for(int i=0;i<names.Length;i++)list.Add(new LightingPreset{Name=names[i],Mode=modes[i],Speed=i%3+1,Colors=new[]{colors[i]},Description=modes[i]==0?"Светодиоды выключены.":modes[i]==1?"Постоянный цвет. Работает в памяти пада.":modes[i]==2?"Плавное дыхание одним цветом. Работает в памяти пада.":modes[i]==3?"Встроенный отклик на нажатие. Предпросмотр условный.":"Встроенный прилив одним цветом. Предпросмотр приблизительный."});
 Add(list,"Северное сияние",Color.FromArgb(30,255,110),Color.FromArgb(0,190,220),Color.FromArgb(140,40,255));Add(list,"Киберпанк",Color.Cyan,Color.BlueViolet,Color.DeepPink);Add(list,"Закат",Color.Gold,Color.OrangeRed,Color.DeepPink);Add(list,"Лёд",Color.White,Color.LightSkyBlue,Color.DodgerBlue);Add(list,"Лава",Color.DarkRed,Color.Red,Color.Orange);Add(list,"Океан",Color.MidnightBlue,Color.DodgerBlue,Color.Turquoise);Add(list,"Аркада",Color.Magenta,Color.BlueViolet,Color.Cyan);Add(list,"Лес",Color.DarkGreen,Color.LimeGreen,Color.Gold);Add(list,"Сахарная вата",Color.LightPink,Color.MediumPurple,Color.LightSkyBlue);Add(list,"Медь",Color.FromArgb(75,22,10),Color.Chocolate,Color.Gold);Add(list,"Фиолетовая ночь",Color.FromArgb(20,0,70),Color.BlueViolet,Color.HotPink);Add(list,"Спектр",Color.Red,Color.Gold,Color.Lime,Color.Cyan,Color.Blue,Color.Magenta);

 Add(list,"Персиковый рассвет",Color.PeachPuff,Color.Coral,Color.HotPink);Add(list,"Полярная ночь",Color.MidnightBlue,Color.Teal,Color.Aquamarine);Add(list,"Лазер",Color.Lime,Color.Yellow,Color.Cyan);Add(list,"Дракон",Color.DarkRed,Color.OrangeRed,Color.Gold);Add(list,"Сакура",Color.White,Color.LightPink,Color.DeepPink);Add(list,"Слива",Color.Indigo,Color.DarkViolet,Color.Plum);Add(list,"Морская пена",Color.Teal,Color.Turquoise,Color.Honeydew);Add(list,"Песчаная буря",Color.SaddleBrown,Color.DarkOrange,Color.Khaki);Add(list,"Тропики",Color.LimeGreen,Color.Yellow,Color.HotPink);Add(list,"Ретро 80",Color.Blue,Color.Magenta,Color.Orange);Add(list,"Облачный атлас",Color.LightBlue,Color.White,Color.Lavender);Add(list,"Рубин и сапфир",Color.Crimson,Color.Purple,Color.RoyalBlue);Add(list,"Феникс",Color.Purple,Color.Crimson,Color.Gold);Add(list,"Черника со льдом",Color.DarkSlateBlue,Color.SlateBlue,Color.Cyan);Add(list,"Чёрная смородина",Color.FromArgb(25,0,45),Color.Purple,Color.MediumVioletRed);Add(list,"Лимон и лайм",Color.Yellow,Color.Chartreuse,Color.ForestGreen);
 string[] pulseNames={"Изумруд","Сапфир","Рубин","Аметист","Мята","Коралл","Фуксия","Лимон","Лёд","Медь","Лаванда","Аквамарин"};Color[] pulseColors={Color.LimeGreen,Color.RoyalBlue,Color.Crimson,Color.BlueViolet,Color.MediumSpringGreen,Color.Coral,Color.DeepPink,Color.Yellow,Color.LightCyan,Color.Chocolate,Color.MediumPurple,Color.Aquamarine};for(int i=0;i<pulseNames.Length;i++){foreach(int speed in new[]{0,4})list.Add(new LightingPreset{Name=(speed==0?"Медленное дыхание · ":"Быстрый пульс · ")+pulseNames[i],Mode=2,Speed=speed,Colors=new[]{pulseColors[i]},Description="Встроенное дыхание, "+(speed==0?"минимальная":"максимальная")+" скорость. Работает без программы; анимация на схеме приблизительная."});list.Add(new LightingPreset{Name="Прилив · "+pulseNames[i],Mode=4,Speed=2,Colors=new[]{pulseColors[i]},Description="Цветной встроенный прилив. Сохраняется в памяти пада."});}
 AddMotion(list,"Плазменная туманность",WavePattern.Plasma,2,Color.FromArgb(30,5,95),Color.DeepPink,Color.Cyan);
 AddMotion(list,"Космический вихрь",WavePattern.Vortex,2,Color.Indigo,Color.DodgerBlue,Color.HotPink);
 AddMotion(list,"Неоновый дождь",WavePattern.ColorRain,3,Color.FromArgb(0,15,30),Color.Cyan,Color.Lime);
 AddMotion(list,"Голограмма",WavePattern.Interference,2,Color.DeepSkyBlue,Color.BlueViolet,Color.Magenta);
 AddMotion(list,"Лавовая лампа",WavePattern.LavaFlow,1,Color.DarkRed,Color.OrangeRed,Color.Gold);
 AddMotion(list,"Полярные ленты",WavePattern.AuroraFlow,1,Color.FromArgb(0,20,45),Color.MediumSpringGreen,Color.BlueViolet);
 AddMotion(list,"Солнечный вихрь",WavePattern.Vortex,2,Color.Crimson,Color.Orange,Color.Yellow);
 AddMotion(list,"Жидкий металл",WavePattern.Plasma,1,Color.FromArgb(15,30,55),Color.SteelBlue,Color.LightCyan);
 AddMotion(list,"Лавовая плазма",WavePattern.Plasma,2,Color.FromArgb(75,0,8),Color.OrangeRed,Color.Gold);
 AddMotion(list,"Звёзды",WavePattern.Starfield,1,Color.LightSkyBlue,Color.White,Color.PaleGoldenrod);
 AddMotion(list,"Молнии",WavePattern.Lightning,2,Color.FromArgb(230,235,255),Color.FromArgb(245,250,255),Color.White);
 AddMotion(list,"Радар",WavePattern.Radar,2,Color.Chartreuse,Color.SpringGreen);
 AddMotion(list,"Шахматный пульс",WavePattern.Checkerboard,1,Color.DeepPink,Color.Cyan);
 AddMotion(list,"Встречные кометы",WavePattern.Comets,2,Color.MediumSlateBlue,Color.Orange,Color.LightCyan);
 AddMotion(list,"Маяки",WavePattern.Beacon,2,Color.OrangeRed,Color.Gold,Color.MediumSpringGreen,Color.DodgerBlue);
 AddMotion(list,"Капли дождя",WavePattern.RainDrops,2,Color.DeepSkyBlue,Color.Aquamarine,Color.RoyalBlue,Color.LightCyan);
 AddMotion(list,"Неоновые створки",WavePattern.NeonShutters,2,Color.Fuchsia,Color.MediumSlateBlue,Color.Cyan);
 AddMotion(list,"Блоки аркады",WavePattern.ArcadeBlocks,2,Color.Gold,Color.MediumSpringGreen,Color.DeepPink,Color.DeepSkyBlue);
 AddMotion(list,"Пиксельный костёр",WavePattern.Campfire,2,Color.DarkRed,Color.OrangeRed,Color.Gold,Color.PaleGoldenrod);
 AddMotion(list,"Песочные часы",WavePattern.Hourglass,1,Color.SaddleBrown,Color.Gold,Color.PeachPuff);
 AddMotion(list,"Эквалайзер",WavePattern.Equalizer,2,Color.SeaGreen,Color.Chartreuse,Color.Gold,Color.OrangeRed);
 AddMotion(list,"Калейдоскоп",WavePattern.Kaleidoscope,2,Color.Turquoise,Color.HotPink,Color.BlueViolet,Color.Gold);
 AddMotion(list,"Сигнальный огонь SOS",WavePattern.Sos,2,Color.Firebrick,Color.OrangeRed,Color.White);
 AddMotion(list,"Сканер с отражением",WavePattern.ReflectingScanner,2,Color.DeepSkyBlue,Color.MediumPurple,Color.Fuchsia);
 AddMotion(list,"Бегущая стрелка",WavePattern.ArrowMarquee,2,Color.MediumSpringGreen,Color.Turquoise,Color.White);
 AddMotion(list,"Дуга Теслы",WavePattern.TeslaArc,3,Color.BlueViolet,Color.DeepSkyBlue,Color.White);
 AddMotion(list,"Городские окна",WavePattern.CityWindows,1,Color.Gold,Color.OrangeRed,Color.LightSkyBlue);
 AddMotion(list,"Пиксельные фигуры",WavePattern.PixelShapes,1,Color.Turquoise,Color.HotPink,Color.Gold,Color.Chartreuse,Color.DodgerBlue);
 AddMotion(list,"НЛО в ночи",WavePattern.PixelUfo,2,Color.Chartreuse,Color.SpringGreen,Color.LightCyan);
 AddMotion(list,"Старт ракеты",WavePattern.PixelRocket,2,Color.OrangeRed,Color.Gold,Color.White);
 AddMotion(list,"Спутник на орбите",WavePattern.PixelSatellite,1,Color.Cyan,Color.DodgerBlue,Color.White);
 AddMotion(list,"Медуза",WavePattern.PixelJellyfish,1,Color.HotPink,Color.MediumPurple,Color.MediumSpringGreen);
 AddMotion(list,"Пиксельный кот",WavePattern.PixelCat,1,Color.Orange,Color.Gold,Color.PeachPuff);
 AddMotion(list,"Бабочка",WavePattern.PixelButterfly,2,Color.Fuchsia,Color.DeepSkyBlue,Color.Turquoise);
 AddMotion(list,"Живое сердце",WavePattern.PixelHeart,2,Color.Red,Color.DeepPink);
 AddMotion(list,"Пиксельный призрак",WavePattern.PixelGhost,2,Color.LightCyan,Color.MediumPurple,Color.White);
 AddMotion(list,"Космический захватчик",WavePattern.PixelInvader,2,Color.LawnGreen,Color.DeepSkyBlue,Color.DeepPink,Color.Orange);
 AddMotion(list,"Аркадный прожора",WavePattern.PixelChomper,2,Color.Gold,Color.DarkOrange,Color.Turquoise);
 AddMotion(list,"Привидение с огоньком",WavePattern.PixelGhostLantern,1,Color.MediumSlateBlue,Color.LightPink,Color.Gold);
 AddMotion(list,"Инь-ян",WavePattern.PixelYinYang,1,Color.FromArgb(25,235,255),Color.FromArgb(209,32,155));
 AddMotion(list,"Циклоп",WavePattern.PixelCyclops,2,Color.FromArgb(77,44,186),Color.White,Color.LawnGreen);
 AddMotion(list,"Краб",WavePattern.PixelCrab,2,Color.Crimson,Color.OrangeRed,Color.Gold);
 AddMotion(list,"Летучая мышь",WavePattern.PixelBat,2,Color.Indigo,Color.BlueViolet,Color.OrangeRed);
 AddMotion(list,"Робот-маяк",WavePattern.PixelRobot,2,Color.RoyalBlue,Color.Aquamarine,Color.Orange);
 AddMotion(list,"Лягушка",WavePattern.PixelFrog,1,Color.LimeGreen,Color.Chartreuse,Color.PaleGreen);
 AddMotion(list,"Пиксельный портал",WavePattern.PixelPortal,2,Color.DeepSkyBlue,Color.MediumVioletRed,Color.White);
 AddMotion(list,"Игральный кубик",WavePattern.PixelDice,2,Color.Gold,Color.HotPink);
 AddMotion(list,OrbitLights.PresetName,WavePattern.FourOrbitLights,2,Color.Cyan,Color.HotPink);
 Color[] animatedColors={Color.MediumPurple,Color.Cyan,Color.BlueViolet,Color.Gold,Color.Turquoise,Color.DodgerBlue,Color.HotPink,Color.Orange,Color.LightSkyBlue};for(int pattern=8;pattern>=0;pattern--){var cfg=new WaveConfig{Pattern=(WavePattern)pattern,Red=animatedColors[pattern].R,Green=animatedColors[pattern].G,Blue=animatedColors[pattern].B};list.Insert(0,new LightingPreset{Name=cfg.Name,Mode=5,SoftwareWave=true,SavedWave=cfg,Speed=2,Colors=new[]{cfg.Color},Description=WavePatterns.Descriptions[pattern]+" Цвет и скорость настраиваются. Работает с программой, включая трей."});}return list;}
 static void AddMotion(List<LightingPreset> list,string name,WavePattern pattern,int speed,params Color[] colors){list.Add(new LightingPreset{Name=name,Mode=5,Speed=speed,SoftwareWave=true,SavedWave=new WaveConfig{Pattern=pattern,PaletteName=name,Palette=Array.ConvertAll(colors,c=>c.ToArgb()),Speed=speed,Red=colors[0].R,Green=colors[0].G,Blue=colors[0].B},Colors=colors,Description=WavePatterns.Descriptions[(int)pattern]+" Цвета и скорость настраиваются. Работает с программой, включая трей."});}
 static void Add(List<LightingPreset> list,string name,params Color[] colors){list.Add(new LightingPreset{Name=name,Mode=5,SoftwareWave=true,SavedWave=new WaveConfig{Pattern=name=="Киберпанк"?WavePattern.CyberpunkFlow:WavePattern.PaletteFlow,PaletteName=name,Palette=Array.ConvertAll(colors,c=>c.ToArgb()),Red=colors[0].R,Green=colors[0].G,Blue=colors[0].B},Colors=colors,Description="Плавные переливы в пределах цветовой схемы. Скорость и цвета настраиваются. Работает с программой, включая трей."});}
}
}

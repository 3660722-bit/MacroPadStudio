using System;

namespace MacroPadStudio {
static class OrbitLights {
 internal const double StepsPerPhase=2;
 internal const string PresetName="Два огонька";
 const string PreviousName="Четыре огонька";
 internal static string CurrentName(string name){return name==PreviousName?PresetName:name;}
 internal static void UpgradeSavedWave(WaveConfig wave){
  if(wave==null||wave.Pattern!=WavePattern.FourOrbitLights||
   (wave.PaletteName!=PreviousName&&wave.SourcePreset!=PreviousName))return;
  wave.PaletteName=CurrentName(wave.PaletteName);
  wave.SourcePreset=CurrentName(wave.SourcePreset);
  if(wave.Palette!=null&&wave.Palette.Length>2)Array.Resize(ref wave.Palette,2);
 }
 static readonly int[] Clockwise={0,1,2,3,7,11,15,14,13,12,8,4};
 const int Spacing=6;

 static int RelativePosition(int physical,double phase){
  int rank=Array.IndexOf(Clockwise,physical);
  if(rank<0)return -1;
  int step=(int)Math.Floor((phase*StepsPerPhase)%Clockwise.Length);
  return (rank-step+Clockwise.Length)%Clockwise.Length;
 }
 internal static double Level(int physical,double phase){
  int position=RelativePosition(physical,phase);
  if(position<0)return 0;
  double progress=phase*StepsPerPhase;
  progress-=Math.Floor(progress);
  double blend=progress*progress*(3-2*progress);
  switch(position%Spacing){
   case 0:return 1-.5*blend;
   case 1:return blend;
   case Spacing-1:return .5*(1-blend);
   default:return 0;
  }
 }
 internal static int ColorPosition(int physical,double phase){
  int position=RelativePosition(physical,phase);
  return position<0?0:((position+1)%Clockwise.Length)/Spacing;
 }
}
}

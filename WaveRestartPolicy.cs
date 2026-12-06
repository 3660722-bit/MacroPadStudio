using System;
using System.Diagnostics;

namespace MacroPadStudio {
sealed class WaveRestartPolicy {
 bool displayOff;
 public static bool FrameOverdue(long lastFrame,long now){
  return lastFrame>0&&now-lastFrame>=5*Stopwatch.Frequency;
 }
 public bool DisplayChanged(int state){
  if(state==0){displayOff=true;return false;}
  if(state!=1||!displayOff)return false;
  displayOff=false;
  return true;
 }
}
}

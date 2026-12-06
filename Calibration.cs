using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed class Calibration:IDisposable {
 readonly InputMonitor monitor;readonly Action<int,string> show;readonly Action<string> log;readonly int[] wire=Enumerable.Range(0,28).ToArray();readonly StringBuilder evidence=new StringBuilder();int step=-1;DateTime last;string lastSignature="";readonly string output;
 public bool Active {get{return step>=0;}}
 public int ObservedWire(int physical){return wire[physical];}
 public bool DirectionChecked(int dial){return step>16+dial*3+2 || step==-1 && evidence.ToString().Contains("pass=2 | physical=27");}
 public Calibration(IntPtr window,Action<int,string> update,Action<string> append){monitor=new InputMonitor(window);show=update;log=append;output=Path.Combine(Program.Data,"physical-check-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt");monitor.Observed+=Observe;}
 public void Start(){if(Assignments.Current==null)throw new InvalidOperationException("Сначала прочитайте назначения");step=0;last=DateTime.MinValue;evidence.AppendLine("Проверка поведения, два прохода. Индексы по карте производителя; одинаковые назначения не доказывают уникальный индекс.");Next();}
 public void Process(IntPtr raw){monitor.Process(raw);}
 public static string Instruction(int physical){if(physical<16){string label=Assignments.Current==null?"?":Assignments.Current[physical].Name.Replace("Num ","").Replace("Enter","↵");return "Нажмите подсвеченную клавишу «"+label+"».";}int dial=(physical-16)/3,action=(physical-16)%3;string name=dial<2?"верхнюю "+(dial==0?"левую":"правую")+" крутёлку":(dial==2?"верхний":"нижний")+" большой диск";return action==0?"Нажмите "+name+" по центру.":"Поверните "+name+" на один шаг "+(action==1?"ПРОТИВ":"ПО")+" часовой стрелки.";}
 void Next(){if(step==56){step=-1;File.WriteAllText(output,evidence+"\r\nДва прохода завершены. Дублирующиеся назначения проверяют поведение, не уникальность индекса.");CalibrationStore.Save(wire,output);show(-1,"Два прохода завершены. Карта и направления сохранены на компьютере.");log("Проверка завершена: "+output);return;}int n=step%28;show(n,Instruction(n)+"   ·   Проход "+(step/28+1)+" из 2");}
 void Observe(InputObservation observation){if(step<0)return;log("Устройство: "+observation.Description+" ["+observation.Raw+"]");string signature=observation.Type+":"+observation.A+":"+observation.B+":"+observation.C;if(signature==lastSignature&&(DateTime.UtcNow-last).TotalMilliseconds<150)return;int physical=step%28;int expected=wire[physical];var a=Assignments.Current;int match=-1;
  if(physical<16 || (physical-16)%3==0){if(observation.Matches(a[expected]))match=expected;}
  else {int first=16+((physical-16)/3)*3+1;if(step<28){foreach(int candidate in new[]{first,first+1})if(observation.Matches(a[candidate]))match=candidate;if((physical-16)%3==2 && match==wire[physical-1])match=-1;}else if(observation.Matches(a[expected]))match=expected;}
  if(match<0){show(physical,"Получено: «"+observation.Description+"». "+Instruction(physical));return;}
  wire[physical]=match;last=DateTime.UtcNow;lastSignature=signature;evidence.AppendLine(DateTimeOffset.Now.ToString("o")+" | pass="+(step/28+1)+" | physical="+physical+" | wire="+match+" | "+Instruction(physical)+" | "+observation.Description+" | "+observation.Raw+" | "+observation.Path);File.WriteAllText(output,evidence.ToString());step++;Next();
 }
 public void Dispose(){step=-1;monitor.Dispose();}
}
}

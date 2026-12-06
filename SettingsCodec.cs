using System;
using System.Collections.Generic;
using System.Linq;

namespace MacroPadStudio {
public sealed class MacroEvent {
 public int Kind=2,Code,Delay;public bool Press=true;
}
public static class SettingsCodec {
 public static void ValidateKey(int index,Assignment a){if(index<0||index>=28||a==null)throw new InvalidOperationException(L10n.T("Неверный элемент"));if(!new byte[]{16,17,19,31,32,48,64,96}.Contains(a.Type))throw new InvalidOperationException(L10n.T("Неподтверждённый тип назначения"));if(a.Type==96&&(a.A>15||a.B<1||a.C>3))throw new InvalidOperationException(L10n.T("Неверный запуск макроса"));if(a.Type==31&&!new byte[]{0,1,2,4,5,6,19,20,25}.Contains(a.A))throw new InvalidOperationException(L10n.T("Неизвестная функция устройства"));}
 public static byte[] PrepareLight(byte[] desired,byte[] current){ValidateLight(desired);ValidateLight(current);var value=desired.ToArray();if(value[2]==5){value[4]=current[4];value[5]=current[5];for(int i=7;i<11;i++)value[i]=current[i];}else if(value[2]>0&&value[2]<5){
  if(value[6]==1)value[7]=0;
  else{
   if(value[7]>7)value[7]=7;
   Array.Copy(current,8,value,8,3);
  }
 }return value;}
 public static byte[] LightReadback(byte[] command){ValidateLight(command);var result=command.ToArray();if(result[2]==0)Array.Clear(result,1,result.Length-1);if(result[2]>0&&result[2]<5&&result[6]==1)result[7]=255;if(result[2]==5)result[7]=(byte)(result[6]==0?7:255);return result;}
 public static void ValidateLight(byte[] a){if(a==null||a.Length!=11||a[0]!=1||a[2]>5||a[3]>4||a[4]>4||a[5]>1||a[6]>1||(a[2]==0&&a[6]!=0))throw new InvalidOperationException(L10n.T("Неверные параметры подсветки"));}
 public static List<MacroEvent>[] DecodeMacros(byte[] blob){if(blob==null||blob.Length!=4096)throw new InvalidOperationException(L10n.T("Неполная область макросов"));var slots=new List<MacroEvent>[32];for(int slot=0;slot<32;slot++){var list=new List<MacroEvent>();slots[slot]=list;int low=blob[slot*2],high=blob[slot*2+1],p=low|high<<8;if(p==65535||low==0)continue;if(p<64||p>4092||p%4!=0)throw new InvalidOperationException(L10n.T("Неверный указатель макроса ")+slot);bool ended=false;for(;p<=4092;p+=4){int flags=blob[p+2];if(flags==0){ended=true;break;}int kind=flags&63;if(kind<2||kind>5)throw new InvalidOperationException(L10n.T("Неизвестный тип события макроса"));list.Add(new MacroEvent{Kind=kind,Code=blob[p+3],Delay=blob[p]|blob[p+1]<<8,Press=(flags&64)!=0});if((flags&128)!=0){ended=true;break;}}if(!ended)throw new InvalidOperationException(L10n.T("Макрос без конца"));}return slots;}
 public static byte[] EncodeMacros(List<MacroEvent>[] slots){if(slots==null||slots.Length!=32)throw new InvalidOperationException(L10n.T("Нужно сохранить все 32 указателя"));var blob=new byte[4096];for(int i=0;i<64;i++)blob[i]=255;int cursor=64;for(int slot=0;slot<32;slot++){var events=slots[slot];if(events==null||events.Count==0)continue;if(cursor+events.Count*4>4096)throw new InvalidOperationException(L10n.T("Макросы не помещаются: максимум 1008 событий суммарно"));blob[slot*2]=(byte)cursor;blob[slot*2+1]=(byte)(cursor>>8);for(int i=0;i<events.Count;i++){var e=events[i];if(e.Kind<2||e.Kind>5||e.Code<0||e.Code>255||e.Delay<0||e.Delay>65535)throw new InvalidOperationException(L10n.T("Неверное событие макроса"));blob[cursor]=(byte)e.Delay;blob[cursor+1]=(byte)(e.Delay>>8);blob[cursor+2]=(byte)(e.Kind|(e.Press?64:0)|(i==events.Count-1?128:0));blob[cursor+3]=(byte)e.Code;cursor+=4;}}return blob;}
 public static Assignment FromKeyboard(byte code,bool ctrl,bool shift,bool alt,bool win){return new Assignment{Type=32,A=(byte)((ctrl?1:0)|(shift?2:0)|(alt?4:0)|(win?8:0)),B=code};}
}
}

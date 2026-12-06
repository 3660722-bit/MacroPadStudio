using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MacroPadStudio {
public sealed class Assignment {
 public int Index;public byte Type,A,B,C;
 public string Hex {get{return string.Format("{0:X2} {1:X2} {2:X2} {3:X2}",Type,A,B,C);}}
 public string Name {get {return Decode(Type,A,B,C);}}
 public static string Key(byte code){if(code>=89&&code<=97)return "Num "+(code-88);if(code==98)return "Num 0";if(code==99)return "Num .";if(code==84)return "Num /";if(code==85)return "Num *";if(code==86)return "Num −";if(code==87)return "Num +";if(code==88)return "Num Enter";if(code>=4&&code<=29)return ((char)('A'+code-4)).ToString();if(code>=30&&code<=38)return (code-29).ToString();if(code==39)return "0";if(code>=58&&code<=69)return "F"+(code-57);if(code>=104&&code<=115)return "F"+(code-91);switch(code){case 0:return "";case 40:return "Enter";case 41:return "Esc";case 42:return "Backspace";case 43:return "Tab";case 44:return "Пробел";case 45:return "-";case 46:return "=";case 47:return "[";case 48:return "]";case 49:return "\\";case 51:return ";";case 52:return "'";case 53:return "`";case 54:return ",";case 55:return ".";case 56:return "/";case 57:return "Caps Lock";case 70:return "Print Screen";case 71:return "Scroll Lock";case 72:return "Pause";case 73:return "Insert";case 74:return "Home";case 75:return "Page Up";case 76:return "Delete";case 77:return "End";case 78:return "Page Down";case 79:return "→";case 80:return "←";case 81:return "↓";case 82:return "↑";case 83:return "Num Lock";case 224:return "L Ctrl";case 225:return "L Shift";case 226:return "L Alt";case 227:return "L Win";case 228:return "R Ctrl";case 229:return "R Shift";case 230:return "R Alt";case 231:return "R Win";}return "HID 0x"+code.ToString("X2");}
 static string Decode(byte t,byte a,byte b,byte c){if(t==32){var parts=new List<string>();string[] mods={"Ctrl","Shift","Alt","Win","R Ctrl","R Shift","R Alt","R Win"};for(int i=0;i<8;i++)if((a&(1<<i))!=0)parts.Add(mods[i]);if(b!=0)parts.Add(Key(b));return parts.Count==0?"Нет клавиши":string.Join(" + ",parts.ToArray());}if(t==48){int u=a|b<<8;switch(u){case 0xe9:return "Громкость +";case 0xea:return "Громкость −";case 0xe2:return "Без звука";case 0xcd:return "Воспроизв. / пауза";case 0xb5:return "Следующий трек";case 0xb6:return "Предыдущий трек";case 0xb7:return "Стоп";}return "Медиа HID 0x"+u.ToString("X4");}if(t==19)return "Отключено";if(t==96)return "Макрос M"+a+" · "+(c==0?b+" раз":c==1?"до отпускания":c==2?"до любой клавиши":"до повторного нажатия");if(t==31)return "Функция устройства 0x"+a.ToString("X2");if(t==16)return "Мышь: кнопки "+a+", колесо "+unchecked((sbyte)c);if(t==17)return "Движение мыши";if(t==64)return "Системная команда "+a;if(t==128)return "Открытие сайта";if(t==255)return "Особая комбинация";return "Тип 0x"+t.ToString("X2");}
}
public static class Assignments {
 public static Assignment[] Current;
 public static string CurrentSerial;
 public static string Position(int index){if(index<16)return "Клавиша "+(index+1)+" (ряд "+(index/4+1)+", столбец "+(index%4+1)+")";int n=(index-16)/3;int action=(index-16)%3;return (n<2?"Верхняя крутёлка "+(n==0?"слева":"справа"):"Диск "+(n==2?"верхний":"нижний"))+" · "+(action==0?"нажатие":action==1?"ветвь A (направление проверить)":"ветвь B (направление проверить)");}
 public static async Task<string> ReadCurrent(){using(var gate=new System.Threading.Semaphore(1,1,"Local\\MacroPadStudioRead")){if(!gate.WaitOne(0))throw new IOException("Чтение уже выполняется");try {
  var devices=Hid.Enumerate().Where(x=>x.Target).ToArray();if(devices.Length!=1)throw new IOException("Целевой интерфейс не подтверждён");var d=devices[0];var before=await Hid.Query(d,5);if(before[2]<14 || (before[7]|before[8]<<8)!=0xd18a)throw new IOException("Некорректный info");
  string folder=Path.Combine(Program.Data,"assignments-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));Directory.CreateDirectory(folder);File.WriteAllBytes(Path.Combine(folder,"info-before.bin"),before);
  byte[][] passes=new byte[2][];for(int pass=0;pass<2;pass++){passes[pass]=new byte[112];for(int offset=0;offset<112;offset+=56){var response=await Hid.ReadMapBlock(d,offset);File.WriteAllBytes(Path.Combine(folder,"response-"+pass+"-"+offset+".bin"),response);if(response.Length!=64)throw new IOException("Неполный ответ");Array.Copy(response,8,passes[pass],offset,56);}}
  if(!passes[0].SequenceEqual(passes[1]))throw new IOException("Два чтения назначений не совпали");var after=await Hid.Query(d,5);File.WriteAllBytes(Path.Combine(folder,"info-after.bin"),after);if(!before.SequenceEqual(after))throw new IOException("Профиль или состояние изменились во время чтения");
  var result=new Assignment[28];var report=new StringBuilder();report.AppendLine("D18A: текущий активный профиль raw="+before[16]+"; таблица слоя 0, как при открытии официального конфигуратора.\r\nДва чтения 112 байт совпали. Это снимок назначений, не полный backup.\r\nФизическое положение — по карте производителя, ещё требует проверки нажатиями.\r\n");
  for(int i=0;i<28;i++){int p=i*4;result[i]=new Assignment{Index=i,Type=passes[0][p],A=passes[0][p+1],B=passes[0][p+2],C=passes[0][p+3]};report.AppendLine(i.ToString("D2")+" | "+Position(i)+" | "+result[i].Name+" | "+result[i].Hex);}
  File.WriteAllBytes(Path.Combine(folder,"keymap-layer0.bin"),passes[0]);File.WriteAllText(Path.Combine(folder,"assignments.txt"),report.ToString());Current=result;CurrentSerial=d.Serial;return report+"\r\nСохранено: "+folder;
 }finally{gate.Release();}}}
}
}

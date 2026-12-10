using System;
using System.Collections.Generic;
using System.Linq;

namespace MacroPadStudio {
sealed class PresetAction {
 public readonly string Title;
 public readonly Assignment Value;
 internal PresetAction(string title,Assignment value){Title=title;Value=value;}
}
sealed class AssignmentPreset {
 const byte Ctrl=1, Shift=2, Alt=4, Win=8;
 public readonly string Name,Category,Executable;
 public readonly PresetAction[] Actions;
 internal AssignmentPreset(string name,string category,string executable,params PresetAction[] actions){
  if(actions.Length!=28)throw new ArgumentException(L10n.T("Раскладке нужны 28 действий"), "actions");
  Executable=executable;
  Name=name;
  Category=category;
  Actions=actions;
 }
 static PresetAction Key(string title,char letter,byte modifiers=0){return Usage(title,(byte)(letter-'A'+4),modifiers);}
 static PresetAction Usage(string title,byte usage,byte modifiers=0){return new PresetAction(title,new Assignment{Type=32,A=modifiers,B=usage});}
 internal static PresetAction Media(string title,byte code){return new PresetAction(title,new Assignment{Type=48,A=code});}
 internal static PresetAction Wheel(string title,bool up){return new PresetAction(title,new Assignment{Type=16,C=(byte)(up?1:255)});}
 // Physical order: four rows, then press / counterclockwise / clockwise for each regulator.
 public static readonly AssignmentPreset[] All=new[]{
  new AssignmentPreset("Unreal Engine","Графика и 3D","UnrealEditor.exe",
   Key("Выбор", 'Q'), Key("Перемещение", 'W'), Key("Вращение", 'E'), Key("Масштаб", 'R'),
   Key("Игровой вид", 'G'), Key("Режим реального времени", 'R',Ctrl), Usage("Поставить на поверхность",77), Usage("Переименовать",59),
   Key("Дублировать", 'D',Ctrl), Key("Найти ресурс в Content Browser", 'B',Ctrl), Usage("Панель контента",44,Ctrl), Usage("Полноэкранный вид",68),
   Usage("Выйти из Play / отменить команду",41), Key("Выделить всё", 'A',Ctrl), Key("Сохранить всё", 'S',Ctrl|Shift), Usage("Выйти из управления в Play",65),
   Key("Фокус на выделенном", 'F'), Wheel("Отдалить / замедлить камеру",false), Wheel("Приблизить / ускорить камеру",true),
   Key("Запустить Play", 'P',Alt), Media("Тише",234), Media("Громче",233),
   Usage("Вид с освещением",33,Alt), Usage("Каркас",31,Alt), Usage("Без освещения",32,Alt),
   Key("Сохранить", 'S',Ctrl), Key("Отменить", 'Z',Ctrl), Key("Повторить", 'Y',Ctrl)),
  new AssignmentPreset("Blender","Графика и 3D","blender.exe",
   Key("Перемещение", 'G'), Key("Вращение", 'R'), Key("Масштаб", 'S'), Usage("Объект / редактирование",43),
   Usage("Вид спереди",89), Usage("Вид справа",91), Usage("Вид сверху",95), Key("Боковая панель", 'N'),
   Key("Дублировать", 'D',Shift), Key("Выдавить", 'E'), Key("Вставить грани", 'I'), Key("Разрез петлёй", 'R',Ctrl),
   Key("Отменить", 'Z',Ctrl), Key("Повторить", 'Z',Ctrl|Shift), Key("Сохранить", 'S',Ctrl), Usage("Поиск команды",60),
   Usage("Фокус на выделенном",99), Usage("Орбита влево",92), Usage("Орбита вправо",94),
   Usage("Перспектива / ортографический вид",93), Usage("Орбита вниз",90), Usage("Орбита вверх",96),
   Usage("Показать всю сцену",74), Usage("Отдалить",86), Usage("Приблизить",87),
   Usage("Воспроизведение анимации",44), Usage("Предыдущий кадр",80), Usage("Следующий кадр",79)),
  new AssignmentPreset("Windows","Система","",
   Key("Копировать", 'C',Ctrl), Key("Вставить", 'V',Ctrl), Key("Вырезать", 'X',Ctrl), Key("Выделить всё", 'A',Ctrl),
   Key("Отменить", 'Z',Ctrl), Key("Повторить", 'Y',Ctrl), Key("Сохранить", 'S',Ctrl), Key("Найти", 'F',Ctrl),
   Key("Проводник", 'E',Win), Key("Снимок области экрана", 'S',Win|Shift), Key("История буфера обмена", 'V',Win), Key("Параметры", 'I',Win),
   Key("Новая вкладка", 'T',Ctrl), Key("Закрыть вкладку", 'W',Ctrl), Key("Вернуть закрытую вкладку", 'T',Ctrl|Shift), Key("Показать рабочий стол", 'D',Win),
   Media("Без звука",226), Media("Тише",234), Media("Громче",233),
   Media("Воспроизведение / пауза",205), Media("Предыдущий трек",182), Media("Следующий трек",181),
   Usage("Представление задач",43,Win), Usage("Рабочий стол слева",80,Win|Ctrl), Usage("Рабочий стол справа",79,Win|Ctrl),
   new PresetAction("Средняя кнопка мыши",new Assignment{Type=16,A=4}), Wheel("Прокрутить вниз",false), Wheel("Прокрутить вверх",true)),
  new AssignmentPreset("Нампад","Система","",
   Usage("Семь",95), Usage("Восемь",96), Usage("Девять",97), Usage("Вычитание",86),
   Usage("Четыре",92), Usage("Пять",93), Usage("Шесть",94), Usage("Сложение",87),
   Usage("Один",89), Usage("Два",90), Usage("Три",91), Usage("Деление",84),
   Usage("Умножение",85), Usage("Ноль",98), Usage("Десятичный разделитель",99), Usage("Ввод",88),
   Usage("Переключить Num Lock",83), Usage("Стереть слева",42), Usage("Удалить справа",76),
   Media("Без звука",226), Media("Тише",234), Media("Громче",233),
   Usage("Следующее поле",43), Usage("Влево",80), Usage("Вправо",79),
   Usage("Отменить ввод",41), Usage("Вниз",81), Usage("Вверх",82))
 }.Concat(ApplicationAssignmentPresets.All).ToArray();
 public static AssignmentPreset Find(string name){return All.FirstOrDefault(p=>p.Name==name);}
 internal bool Matches(byte[] map,int[] wireOrder){
  for(int i=0;i<Actions.Length;i++){
   int offset=wireOrder[i]*4;
   var value=Actions[i].Value;
   if(map[offset]!=value.Type||map[offset+1]!=value.A||map[offset+2]!=value.B||map[offset+3]!=value.C)return false;
  }
  return true;
 }
 internal Dictionary<string,Assignment> Differences(byte[] map,int[] wireOrder){
  if(map==null||map.Length!=112||wireOrder==null||wireOrder.Length!=28||
    !wireOrder.OrderBy(wire=>wire).SequenceEqual(Enumerable.Range(0,28)))
   throw new InvalidOperationException(L10n.T("Нужна проверенная карта всех 28 действий."));
  var changes=new Dictionary<string,Assignment>();
  for(int physical=0;physical<Actions.Length;physical++){
   int wire=wireOrder[physical];
   var value=Actions[physical].Value;
   SettingsCodec.ValidateKey(wire,value);
   var before=DeviceEditor.ReadKey(map,wire);
   if(before.Hex!=value.Hex)changes.Add(wire.ToString(),new Assignment{Index=wire,Type=value.Type,A=value.A,B=value.B,C=value.C});
  }
  return changes;
 }
 internal string Description(int physical,Assignment value){
  var action=Actions[physical];
  return value.Hex==action.Value.Hex?action.Title:null;
 }
}
}

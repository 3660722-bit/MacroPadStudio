using System;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using MacroPadStudio;

static class LocalizationTests {
 static void Check(bool condition,string message){
  if(!condition)throw new InvalidOperationException(message);
 }
 static void English(string value){
  Check(!string.IsNullOrWhiteSpace(value)&&!Regex.IsMatch(value,@"[\u0400-\u04ff]"),
   "Missing English translation: "+value);
 }
 static int Main(){
  L10n.Use("en");
  Check(L10n.T("Предыдущее окно")=="Previous window","Window navigation");
  Check(L10n.T("Проводник Windows")=="Windows File Explorer","File Explorer action");
  Check(L10n.T("Скорость −")=="Speed −"&&L10n.T("Яркость экрана −")=="Display brightness −","Speed and brightness actions");
  Check(L10n.T("Следующий чат")=="Next chat"&&L10n.T("Чтение уже выполняется")=="A read is already running","Chat and device messages");
  foreach(var text in new[]{"Выбрать подсветку профиля","Горячие клавиши схем…","Общая схема подсветки","Схема подсветки","В списке нет доступных пресетов."})English(L10n.T(text));
  Check(string.Format(L10n.T("Lenovo получает сцену · клавиш: {0} · световых зон: {1}"),101,318).EndsWith("keys: 101 · lighting zones: 318"),"English hardware counts");
  foreach(var text in new[]{"Назначения","Подсветка","Макросы","Интеграция","Язык"})English(L10n.T(text));
  foreach(var text in WavePatterns.Names.Concat(WavePatterns.Descriptions))English(L10n.Caption(text));
  foreach(var preset in PresetLibrary.BuiltIn())English(L10n.Caption(preset.Name));
  foreach(var preset in AssignmentPreset.All){
   English(L10n.Caption(preset.Name));
   English(L10n.Caption(preset.Category));
   foreach(var action in preset.Actions)English(L10n.Caption(action.Title));
  }
  foreach(var shortcut in ShortcutPreset.All()){
   English(L10n.Caption(shortcut.Name));
   English(L10n.Caption(shortcut.Description));
  }
  var row=new MacroDraftRow{Kind=L10n.MacroKind("Horizontal scroll"),Key=L10n.MacroKey("Колесо ←→","Left"),
   Action=L10n.MacroAction("Scroll"),Delay="25"};
  var result=MacroEditing.Parse(new System.Collections.Generic.List<MacroDraftRow>{row})[0];
  Check(result.Kind==5&&result.Code==255&&result.Delay==25,"Translated macro actions must round-trip");
  var sheet=new[]{new AssignmentSheetRow{Physical=0,Value=SettingsCodec.FromKeyboard(6,true,false,false,false),Description="Моё описание"}};
  var english=AssignmentSheet.Write(sheet,i=>"Key");
  L10n.Use("ru");
  Check(L10n.T("Выбрать подсветку профиля")=="Выбрать подсветку профиля","Russian profile lighting label");
  Check(string.Format(L10n.T("Lenovo получает сцену · клавиш: {0} · световых зон: {1}"),101,318).EndsWith("клавиш: 101 · световых зон: 318"),"Russian hardware counts");
  var russian=AssignmentSheet.Write(sheet,i=>"Клавиша");
  Check(AssignmentSheet.Read(english)[0].Value.Hex==sheet[0].Value.Hex,"English CSV imports in Russian");
  Check(L10n.T("Назначения")=="Назначения","Russian strings are retained");
  L10n.Use("en");
  Check(AssignmentSheet.Read(russian)[0].Description==sheet[0].Description,"Russian CSV and user text survive in English");
  var large=new Size(6000,4500);
  Check(StudioForm.WindowSizeFor(large,96)==new Size(1224,1044),"Fixed size at 100%");
  Check(StudioForm.WindowSizeFor(large,120)==new Size(1378,1134),"Fixed size at 125%");
  Check(StudioForm.WindowSizeFor(large,144)==new Size(1532,1223),"Fixed size at 150%");
  Check(StudioForm.WindowSizeFor(large,192)==new Size(1840,1402),"Fixed size at 200%");
  Check(StudioForm.WindowSizeFor(new Size(2560,1500),240)==new Size(2148,1440),"Fit to smaller work area at 250%");
  Console.WriteLine("PASS localization, stable macro actions, cross-language CSV and fixed window size at 100–250%");
  return 0;
 }
}

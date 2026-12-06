using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace MacroPadStudio {
static class L10n {
 static readonly Lazy<Dictionary<string,string>> English=new Lazy<Dictionary<string,string>>(()=>{
  using(var stream=typeof(L10n).Assembly.GetManifestResourceStream("MacroPadStudio.en.json"))
  using(var reader=new StreamReader(stream))
   return new JavaScriptSerializer().Deserialize<Dictionary<string,string>>(reader.ReadToEnd());
 });
 static string language="ru";
 static string Preference {get{return Path.Combine(Program.Data,"language.txt");}}
 internal static string Language {get{return language;} private set{language=value;}}

 internal static void Load(){
  string configured=null;
  try{if(File.Exists(Preference))configured=File.ReadAllText(Preference).Trim();}
  catch(IOException){}
  catch(UnauthorizedAccessException){}
  bool existingRussianInstall=File.Exists(Path.Combine(Program.Data,"editor.log"));
  Use(configured=="ru"||configured=="en"?configured:
   existingRussianInstall||CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ru"?"ru":"en");
 }
 internal static void Use(string language){Language=language=="en"?"en":"ru";}
 internal static void Save(string language){File.WriteAllText(Preference,language);}
 internal static string T(string russian){
  string english;
  return Language=="en"&&russian!=null&&English.Value.TryGetValue(russian,out english)?english:russian;
 }
 internal static string Caption(string value){
  if(Language!="en"||string.IsNullOrEmpty(value))return value;
  string english;
  if(English.Value.TryGetValue(value,out english))return english;
  if(value.Contains(" · "))return string.Join(" · ",value.Split(new[]{" · "},StringSplitOptions.None).Select(T));
  return value;
 }
 internal static string Canonical(string displayed,params string[] options){
  return options.FirstOrDefault(option=>string.Equals(T(option),displayed,StringComparison.OrdinalIgnoreCase))??displayed;
 }
 internal static string MacroKind(string displayed){return Canonical(displayed,"Клавиша","Кнопка мыши","Колесо ↑↓","Колесо ←→");}
 internal static string MacroAction(string displayed){return Canonical(displayed,"Нажать","Отпустить","Прокрутить");}
 internal static string MacroKey(string kind,string displayed){
  return kind=="Клавиша"?displayed:Canonical(displayed,"ЛКМ","ПКМ","СКМ","Назад","Вперёд","Вверх","Вниз","Влево","Вправо");
 }
}
}

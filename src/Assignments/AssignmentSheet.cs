using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace MacroPadStudio {
sealed class AssignmentSheetRow {
 public int Physical;
 public Assignment Value;
 public string Description;
}
static class AssignmentSheet {
 static readonly string[] Header={"ID","Элемент","Клавиша","Модификаторы","Описание","HID"};
 static readonly string[] EnglishHeader={"ID","Control","Key","Modifiers","Description","HID"};
 static readonly string[] Modifiers={"Ctrl","Shift","Alt","Win"};
 static readonly string[] Ids=Enumerable.Range(1,16).Select(i=>"K"+i.ToString("00"))
  .Concat(Enumerable.Range(1,4).SelectMany(i=>new[]{"R"+i+"-Press","R"+i+"-CCW","R"+i+"-CW"})).ToArray();
 static readonly HashSet<byte> Keys=new HashSet<byte>(KeyCatalog.Keyboard().Select(x=>x.B));

 internal static string Write(IEnumerable<AssignmentSheetRow> rows,Func<int,string> label,char separator=';',string process=null){
  var csv=new StringBuilder();
  var header=L10n.Language=="en"?EnglishHeader:Header;
  WriteRow(csv,process==null?header:header.Concat(new[]{L10n.T("Процесс")}),separator);
  foreach(var row in rows){
   var a=row.Value;
   bool keyboard=a.Type==32&&(a.A&0xf0)==0&&a.C==0&&Keys.Contains(a.B);
   var mods=string.Join(" + ",Modifiers.Where((name,i)=>(a.A&(1<<i))!=0));
   var values=new[]{Ids[row.Physical],label(row.Physical),keyboard?Assignment.Key(a.B):"",keyboard?mods:"",
    row.Description??"",keyboard?"":a.Hex};
   WriteRow(csv,process==null?values:values.Concat(new[]{process}),separator);
  }
  return csv.ToString();
 }

 internal static AssignmentSheetRow[] Read(string csv){string process;return Read(csv,out process);}
 internal static AssignmentSheetRow[] Read(string csv,out string process){
  process=null;
  if(string.IsNullOrEmpty(csv)||csv.Length>65536)throw new InvalidDataException(L10n.T("Таблица пуста или превышает 64 КБ."));
  csv=csv.TrimStart('\uFEFF');
  int end=csv.IndexOfAny(new[]{'\r','\n'});
  string first=end<0?csv:csv.Substring(0,end);
  char separator=first.Contains(";")?';':',';
  var records=Parse(csv,separator);
  bool withProcess=records.Count>0&&records[0].Length==7&&
   (records[0][6].Equals("Process",StringComparison.OrdinalIgnoreCase)||records[0][6]=="Процесс");
  int width=withProcess?7:6;
  if(records.Count<2||records.Count>29||
     records[0].Length!=width||!records[0].Take(6).SequenceEqual(Header,StringComparer.OrdinalIgnoreCase)&&
     !records[0].Take(6).SequenceEqual(EnglishHeader,StringComparer.OrdinalIgnoreCase))
   throw new InvalidDataException(L10n.T("Не удалось распознать таблицу. Начните с CSV, выгруженного из MacroPad Studio."));
  var rows=new List<AssignmentSheetRow>();
  var seen=new HashSet<int>();
  for(int i=1;i<records.Count;i++){
   var fields=records[i];
   try{
    if(fields.Length!=width)throw new FormatException(L10n.T("Ожидается ")+width+L10n.T(" столбцов."));
    if(withProcess){
     string name=AutoProfileSettings.NormalizeProcess(Unprotect(fields[6]));
     if(process!=null&&!string.Equals(name,process,StringComparison.OrdinalIgnoreCase))
      throw new FormatException(L10n.T("У всей раскладки должно быть одно имя процесса."));
     process=name;
    }
    int physical=Array.FindIndex(Ids,id=>id.Equals(fields[0].Trim(),StringComparison.OrdinalIgnoreCase));
    if(physical<0||!seen.Add(physical))throw new FormatException(L10n.T("Неизвестный или повторяющийся ID «")+fields[0]+"».");
    string key=Unprotect(fields[2]).Trim();
    string modifiers=fields[3].Trim(),raw=fields[5].Trim();
    if(key.Length>0&&raw.Length>0)throw new FormatException(L10n.T("Заполните «Клавиша» или HID."));
    if(key.Length==0&&modifiers.Length>0)throw new FormatException(L10n.T("Для модификаторов нужна клавиша."));
    var value=key.Length>0?Keyboard(key,modifiers):Raw(raw);
    string description=Unprotect(fields[4]).Replace('\r',' ').Replace('\n',' ').Trim();
    if(description.Length>180)throw new FormatException(L10n.T("Описание длиннее 180 символов."));
    rows.Add(new AssignmentSheetRow{Physical=physical,Value=value,Description=description});
   }catch(Exception error){
    if(!(error is FormatException)&&!(error is InvalidOperationException))throw;
    throw new InvalidDataException(L10n.T("Строка ")+(i+1)+": "+error.Message,error);
   }
  }
  return rows.ToArray();
 }

 static Assignment Keyboard(string key,string modifiers){
  if(key.Equals("Space",StringComparison.OrdinalIgnoreCase))key="Пробел";
  byte usage=KeyCatalog.ParseKey(key);
  if(!Keys.Contains(usage))throw new FormatException(L10n.T("Клавиша не поддерживается редактором."));
  byte mask=0;
  if(modifiers.Length>0)foreach(string part in modifiers.Split('+')){
   int bit=Array.FindIndex(Modifiers,m=>m.Equals(part.Trim(),StringComparison.OrdinalIgnoreCase));
   if(bit<0||(mask&(1<<bit))!=0)throw new FormatException(L10n.T("Модификаторы: Ctrl, Shift, Alt и Win через «+»."));
   mask|=(byte)(1<<bit);
  }
  return new Assignment{Type=32,A=mask,B=usage};
 }

 static Assignment Raw(string text){
  var parts=text.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);
  if(parts.Length!=4||parts.Any(part=>part.Length!=2||!part.All(Uri.IsHexDigit)))
   throw new FormatException(L10n.T("HID должен содержать четыре шестнадцатеричных байта."));
  var value=parts.Select(part=>Convert.ToByte(part,16)).ToArray();
  return new Assignment{Type=value[0],A=value[1],B=value[2],C=value[3]};
 }

 static void WriteRow(StringBuilder csv,IEnumerable<string> values,char separator){
  csv.Append(string.Join(separator.ToString(),values.Select(value=>"\""+Protect(value).Replace("\"","\"\"")+"\"")));
  csv.Append("\r\n");
 }

 // Excel interprets formula prefixes even in quoted CSV cells.
 static string Protect(string value){return NeedsPrefix(value)?"'"+value:value;}
 static string Unprotect(string value){return value.StartsWith("'")&&NeedsPrefix(value.Substring(1))?value.Substring(1):value;}
 static bool NeedsPrefix(string value){
  string trimmed=value.TrimStart();
  return value.StartsWith("\t")||value.StartsWith("\r")||value.StartsWith("\n")||
   (trimmed.Length>0 && "=+-@'".IndexOf(trimmed[0])>=0);
 }

 static List<string[]> Parse(string csv,char delimiter){
  var records=new List<string[]>();
  var fields=new List<string>();
  var field=new StringBuilder();
  bool quoted=false,closed=false;
  for(int i=0;i<csv.Length;i++){
   char c=csv[i];
   if(quoted){
    if(c=='"'&&i+1<csv.Length&&csv[i+1]=='"'){field.Append('"');i++;}
    else if(c=='"'){quoted=false;closed=true;}
    else field.Append(c);
    continue;
   }
   if(c==delimiter||c=='\r'||c=='\n'){
    fields.Add(field.ToString());
    field.Clear();
    closed=false;
    if(c==delimiter)continue;
    if(c=='\r'&&i+1<csv.Length&&csv[i+1]=='\n')i++;
    AddRecord(records,fields);
   }else if(c=='"'&&field.Length==0&&!closed)quoted=true;
   else if(closed||c=='"')throw new InvalidDataException(L10n.T("Неверные кавычки в CSV."));
   else field.Append(c);
  }
  if(quoted)throw new InvalidDataException(L10n.T("Незакрытые кавычки в CSV."));
  if(fields.Count>0||field.Length>0||closed){fields.Add(field.ToString());AddRecord(records,fields);}
  return records;
 }

 static void AddRecord(List<string[]> records,List<string> fields){
  if(fields.Count>1||!string.IsNullOrWhiteSpace(fields[0]))records.Add(fields.ToArray());
  fields.Clear();
 }
}
}

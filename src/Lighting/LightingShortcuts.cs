using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MacroPadStudio {
public sealed class PadSceneBinding {
 public string Preset;
 public byte Trigger;
 public Assignment Original;
 internal bool Matches(Assignment value){
  return Original!=null&&!string.IsNullOrEmpty(Preset)&&Trigger>=104&&Trigger<=115&&value!=null&&
   value.Type==32&&value.A==0&&value.B==Trigger&&value.C==0;
 }
 internal static byte FreeTrigger(IEnumerable<Assignment> keys,IEnumerable<PadSceneBinding> saved){
  var used=new HashSet<int>(keys.Where(k=>k.Type==32).Select(k=>(int)k.B));
  foreach(var item in saved.Where(item=>item!=null)){
   used.Add(item.Trigger);
   if(item.Original!=null&&item.Original.Type==32)used.Add(item.Original.B);
  }
  return (byte)Enumerable.Range(104,12).FirstOrDefault(k=>!used.Contains(k));
 }
}

public sealed class KeyboardSceneBinding {
 public int Key,Modifiers;
 public string Preset;
 internal int Code {get{return Modifiers*256+Key;}}
 internal static bool Allowed(int key,int mods){
  if(key<8||key>254||mods<0||mods>7||key==16||key==17||key==18||
     key==91||key==92||key>=160&&key<=165)return false;
  return key!=(int)Keys.F12&&((mods&3)!=0||key>=(int)Keys.F1&&key<=(int)Keys.F11);
 }
 internal string Caption(){
  return ((Modifiers&2)!=0?"Ctrl + ":"")+((Modifiers&1)!=0?"Alt + ":"")+((Modifiers&4)!=0?"Shift + ":"")+
   new KeysConverter().ConvertToString((Keys)Key);
 }
 internal static List<KeyboardSceneBinding> Read(string path){
  if(!File.Exists(path))return new List<KeyboardSceneBinding>();
  var list=new JavaScriptSerializer().Deserialize<List<KeyboardSceneBinding>>(File.ReadAllText(path));
  if(list==null||list.Any(k=>k==null||!Allowed(k.Key,k.Modifiers)||string.IsNullOrWhiteSpace(k.Preset))||
   list.GroupBy(k=>k.Code).Any(g=>g.Count()>1))throw new IOException(L10n.T("Некорректный файл горячих клавиш подсветки."));
  return list;
 }
 internal static void Write(string path,IEnumerable<KeyboardSceneBinding> items){
  string temp=path+".tmp";
  File.WriteAllText(temp,new JavaScriptSerializer().Serialize(items.ToArray()));
  if(File.Exists(path))File.Replace(temp,path,path+".previous");else File.Move(temp,path);
 }
}
}

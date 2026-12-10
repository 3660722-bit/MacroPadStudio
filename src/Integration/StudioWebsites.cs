using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 TextBox websiteAddress;
 Control websiteEditor;
 Button saveWebsite,testWebsite;
 InputMonitor websiteInput;
 bool websiteCheckingProfile;
 string websiteInputSerial;
 readonly HashSet<byte> heldWebsiteKeys=new HashSet<byte>();

 void BuildWebsiteEditor(FlowLayoutPanel stack){
  var panel=new TableLayoutPanel{Width=292,Height=112,ColumnCount=2,RowCount=3,Margin=Padding.Empty};
  panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
  panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
  foreach(int height in new[]{25,38,45})panel.RowStyles.Add(new RowStyle(SizeType.Absolute,height));
  var label=TextLabel(L10n.T("Адрес сайта"),300);
  websiteAddress=new TextBox{Dock=DockStyle.Top,Margin=new Padding(0,2,0,0),MaxLength=2048,AccessibleName=label.Text};
  websiteAddress.TextChanged+=delegate{if(!loading&&category.SelectedIndex==8)UpdateWebsiteEditor();};
  websiteAddress.KeyDown+=delegate(object sender,KeyEventArgs e){
   if(e.KeyCode==Keys.Enter&&saveWebsite.Enabled){e.SuppressKeyPress=true;saveWebsite.PerformClick();}
  };
  saveWebsite=Btn(L10n.T("Сохранить ссылку"),async delegate{await SaveWebsite();});
  testWebsite=Btn(L10n.T("Проверить ссылку"),delegate{OpenWebsite(websiteAddress.Text);});
  testWebsite.AutoSize=saveWebsite.AutoSize=false;
  testWebsite.Dock=saveWebsite.Dock=DockStyle.Fill;
  testWebsite.Margin=new Padding(0,0,4,5);
  saveWebsite.Margin=new Padding(4,0,0,5);
  panel.Controls.Add(label,0,0);
  panel.Controls.Add(websiteAddress,0,1);
  panel.SetColumnSpan(label,2);
  panel.SetColumnSpan(websiteAddress,2);
  panel.Controls.Add(testWebsite,0,2);
  panel.Controls.Add(saveWebsite,1,2);
  websiteEditor=panel;
  websiteEditor.Visible=false;
  stack.Controls.Add(websiteEditor);
 }
 internal static Uri WebsiteUri(string address){
  Uri uri;
  return !string.IsNullOrWhiteSpace(address)&&Uri.TryCreate(address.Trim(),UriKind.Absolute,out uri)&&
   (uri.Scheme==Uri.UriSchemeHttp||uri.Scheme==Uri.UriSchemeHttps)&&uri.Host.Length>0?uri:null;
 }
 WebsiteBinding WebsiteAt(int wire){
  WebsiteBinding binding;
  if(drafts==null||drafts.Websites==null||!drafts.Websites.TryGetValue(wire.ToString(),out binding)||binding==null)return null;
  var assignment=At(wire);
  return assignment.Type==32&&assignment.A==0&&assignment.B==binding.Trigger&&assignment.C==0&&
   binding.Trigger>=104&&binding.Trigger<=115&&WebsiteUri(binding.Url)!=null?binding:null;
 }
 bool UpdateWebsiteEditor(){
  bool site=category.SelectedIndex==8;
  websiteEditor.Visible=site;
  choice.Visible=apply.Visible=!site;
  if(!site)return false;
  var uri=WebsiteUri(websiteAddress.Text);
  var existing=editor.Snapshot==null?null:WebsiteAt(Wire);
  testWebsite.Enabled=uri!=null;
  saveWebsite.Enabled=uri!=null&&editor.Snapshot!=null&&topology!=null&&drafts!=null&&
   drafts.AssignmentPresetName==null&&(existing==null||existing.Url!=uri.AbsoluteUri);
  preview.Text=uri==null?L10n.T("Введите адрес с http:// или https://."):
   L10n.T("Ссылка откроется в браузере по умолчанию. Studio должна работать.");
  return true;
 }
 async Task SaveWebsite(){
  if(busy||drafts==null||editor.Snapshot==null||topology==null)return;
  var uri=WebsiteUri(websiteAddress.Text);
  if(uri==null)return;
  int wire=Wire;
  var existing=WebsiteAt(wire);
  var used=new HashSet<byte>(Enumerable.Range(0,28).Where(i=>i!=wire)
   .Select(At).Where(a=>a.Type==32).Select(a=>a.B));
  foreach(var rule in drafts.SceneKeys.Values.Where(r=>r!=null)){
   used.Add(rule.Trigger);
   if(rule.Original!=null&&rule.Original.Type==32)used.Add(rule.Original.B);
  }
  byte trigger=existing!=null&&!used.Contains(existing.Trigger)?existing.Trigger:
   (byte)Enumerable.Range(104,12).FirstOrDefault(k=>!used.Contains((byte)k));
  if(trigger==0){StudioDialogs.Show(this,L10n.T("Все сигналы F13–F24 заняты в этом профиле."));return;}
  try{
   StartWebsiteInput();
   await Run(async()=>{
    var original=At(wire);
    bool changed=existing==null||existing.Trigger!=trigger;
    if(changed)await editor.ApplyKey(wire,new Assignment{Type=32,B=trigger});
    Exception saveFailure=null;
    try{
     drafts.Websites[wire.ToString()]=new WebsiteBinding{Url=uri.AbsoluteUri,Trigger=trigger};
     drafts.SceneKeys.Remove(wire.ToString());
     drafts.Assignments.Remove(wire.ToString());
     drafts.Save();
    }catch(Exception saveError){saveFailure=saveError;}
    if(saveFailure!=null){
     if(changed)try{await editor.ApplyKey(wire,original);}
     catch(Exception rollbackError){throw new AggregateException(L10n.T("Не удалось сохранить ссылку и восстановить назначение."),saveFailure,rollbackError);}
     RefreshAll();
     System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(saveFailure).Throw();
    }
    RefreshAll();
   },L10n.T("Сохраняю ссылку…"));
  }catch(Exception error){Error(error);}
 }
 void StartWebsiteInput(){
  string serial=editor.Snapshot.Serial;
  if(websiteInput!=null&&DeviceIdentity.Matches(websiteInputSerial,serial))return;
  StopWebsiteInput();
  websiteInput=new InputMonitor(Handle,true,serial);
  websiteInputSerial=serial;
  websiteInput.Observed+=HandleWebsiteKey;
  websiteInput.Observed+=HandlePadSceneKey;
 }
 void StopWebsiteInput(){
  if(websiteInput!=null){websiteInput.Dispose();websiteInput=null;}
  websiteInputSerial=null;
  heldWebsiteKeys.Clear();
  heldSceneKeys.Clear();
 }
 void SyncWebsiteInput(){
  if(drafts.Websites==null)drafts.Websites=new Dictionary<string,WebsiteBinding>();
  bool reactiveEnvironment=separateEnvironment&&environmentScene!=null&&environmentScene.Reactive;
  if(!reactiveEnvironment&&editor.Snapshot.Light[2]!=3&&!Enumerable.Range(0,28).Any(i=>WebsiteAt(i)!=null||PadSceneAt(i)!=null)){StopWebsiteInput();return;}
  try{StartWebsiteInput();}catch(Exception error){Log(error.Message);}
 }
 async void HandleWebsiteKey(InputObservation key){
  var scene=sharedScene;
  if(!key.Released&&scene!=null&&!offlineLighting)scene.PulseKey();
  var main=environmentScene;
  if(!key.Released&&separateEnvironment&&main!=null&&(offlineLighting||!ReferenceEquals(main,scene)))main.PulseKey();
  if(key.Type!=32||key.B<104||key.B>115)return;
  if(key.Released){heldWebsiteKeys.Remove(key.B);return;}
  if(!heldWebsiteKeys.Add(key.B)||busy||exit||waitingForController||websiteCheckingProfile||
   editor.Snapshot==null||drafts==null||OwnedForms.Any(form=>form.Visible))return;
  if(Enumerable.Range(0,28).Select(At).Count(a=>a.Type==32&&a.B==key.B)!=1)return;
  var binding=Enumerable.Range(0,28).Select(WebsiteAt).FirstOrDefault(site=>site!=null&&site.Trigger==key.B);
  if(binding==null)return;
  var snapshot=editor.Snapshot;
  var wave=softwareWave;
  websiteCheckingProfile=true;
  try{
   bool verified=wave!=null?await wave.ConfirmNextFrame():await editor.ConfirmCurrentProfile(snapshot);
   if(verified&&!busy&&!exit&&!waitingForController&&ReferenceEquals(snapshot,editor.Snapshot)&&
    ReferenceEquals(wave,softwareWave)&&!OwnedForms.Any(form=>form.Visible))OpenWebsite(binding.Url);
  }catch(Exception error){Log(error.Message);}
  finally{websiteCheckingProfile=false;}
 }
 void OpenWebsite(string address){
  var uri=WebsiteUri(address);
  if(uri==null)return;
  try{Process.Start(new ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});}
  catch(Exception error){Error(error);}
 }
}
}

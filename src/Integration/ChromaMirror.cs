using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace MacroPadStudio {
sealed class ChromaMirror {
 static readonly Uri Api=new Uri("http://localhost:54235/razer/chromasdk");
 readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=4096};
 readonly CancellationTokenSource stop=new CancellationTokenSource();
 readonly Func<ChromaFrame> confirmedFrame;
 readonly Task worker;
 readonly Func<KeyboardLayout> keyboardLayout;
 volatile string status=L10n.T("Подключаюсь к Razer Chroma…");

 internal ChromaMirror(Func<ChromaFrame> confirmedFrame,Func<KeyboardLayout> keyboardLayout=null){
  this.confirmedFrame=confirmedFrame;
  this.keyboardLayout=keyboardLayout??(()=>KeyboardLayout.Full);
  worker=Task.Run((Func<Task>)Run);
 }
 internal string Status {get{return status;}}
 internal async Task Stop(){
  stop.Cancel();
  try{await worker;}
  finally{stop.Dispose();}
 }

 async Task Run(){
  Uri session=null;
  ChromaFrame previous=null;
  KeyboardLayout lastLayout=KeyboardLayout.Full;
  bool retryFrame=false,extendedKeyboard=true;
  var lastSend=Stopwatch.StartNew();
  var lastHeartbeat=Stopwatch.StartNew();
  try{
   while(!stop.IsCancellationRequested){
    var iteration=Stopwatch.StartNew();
    int delay=40;
    try{
     var frame=confirmedFrame();
     if(frame==null){
      if(session!=null){Release(session);session=null;}
      previous=null;
      status=L10n.T("Ожидаю эффект, доступный для синхронизации");
     }else{
      if(session==null){
       session=Connect();
       extendedKeyboard=true;
       lastHeartbeat.Restart();
      }
      var layout=keyboardLayout();
      if(layout!=lastLayout||!frame.Matches(previous)||retryFrame&&lastSend.ElapsedMilliseconds>=1000){
       var key=ChromaLayout.Keyboard(frame,layout);
       int keyboard;
       if(extendedKeyboard){
        var overrides=key.Select(row=>row.Select(value=>0x01000000|value).ToArray()).ToArray();
        keyboard=Send(session,"keyboard","CHROMA_CUSTOM2",new{color=ChromaLayout.KeyboardUnderglow(frame,layout),key=overrides});
        if(keyboard==50||keyboard==87){
         extendedKeyboard=false;
         keyboard=Send(session,"keyboard","CHROMA_CUSTOM",key);
        }
       }else keyboard=Send(session,"keyboard","CHROMA_CUSTOM",key);
       int mouse=Send(session,"mouse","CHROMA_CUSTOM2",ChromaLayout.Mouse(frame));
       if(mouse==50)mouse=Send(session,"mouse","CHROMA_STATIC",new{color=ChromaLayout.MouseFallback(frame)});
       int headset=Send(session,"headset","CHROMA_CUSTOM",ChromaLayout.Headset(frame));
       if(headset==50)headset=Send(session,"headset","CHROMA_STATIC",new{color=ChromaLayout.Headset(frame)[2]});
       retryFrame=keyboard!=0||mouse!=0||headset!=0;
       lastSend.Restart();
       status=(keyboard==0||mouse==0||headset==0?L10n.T("Chroma принимает кадры"):L10n.T("Chroma отклонила кадр"))
        +L10n.T(" · клавиатура ")+EffectStatus(keyboard)+L10n.T(" · мышь ")+EffectStatus(mouse)
        +L10n.T(" · наушники ")+EffectStatus(headset);
       previous=frame;
       lastLayout=layout;
      }
      if(lastHeartbeat.ElapsedMilliseconds>=1000){
       var heartbeat=Request("PUT",PathOf(session,"heartbeat"),null);
       if(!heartbeat.ContainsKey("tick"))throw new IOException(L10n.T("Chroma не подтвердила сеанс."));
       lastHeartbeat.Restart();
      }
     }
    }catch(Exception error){
     if(stop.IsCancellationRequested)break;
     if(session!=null){Release(session);session=null;}
     previous=null;
     status=L10n.T("Связь с Chroma прервана · ")+error.Message;
     delay=2500;
    }
    await Task.Delay(Math.Max(1,delay-(int)iteration.ElapsedMilliseconds),stop.Token).ConfigureAwait(false);
   }
  }catch(OperationCanceledException){} 
  finally{if(session!=null)Release(session);}
 }

 Uri Connect(){
  var result=Request("POST",Api,new{
   title="MacroPad Studio",description="Mirror the SDCX lighting animation",
   author=new{name="MacroPad Studio",contact="MacroPad Studio (local application)"},device_supported=new[]{"keyboard","mouse","headset"},category="application"
  });
  object raw;
  if(!result.TryGetValue("uri",out raw)){
   object code;
   result.TryGetValue("result",out code);
   throw new IOException(L10n.T("Chroma не открыла сеанс")+(code==null?".":" ("+code+")."));
  }
  return SessionUri(raw as string);
 }

 internal static Uri SessionUri(string value){
  Uri uri;
  if(!Uri.TryCreate(value,UriKind.Absolute,out uri)||uri.Scheme!="http"||!uri.IsLoopback||
     uri.AbsolutePath.TrimEnd('/')!="/chromasdk"||uri.Query.Length>0||uri.Fragment.Length>0||uri.UserInfo.Length>0)
   throw new IOException(L10n.T("Chroma вернула неподходящий локальный адрес."));
  return uri;
 }
 static Uri PathOf(Uri session,string target){return new Uri(session.AbsoluteUri.TrimEnd('/')+"/"+target);}

 void Release(Uri session){
  try{Request("DELETE",session,null);}
  catch(WebException){}
  catch(IOException){}
  catch(InvalidOperationException){}
  catch(ArgumentException){}
 }

 Dictionary<string,object> Request(string method,Uri uri,object body){
  var request=(HttpWebRequest)WebRequest.Create(uri);
  request.Method=method;
  request.Proxy=null;
  request.AllowAutoRedirect=false;
  request.Timeout=900;
  request.ReadWriteTimeout=900;
  if(body!=null){
   byte[] data=Encoding.UTF8.GetBytes(json.Serialize(body));
   request.ContentType="application/json";
   request.ContentLength=data.Length;
   using(var stream=request.GetRequestStream())stream.Write(data,0,data.Length);
  }else if(method=="PUT")request.ContentLength=0;
  using(var response=(HttpWebResponse)request.GetResponse()){
   if(method=="DELETE")return null;
   using(var stream=response.GetResponseStream())
   using(var reader=new StreamReader(stream,Encoding.UTF8)){
    var text=new char[4097];
    int count=reader.ReadBlock(text,0,text.Length);
    if(count>4096)throw new IOException(L10n.T("Слишком большой ответ Chroma."));
    var result=json.Deserialize<Dictionary<string,object>>(new string(text,0,count));
    if(result==null)throw new IOException(L10n.T("Пустой ответ Chroma."));
    return result;
   }
  }
 }
 int Send(Uri session,string device,string effect,object param){
  return Result(Request("PUT",PathOf(session,device),new{effect=effect,param=param}));
 }
 static string EffectStatus(int result){return result==0?"✓":L10n.T("код ")+result;}
 static int Result(Dictionary<string,object> result){
  object value;
  if(!result.TryGetValue("result",out value)||!(value is int))throw new IOException(L10n.T("Chroma не вернула код эффекта."));
  return (int)value;
 }

}
}

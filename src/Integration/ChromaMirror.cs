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
 readonly Func<byte[]> confirmedFrame;
 readonly Task worker;
 volatile string status=L10n.T("Подключаюсь к Razer Chroma…");

 internal ChromaMirror(Func<byte[]> confirmedFrame){
  this.confirmedFrame=confirmedFrame;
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
  byte[] previous=null;
  var lastHeartbeat=Stopwatch.StartNew();
  try{
   while(!stop.IsCancellationRequested){
    int delay=100;
    try{
     var frame=confirmedFrame();
     if(frame==null){
      if(session!=null){Release(session);session=null;}
      previous=null;
      status=L10n.T("Ожидаю программный эффект на паде");
     }else{
      if(session==null){
       session=Connect();
       lastHeartbeat.Restart();
      }
      if(previous==null||!previous.SequenceEqual(frame)){
       int mouse=Result(Request("PUT",PathOf(session,"mouse"),new{effect="CHROMA_STATIC",param=new{color=MouseColor(frame)}}));
       int keyboard=Result(Request("PUT",PathOf(session,"keyboard"),new{effect="CHROMA_CUSTOM",param=KeyboardColors(frame)}));
       status=mouse==0||keyboard==0?L10n.T("Chroma принимает кадры · мышь ")+(mouse==0?"✓":L10n.T("код ")+mouse)+L10n.T(" · клавиатура ")+(keyboard==0?"✓":L10n.T("код ")+keyboard)
        :L10n.T("Chroma отклонила кадр · мышь ")+mouse+L10n.T(" · клавиатура ")+keyboard;
       previous=frame;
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
    await Task.Delay(delay,stop.Token).ConfigureAwait(false);
   }
  }catch(OperationCanceledException){} 
  finally{if(session!=null)Release(session);}
 }

 Uri Connect(){
  var result=Request("POST",Api,new{
   title="MacroPad Studio",description="Mirror the SDCX lighting animation",
   author=new{name="MacroPad Studio",contact="MacroPad Studio (local application)"},device_supported=new[]{"mouse","keyboard"},category="application"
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
 static int Result(Dictionary<string,object> result){
  object value;
  if(!result.TryGetValue("result",out value)||!(value is int))throw new IOException(L10n.T("Chroma не вернула код эффекта."));
  return (int)value;
 }

 internal static int[][] KeyboardColors(byte[] frame){
  return Enumerable.Range(0,6).Select(row=>Enumerable.Range(0,22)
   .Select(column=>ColorAt(frame,4*(row*4/6)+column*4/22)).ToArray()).ToArray();
 }
 internal static int MouseColor(byte[] frame){
  int weightSum=0,red=0,green=0,blue=0;
  for(int i=0;i<frame.Length;i+=3){
   int weight=Math.Max(frame[i],Math.Max(frame[i+1],frame[i+2]));
   weightSum+=weight;
   red+=frame[i]*weight;
   green+=frame[i+1]*weight;
   blue+=frame[i+2]*weight;
  }
  return weightSum==0?0:Pack(red/weightSum,green/weightSum,blue/weightSum);
 }
 static int ColorAt(byte[] frame,int pixel){return Pack(frame[pixel*3],frame[pixel*3+1],frame[pixel*3+2]);}
 static int Pack(int red,int green,int blue){return red|(green<<8)|(blue<<16);}
}
}

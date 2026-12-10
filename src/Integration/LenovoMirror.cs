using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MacroPadStudio {
sealed class LenovoMirror {
 readonly CancellationTokenSource cancellation=new CancellationTokenSource();
 readonly Task loop;
 volatile string status=L10n.T("Подключаю подсветку Lenovo…");
 internal string Status {get{return status;}}

 internal LenovoMirror(Func<ChromaFrame> currentFrame){
  loop=Task.Run(()=>Run(currentFrame,cancellation.Token));
 }

 internal async Task Stop(){
  cancellation.Cancel();
  try{await loop;}finally{cancellation.Dispose();}
 }

 void Run(Func<ChromaFrame> currentFrame,CancellationToken token){
  while(!token.IsCancellationRequested){
   try{Mirror(currentFrame,token);}
   catch(Exception error){
    status=L10n.T("Подсветка Lenovo: ")+error.Message;
    token.WaitHandle.WaitOne(3000);
   }
  }
 }

 void Mirror(Func<ChromaFrame> currentFrame,CancellationToken token){
  ChromaFrame frame=null;
  while(!token.IsCancellationRequested&&(frame=currentFrame())==null){
   status=L10n.T("Lenovo ждёт сцену");
   token.WaitHandle.WaitOne(100);
  }
  if(token.IsCancellationRequested)return;
  using(var lamps=new LenovoLampArray()){
   var clock=Stopwatch.StartNew();
   long lastAvailable=clock.ElapsedMilliseconds;
   ChromaFrame previous=null;
   while(!token.IsCancellationRequested){
    long start=clock.ElapsedMilliseconds;
    if(frame!=null){
     if(!frame.Matches(previous)){
      lamps.Write(frame);
      previous=frame;
      status=string.Format(L10n.T("Lenovo получает сцену · клавиш: {0} · световых зон: {1}"),lamps.KeyCount,lamps.LampCount);
     }
     lastAvailable=start;
    }else if(start-lastAvailable>=1000)return;
    int delay=(int)Math.Max(0,lamps.IntervalMs-(clock.ElapsedMilliseconds-start));
    if(token.WaitHandle.WaitOne(delay))return;
    frame=currentFrame();
   }
  }
 }
}
}
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MacroPadStudio;

class ChromaMirrorTests {
 static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
 static int Main(string[] args){
  byte[] frame=new byte[48];
  frame[0]=255;
  frame[47]=255;
  var keyboard=ChromaMirror.KeyboardColors(frame);
  Check(keyboard.Length==6&&keyboard.All(row=>row.Length==22),"Keyboard matrix dimensions");
  Check(keyboard[0][0]==255&&keyboard[5][21]==(255<<16),"Corner placement and BGR");
  Check(ChromaMirror.MouseColor(frame)==(127|(127<<16)),"Mouse weighted RGB to BGR");
  Check(ChromaMirror.MouseColor(new byte[48])==0,"Black frame");
  Check(ChromaMirror.SessionUri("http://localhost:1234/chromasdk").IsLoopback,"Local session accepted");
  bool refused=false;
  try{ChromaMirror.SessionUri("http://example.com:1234/chromasdk");}catch(IOException){refused=true;}
  Check(refused,"Non-local session rejected");
  if(args.Contains("--chroma"))Live(frame);
  Console.WriteLine("PASS Chroma frame conversion and local session validation");
  return 0;
 }
 static void Live(byte[] frame){
  // Authorized short hardware smoke test. Always release the Chroma session.
  var mirror=new ChromaMirror(()=>frame);
  try{
   for(int i=0;i<20&&!mirror.Status.Contains("принимает");i++)Task.Delay(250).GetAwaiter().GetResult();
   Console.WriteLine(mirror.Status);
   Check(mirror.Status.Contains("принимает"),"Chroma did not accept the frame.");
  }finally{mirror.Stop().GetAwaiter().GetResult();}
 }
}

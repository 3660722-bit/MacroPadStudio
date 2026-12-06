using System;
using System.Linq;
using System.IO;
using System.ComponentModel;
using MacroPadStudio;
class ControllerConnectionTests {
 static int checks;static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
 static HidDevice Target(string serial="SDCX-BETA-A"){return new HidDevice{Vid=0x0817,Pid=0xd18a,Serial=serial,Path="test&mi_02#controller",UsagePage=0xff00,Usage=2,InputLength=65,OutputLength=65};}
 static int Main(){try{
  var target=Target();Check(Backups.SelectDevice(new[]{target})==target,"Exact target accepted");
  var other=Target("SDCX-BETA-B");Check(Backups.SelectDevice(new[]{other})==other,"Another D18A serial accepted");
  Check(Backups.SelectDevice(new[]{other},"sdcx-beta-b")==other,"Case-insensitive identity");
  bool different=false;try{Backups.SelectDevice(new[]{other},target.Serial);}catch(IOException){different=true;}Check(different,"Different controller cannot receive an old operation");
  bool rejected=false;try{Backups.SelectDevice(new HidDevice[0]);}catch(ControllerUnavailableException){rejected=true;}Check(rejected,"Missing interface is retryable");
  rejected=false;try{Backups.SelectDevice(new[]{Target(),Target()});}catch(IOException e){rejected=!ControllerConnection.IsDisconnected(e);}Check(rejected,"Ambiguity remains a hard stop");
  foreach(var wrong in new[]{new HidDevice{Vid=0x0817,Pid=0xd18a,Path="mi_00"},Target(""),new HidDevice{Vid=0x0817,Pid=0xd18a,Serial="OTHER",Path="test&mi_02#controller",UsagePage=0xff00,Usage=1,InputLength=65,OutputLength=65}}){rejected=false;try{Backups.SelectDevice(new[]{wrong});}catch(ControllerUnavailableException){rejected=true;}Check(rejected,"Unverified device never selected");}
  foreach(int code in new[]{2,6,1167})Check(ControllerConnection.IsDisconnected(new Win32Exception(code)),"Missing device Win32 classified");
  Check(ControllerConnection.IsDisconnected(new IOException("outer",new Win32Exception(1167))),"Nested disconnect classified");Check(ControllerConnection.IsDisconnected(new TimeoutException()),"Unresponsive connection is retryable");
  Check(!ControllerConnection.IsDisconnected(new IOException("Settings changed")),"Integrity mismatch is not retried");Check(!ControllerConnection.IsDisconnected(new Win32Exception(5)),"Access denied is not silently retried");Check(!ControllerConnection.IsDisconnected(new InvalidOperationException("bad config")),"Validation failures remain visible");
  Console.WriteLine("PASS "+checks+" exact-device selection, transient disconnect and timeout recognition, other serials, ambiguity/cross-device/access/integrity guards; no hardware writes");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}

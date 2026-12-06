using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace MacroPadStudio {
public sealed class VerifiedCalibration {
 public string Serial,AssignmentsSha256,Evidence,CompletedUtc;
 public int[] WireForPhysical;
}
public static class CalibrationStore {
 static string StorePath(string serial){return Path.Combine(DeviceIdentity.DirectoryFor(serial,"Calibration"),"verified-calibration.json");}
 // Layout checked with physical key presses on the verified D18A v100 firmware.
 static readonly int[] D18AV100={0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,24,23,25,27,26};
 internal static VerifiedCalibration ForVerifiedFirmware(string serial){
  return LoadTopology(serial)??new VerifiedCalibration{Serial=serial,WireForPhysical=D18AV100.ToArray()};
 }
 public static string Hash(Assignment[] assignments){if(assignments==null||assignments.Length!=28)throw new InvalidOperationException("Неполная таблица");byte[] bytes=assignments.SelectMany(a=>new[]{a.Type,a.A,a.B,a.C}).ToArray();using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");}
 public static bool ValidMap(int[] map){if(map==null||map.Length!=28||map.Distinct().Count()!=28)return false;for(int i=0;i<16;i++)if(map[i]!=i)return false;for(int d=0;d<4;d++){int p=16+d*3;if(map[p]!=p || !((map[p+1]==p+1&&map[p+2]==p+2)||(map[p+1]==p+2&&map[p+2]==p+1)))return false;}return true;}
 public static void Save(int[] map,string evidence){if(!ValidMap(map))throw new InvalidOperationException("Неверная карта");var data=new VerifiedCalibration{Serial=Assignments.CurrentSerial,AssignmentsSha256=Hash(Assignments.Current),WireForPhysical=map.ToArray(),Evidence=evidence,CompletedUtc=DateTime.UtcNow.ToString("o")};string path=StorePath(data.Serial);Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,new JavaScriptSerializer().Serialize(data));}
 public static VerifiedCalibration Load(){try{var data=LoadTopology(Assignments.CurrentSerial);if(data==null||data.AssignmentsSha256!=Hash(Assignments.Current))return null;return data;}catch{return null;}}
#if !PUBLIC_BETA
 public static VerifiedCalibration LoadTopology(){return LoadTopology(Backups.Device().Serial);}
#endif
 public static VerifiedCalibration LoadTopology(string serial){try{string path=StorePath(serial);if(!File.Exists(path))return null;var data=new JavaScriptSerializer().Deserialize<VerifiedCalibration>(File.ReadAllText(path));return data!=null&&DeviceIdentity.Matches(data.Serial,serial)&&ValidMap(data.WireForPhysical)?data:null;}catch{return null;}}
}
}

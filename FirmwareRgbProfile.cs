using System;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
namespace MacroPadStudio {
// Fingerprints of executable paths in the twice-read, installed D18A v100.
// Refuse this RAM protocol if any relevant instruction or LED routing differs.
internal static class FirmwareRgbProfile {
 internal static readonly int[] LedMap={0,3,6,9,12,15,1,4,7,10,13,16,2,5,8,11};
 static readonly int[] Addresses={0x3ca0,0x3cd8,0x3d10,0x396e,0x3900,0x3938,0x3b94,0x2026,0x1e64,0x1e9c,0x4c5c,0x4c78,0x10e5};
 static readonly int[] Lengths={56,56,10,28,56,56,10,48,56,28,14,10,16};
 static readonly string[] Hashes={"E9A14D37ECE3C7590419FAC4F9691561B6DA8B35941F5B07F43674A67F5B7927","DB2EE4B5E7A6912868F65DEA4C6AE640D14EEB6D705D4D08D3A87F1BAF8A81CC","A54E60D9710E3CEDED556CF49E81985E0E0C521D0C28AE8C534ACEBCF2E940FF","D8CF3BF8D61A1ADA3CB31167130CDCE6ED59072A8662967193EAF27DE7EB2C0E","50D95C7A889228AE00380F3371CFFCE99E16D8B257F89C92F916E11D1C4AD8F8","1B9CF97139E626F95BE76F12E1D566F9A2E2BE818ABE83233791F692B3627882","F48533BBB47A00CB7D455987D1FCE4333C2C57C6B29D32D7AF30F43181B36CA9","9D8D275DBB18A7B901DDA28BF5CFE784FA8C664CDA6567E1FE5427DA0650B220","08AD87019E37881306CD4D719E935962861B3FCE6D78D5F19338F85AB86B68BD","921F15F320993941819F9C9AE2B0958C5B24D6EF9B2D77380C807EACDA1F5E01","833D3D1BD096F3FB40D4027482CFB921C52DBFB256AC0910F2A775EA2078C2CD","C47817991B0299B695CADB83ED7AA197BCF431A700B07E8E02A60EFF5692DF83","69EDD169FF0D6A559C211DB6ED781A4D2F3D7D9657E566C1CA0FADF7F99AD093"};
 internal static async Task<bool> IsVerified(HidDevice device,byte[] info){
  if(!device.Target||info[9]!=100)return false;
  for(int i=0;i<Addresses.Length;i++){
   var block=await Hid.ReadRomAuditBlock(device,Addresses[i]);
   if(DeviceSnapshot.Sha(block.Take(Lengths[i]).ToArray())!=Hashes[i])return false;
  }
  return true;
 }
 internal static async Task Verify(HidDevice device){
  if(!await IsVerified(device,await Hid.Query(device,5)))
   throw new IOException("Для этой прошивки доступно только чтение. Запись проверена на SDCX D18A v100.");
 }
}
}

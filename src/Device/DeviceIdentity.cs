using System;
using System.IO;
using System.Text;

namespace MacroPadStudio {
static class DeviceIdentity {
 internal static bool Matches(string first,string second){
  return !string.IsNullOrWhiteSpace(first)&&!string.IsNullOrWhiteSpace(second)&&
   string.Equals(first.Trim(),second.Trim(),StringComparison.OrdinalIgnoreCase);
 }
 internal static string DirectoryFor(string serial,string area){
  if(string.IsNullOrWhiteSpace(serial))throw new ArgumentException(L10n.T("У контроллера нет серийного номера."), "serial");
  string key=DeviceSnapshot.Sha(Encoding.UTF8.GetBytes(serial.Trim().ToUpperInvariant()));
  return Path.Combine(Program.Data,"Devices",key,area);
 }
}
}

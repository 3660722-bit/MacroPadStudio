using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace MacroPadStudio {
static class Program {
 public static System.Threading.EventWaitHandle ShowRequest;
 internal static bool RestartForLanguage;
#if PUBLIC_BETA
 public static readonly string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MacroPadStudio.Beta");
 internal const string AutoRunValue="MacroPadStudio.Beta";
#else
 public static readonly string Data=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MacroPadStudio");
 internal const string AutoRunValue="MacroPadStudio";
#endif
 [STAThread] static void Main(string[] args) {
  Directory.CreateDirectory(Data);
  bool created;
  using(ShowRequest=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\MacroPadStudioShow"))
  using(var mutex=new System.Threading.Mutex(true,"Local\\MacroPadStudio",out created)){
   if(!created){ShowRequest.Set();return;}
   Application.EnableVisualStyles();
   Application.SetCompatibleTextRenderingDefault(false);
   L10n.Load();
   Application.Run(new StudioForm(args.Contains("--tray")));
   mutex.ReleaseMutex();
  }
  if(RestartForLanguage)System.Diagnostics.Process.Start(Application.ExecutablePath);
 }
}
}

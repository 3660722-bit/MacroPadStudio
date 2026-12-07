using System.Threading;
using System.Threading.Tasks;
namespace MacroPadStudio {
sealed partial class StudioForm {
 async Task WaitForDeviceAtStartup(){using(var deviceGate=new Semaphore(1,1,"Local\\MacroPadStudioRead")){for(int attempt=0;attempt<120;attempt++){if(deviceGate.WaitOne(0)){deviceGate.Release();return;}status.Text=L10n.T("Ожидаю завершения диагностики пада…");await Task.Delay(500);}}}
}
}

using System;
using System.IO;
using System.ComponentModel;
namespace MacroPadStudio {
public sealed class ControllerUnavailableException:IOException {
 public ControllerUnavailableException():base("Контроллер временно отключён. Ожидаю подключения SDCX…"){}
}
public static class ControllerConnection {
 public static bool IsDisconnected(Exception e){for(var at=e;at!=null;at=at.InnerException){if(at is ControllerUnavailableException||at is TimeoutException)return true;var io=at as IOException;if(io!=null){int code=io.HResult&65535;if(code==2||code==6||code==1167)return true;}var native=at as Win32Exception;if(native!=null&&(native.NativeErrorCode==2||native.NativeErrorCode==6||native.NativeErrorCode==1167))return true;}return false;}
}
}

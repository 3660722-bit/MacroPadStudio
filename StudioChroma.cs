using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed partial class StudioForm {
 ChromaMirror chromaMirror;
 Button chromaToggle;
 Label chromaStatus;
 bool stoppingChroma;

 void AddChromaControls(FlowLayoutPanel stack){
  stack.Controls.Add(InfoCard("Razer Chroma",
   L10n.T("Программный эффект пада передаётся совместимой клавиатуре и мыши Razer. Клавиатура повторяет рисунок, мышь показывает общий цвет."),105));
  chromaStatus=TextLabel(L10n.T("Синхронизация выключена"),760);
  stack.Controls.Add(chromaStatus);
  chromaToggle=Btn(L10n.T("Включить синхронизацию Chroma"),async delegate{
   if(chromaMirror!=null){await StopChroma();return;}
   chromaMirror=new ChromaMirror(ChromaFrame);
   chromaToggle.Text=L10n.T("Отключить синхронизацию Chroma");
   RefreshChromaStatus();
  });
  stack.Controls.Add(chromaToggle);
 }
 byte[] ChromaFrame(){
  var wave=softwareWave;
  return wave!=null&&wave.Running&&wave.Failure==null&&!wave.FrameOverdue?wave.LastFrame:null;
 }
 async Task StopChroma(){
  if(stoppingChroma||chromaMirror==null)return;
  stoppingChroma=true;
  chromaToggle.Enabled=false;
  chromaStatus.Text=L10n.T("Завершаю сеанс Chroma…");
  try{await chromaMirror.Stop();}
  finally{
   chromaMirror=null;
   stoppingChroma=false;
   chromaToggle.Text=L10n.T("Включить синхронизацию Chroma");
   chromaToggle.Enabled=true;
   RefreshChromaStatus();
  }
 }
 void RefreshChromaStatus(){
  if(chromaStatus==null||stoppingChroma)return;
  string value=chromaMirror==null?L10n.T("Синхронизация выключена"):chromaMirror.Status;
  if(chromaStatus.Text!=value)chromaStatus.Text=value;
 }
}
}

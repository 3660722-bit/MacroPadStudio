using System;
namespace MacroPadStudio {
sealed partial class StudioForm {
 System.Windows.Forms.Label regulatorOverview;
 string GestureName(){return selected<16?L10n.T("Нажатие клавиши"):part==1?L10n.T("Поворот против часовой стрелки"):part==2?L10n.T("Поворот по часовой стрелке"):L10n.T("Нажатие регулятора");}
 static string HumanAction(Assignment a){return a.Type==32&&a.B==83&&a.A==0?L10n.T("Переключение Num Lock"):L10n.Caption(a.Name);}
}
}

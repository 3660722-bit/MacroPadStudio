using System.Drawing;
using System.Windows.Forms;

namespace MacroPadStudio {
static class StudioDialogs {
 internal static string EditDescription(IWin32Window owner,string element,string current,string suggested){
  using(var dialog=new Form{AutoScaleDimensions=new SizeF(96,96),AutoScaleMode=AutoScaleMode.Dpi,Text=L10n.T("Описание действия"),ClientSize=new Size(480,230),FormBorderStyle=FormBorderStyle.FixedDialog,
   StartPosition=FormStartPosition.CenterParent,Font=new Font("Segoe UI",10),Icon=StudioIcon.Create(),MinimizeBox=false,MaximizeBox=false}){
   var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(20),RowCount=4,ColumnCount=1};
   layout.RowStyles.Add(new RowStyle(SizeType.Absolute,32));
   layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
   layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
   layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
   dialog.Controls.Add(layout);
   layout.Controls.Add(new Label{Text=element,Dock=DockStyle.Fill,Tag="neon-heading"},0,0);
   var input=new TextBox{Text=current??"",MaxLength=180,Dock=DockStyle.Fill,Multiline=true,AccessibleName=L10n.T("Личное описание")};
   layout.Controls.Add(input,0,1);
   string hint=string.IsNullOrWhiteSpace(suggested)?L10n.T("Описание будет видно в таблице и при наведении на клавишу."):L10n.T("Пустое поле возвращает подсказку раскладки.");
   layout.Controls.Add(new Label{Text=hint,Dock=DockStyle.Fill,Padding=new Padding(0,8,0,0)},0,2);
   var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};
   var save=new StudioButton{Text=L10n.T("Сохранить"),AutoSize=true,Height=36,DialogResult=DialogResult.OK,Tag="primary"};
   var cancel=new StudioButton{Text=L10n.T("Отмена"),AutoSize=true,Height=36,DialogResult=DialogResult.Cancel};
   actions.Controls.Add(save);
   actions.Controls.Add(cancel);
   layout.Controls.Add(actions,0,3);
   dialog.AcceptButton=save;
   dialog.CancelButton=cancel;
   StudioTheme.Apply(dialog);
   dialog.ActiveControl=input;
   return dialog.ShowDialog(owner)==DialogResult.OK?input.Text.Replace("\r"," ").Replace("\n"," ").Trim():null;
  }
 }

 public static DialogResult Show(IWin32Window owner,string text,string title="MacroPad Studio",MessageBoxButtons buttons=MessageBoxButtons.OK,MessageBoxIcon icon=MessageBoxIcon.None){using(var dialog=new Form{AutoScaleDimensions=new SizeF(96,96),AutoScaleMode=AutoScaleMode.Dpi,Text=title,Size=new Size(620,350),MinimumSize=new Size(500,280),StartPosition=FormStartPosition.CenterParent,Font=new Font("Segoe UI",10),Icon=StudioIcon.Create(),MinimizeBox=false,MaximizeBox=false}){var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(24),RowCount=2};root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,52));dialog.Controls.Add(root);var message=new TextBox{Text=text,Multiline=true,ReadOnly=true,Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical};root.Controls.Add(message,0,0);var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};var ok=new StudioButton{Text=buttons==MessageBoxButtons.OK?L10n.T("Понятно"):L10n.T("Подтвердить"),AutoSize=true,Height=38,FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.OK};actions.Controls.Add(ok);dialog.AcceptButton=ok;if(buttons!=MessageBoxButtons.OK){var cancel=new StudioButton{Text=L10n.T("Отмена"),AutoSize=true,Height=38,FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel};actions.Controls.Add(cancel);dialog.CancelButton=cancel;}root.Controls.Add(actions,0,1);StudioTheme.Apply(dialog);ok.BackColor=StudioTheme.Accent;ok.ForeColor=Color.Black;return dialog.ShowDialog(owner);}}
}
}

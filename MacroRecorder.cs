using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MacroPadStudio {
sealed class RecordingSurface:Control {
 public readonly List<MacroEvent> Recorded=new List<MacroEvent>();readonly HashSet<byte> held=new HashSet<byte>();DateTime previous;
 public RecordingSurface(){SetStyle(ControlStyles.Selectable|ControlStyles.UserPaint,true);TabStop=true;BackColor=StudioTheme.Panel;Font=new Font("Segoe UI",12);}
 public override bool PreProcessMessage(ref Message msg){return false;}
 protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(StudioTheme.Background);if(Recorded.Count==0){TextRenderer.DrawText(e.Graphics,L10n.T("Нажмите нужные клавиши здесь.\r\nСобытия появятся в списке."),Font,ClientRectangle,StudioTheme.Secondary,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}int first=Math.Max(0,Recorded.Count-6),y=LogicalToDeviceUnits(14);for(int i=first;i<Recorded.Count;i++){var item=Recorded[i];string text=(i+1)+". "+(item.Press?L10n.T("Нажатие"):L10n.T("Отпускание"))+"  "+Assignment.Key((byte)item.Code)+"    ·    "+item.Delay+L10n.T(" мс");TextRenderer.DrawText(e.Graphics,text,Font,new Rectangle(LogicalToDeviceUnits(18),y,Width-LogicalToDeviceUnits(36),LogicalToDeviceUnits(30)),i==Recorded.Count-1?StudioTheme.Accent:StudioTheme.Text,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);y+=LogicalToDeviceUnits(32);}}
 protected override void WndProc(ref Message m){if(m.Msg==0x100||m.Msg==0x101||m.Msg==0x104||m.Msg==0x105){bool press=m.Msg==0x100||m.Msg==0x104;long bits=m.LParam.ToInt64();byte key=KeyCatalog.Usage((Keys)m.WParam.ToInt32(),(int)((bits>>16)&255),(bits&0x1000000)!=0);if(key!=0 && (press?held.Add(key):held.Remove(key))){var now=DateTime.UtcNow;if(Recorded.Count>0)Recorded[Recorded.Count-1].Delay=Math.Min(65535,(int)(now-previous).TotalMilliseconds);Recorded.Add(new MacroEvent{Code=key,Kind=2,Press=press});previous=now;Invalidate();}return;}if(m.Msg==0x102||m.Msg==0x106)return;base.WndProc(ref m);}
 public void Finish(){foreach(byte key in held)Recorded.Add(new MacroEvent{Code=key,Kind=2,Press=false});held.Clear();EnsurePlaybackTiming(Recorded);}
 // Back-to-back reports with zero delays can collapse into one HID polling interval.
 // Apply this only to fresh recordings; manually edited/device-read macros retain their timings.
 internal static void EnsurePlaybackTiming(List<MacroEvent> events){foreach(var e in events)e.Delay=Math.Max(50,e.Delay);}
}
sealed class MacroRecorder:Form {
 public List<MacroEvent> Recorded;readonly RecordingSurface surface;readonly System.Windows.Forms.Timer timer;readonly DateTime started=DateTime.UtcNow;
 public MacroRecorder(){AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;Text=L10n.T("Запись клавиатуры · черновик");Icon=StudioIcon.Create();Size=new Size(680,390);Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterParent;var root=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(24),RowCount=3};root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));Controls.Add(root);var state=new Label{Text=L10n.T("● ЗАПИСЬ"),Dock=DockStyle.Fill,Font=new Font("Segoe UI",14,FontStyle.Bold)};root.Controls.Add(state,0,0);surface=new RecordingSurface{Dock=DockStyle.Fill};root.Controls.Add(surface,0,1);var actions=new FlowLayoutPanel{Dock=DockStyle.Fill};var stop=new StudioButton{Text=L10n.T("Готово — в редактор"),AutoSize=true,Height=40,FlatStyle=FlatStyle.Flat};stop.Click+=delegate{surface.Finish();Recorded=surface.Recorded;DialogResult=DialogResult.OK;Close();};var cancel=new StudioButton{Text=L10n.T("Отмена"),AutoSize=true,Height=40,FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel};actions.Controls.Add(stop);actions.Controls.Add(cancel);root.Controls.Add(actions,0,2);StudioTheme.Apply(this);stop.BackColor=StudioTheme.Accent;stop.ForeColor=Color.Black;state.ForeColor=StudioTheme.Accent;timer=new System.Windows.Forms.Timer{Interval=200};timer.Tick+=delegate{state.Text=L10n.T("● ЗАПИСЬ   ")+(DateTime.UtcNow-started).ToString(@"mm\:ss")+"   ·   "+L10n.T("событий: ")+surface.Recorded.Count;};timer.Start();FormClosed+=delegate{timer.Dispose();};Shown+=delegate{surface.Focus();};}
}
}

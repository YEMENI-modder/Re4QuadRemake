using System;using System.Drawing;using System.Windows.Forms;using System.ComponentModel;
namespace PowerLib.WinForms.Controls{
 public sealed class XButton:Control{public XButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);}public Color StartColor{get;set;}public Color EndColor{get;set;}public Color BorderColor{get;set;}public int BorderWidth{get;set;}public int RoundedRectangleCornerRadius{get;set;}
  protected override void OnPaint(PaintEventArgs e){using(var b=new SolidBrush(StartColor))e.Graphics.FillRectangle(b,ClientRectangle);using(var p=new Pen(BorderColor))e.Graphics.DrawRectangle(p,0,0,Width-1,Height-1);TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,ForeColor);}}
 public sealed class XGroupBox:Panel{private Brush _brsTitle=null;public Color BorderColor{get;set;}public int BorderWidth{get;set;}public Color TitleMarkColor{get;set;}public string Title{get;set;}}
 public sealed class XRadioButton:RadioButton{public Color OuterCircleColor{get;set;}public Color InnerCircleColor{get;set;}}
}
namespace ReaLTaiizor.Controls{
 public sealed class HopeCheckBox:CheckBox{public Color CheckedColor{get;set;}public Color DisabledColor{get;set;}public Color DisabledStringColor{get;set;}public bool Enable{get;set;}public Color EnabledCheckedColor{get;set;}public Color EnabledStringColor{get;set;}public Color EnabledUncheckedColor{get;set;}}
 public sealed class HopeTextBox:UserControl{TextBox t=new TextBox();public Color BaseColor{get;set;}public Color BorderColorA{get;set;}public Color BorderColorB{get;set;}public string Hint{get;set;}public bool UseSystemPasswordChar{get;set;}public int MaxLength{get;set;}public bool Multiline{get;set;}public ScrollBars ScrollBars{get;set;}public string SelectedText{get;set;}public int SelectionLength{get;set;}public int SelectionStart{get;set;}public char PasswordChar{get;set;}public bool ReadOnly{get;set;}}
 public sealed class HopeToggle:CheckBox{public Color BaseColor{get;set;}public Color BaseColorA{get;set;}public Color BaseColorB{get;set;}public Color HeadColorA{get;set;}public Color HeadColorB{get;set;}public Color HeadColorC{get;set;}public Color HeadColorD{get;set;}}
}

using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Forms;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    internal static class HexDecimalValue
    {
        private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

        public static string FormatHex(byte[] bytes, bool rawOrder)
            => BitConverter.ToString(rawOrder ? bytes : bytes.Reverse().ToArray()).Replace("-", "");

        public static string FormatDecimal(byte[] bytes, bool signed)
        {
            ulong number = ToNumber(bytes);
            if (!signed) return number.ToString(Culture);
            int shift = 64 - bytes.Length * 8;
            return (unchecked((long)(number << shift)) >> shift).ToString(Culture);
        }

        public static byte[] ParseHex(string text, int width, bool rawOrder)
        {
            text = text.Trim().Replace(" ", "");
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) text = text.Substring(2);
            if (rawOrder && text.Length == width * 2 && text.All(Uri.IsHexDigit))
                return Enumerable.Range(0, width).Select(i => Convert.ToByte(text.Substring(i * 2, 2), 16)).ToArray();
            if (!rawOrder && ulong.TryParse(text, NumberStyles.AllowHexSpecifier, Culture, out ulong value) &&
                (width == 8 || value < (1UL << (width * 8))))
                return ToBytes(value, width);
            throw new FormatException(Lang.T("Invalid HEX value."));
        }

        public static byte[] ParseDecimal(string text, int width, bool signed)
        {
            int bits = width * 8;
            if (signed)
            {
                if (long.TryParse(text.Trim(), NumberStyles.AllowLeadingSign, Culture, out long value) &&
                    (bits == 64 || (value >= -(1L << (bits - 1)) && value < (1L << (bits - 1)))))
                    return ToBytes(unchecked((ulong)value), width);
            }
            else if (ulong.TryParse(text.Trim(), NumberStyles.None, Culture, out ulong value) &&
                (bits == 64 || value < (1UL << bits)))
                return ToBytes(value, width);
            throw new FormatException(Lang.T("Decimal value is outside the field's range."));
        }

        private static byte[] ToBytes(ulong value, int width)
            => Enumerable.Range(0, width).Select(i => (byte)(value >> (8 * i))).ToArray();

        private static ulong ToNumber(byte[] bytes)
        {
            ulong number = 0;
            for (int i = 0; i < bytes.Length; i++) number |= (ulong)bytes[i] << (8 * i);
            return number;
        }

        public static byte[] GetBytes(object value)
        {
            if (value is byte[] bytes && bytes.Length >= 1 && bytes.Length <= 8) return (byte[])bytes.Clone();
            if (value is byte b) return new[] { b };
            if (value is sbyte sb) return new[] { unchecked((byte)sb) };
            if (value is ushort u16) return BitConverter.GetBytes(u16);
            if (value is short s16) return BitConverter.GetBytes(s16);
            if (value is uint u32) return BitConverter.GetBytes(u32);
            if (value is int s32) return BitConverter.GetBytes(s32);
            if (value is ulong u64) return BitConverter.GetBytes(u64);
            if (value is long s64) return BitConverter.GetBytes(s64);
            return null;
        }

        public static object GetValue(byte[] bytes, object original)
        {
            if (original is byte[]) return bytes;
            if (original is byte) return bytes[0];
            if (original is sbyte) return unchecked((sbyte)bytes[0]);
            if (original is ushort) return BitConverter.ToUInt16(bytes, 0);
            if (original is short) return BitConverter.ToInt16(bytes, 0);
            if (original is uint) return BitConverter.ToUInt32(bytes, 0);
            if (original is int) return BitConverter.ToInt32(bytes, 0);
            if (original is ulong) return BitConverter.ToUInt64(bytes, 0);
            return BitConverter.ToInt64(bytes, 0);
        }
    }

    // Add this editor to a property or set it on its dynamic descriptor to enable the two inputs.
    public class HexDecimalEditor : UITypeEditor
    {
        private readonly bool signedBytes;
        private readonly bool inlineOnly;
        public HexDecimalEditor() : this(false, false) { }
        public HexDecimalEditor(bool signedBytes, bool inlineOnly)
        {
            this.signedBytes = signedBytes;
            this.inlineOnly = inlineOnly;
        }

        public override UITypeEditorEditStyle GetEditStyle(ITypeDescriptorContext context)
            => inlineOnly || Globals.BackupConfigs?.UseSplitHexDecimal == false ? UITypeEditorEditStyle.None : UITypeEditorEditStyle.Modal;

        internal void Load(HexDecimalInputs inputs, object value)
        {
            inputs.LoadValue(value, value is byte[] ? signedBytes : value is sbyte || value is short || value is int || value is long);
        }

        public override object EditValue(ITypeDescriptorContext context, IServiceProvider provider, object value)
        {
            using (var dialog = new Form { Text = Lang.T("HEX / DEC"), ClientSize = new Size(328, 86),
                FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false, MinimizeBox = false, ShowInTaskbar = false })
            {
                var inputs = new HexDecimalInputs { Bounds = new Rectangle(8, 8, 312, 28) };
                Load(inputs, value);
                void Accept() { if (inputs.Valid) dialog.DialogResult = DialogResult.OK; }
                void Cancel() { dialog.DialogResult = DialogResult.Cancel; }
                var apply = PresetUi.AutoButton(Lang.T("OK"), Accept, true);
                var cancel = PresetUi.AutoButton(Lang.T("Cancel"), Cancel);
                cancel.Location = new Point(320 - cancel.Width, 48);
                apply.Location = new Point(cancel.Left - 8 - apply.Width, 48);
                inputs.InputChanged += (sender, args) => apply.Enabled = inputs.Valid;
                inputs.CommitRequested += (sender, args) => Accept();
                inputs.CancelRequested += (sender, args) => Cancel();
                dialog.Controls.AddRange(new Control[] { inputs, apply, cancel });
                PresetUi.SetKeys(dialog, Accept, Cancel);
                PresetUi.ApplyTheme(dialog);
                return dialog.ShowDialog() == DialogResult.OK && inputs.Valid ? inputs.CurrentValue : value;
            }
        }
    }

    internal sealed class HexDecimalInputs : UserControl
    {
        private readonly TextBox hex = new TextBox { AccessibleName = "HEX", AutoSize = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly TextBox dec = new TextBox { AccessibleName = "DEC", AutoSize = false, BorderStyle = BorderStyle.FixedSingle };
        private readonly Label decLabel = new Label { Text = "DEC", TextAlign = ContentAlignment.MiddleCenter };
        private object original;
        private byte[] bytes;
        private bool signed;
        private bool updating;

        public bool Valid { get; private set; }
        public object CurrentValue => Valid ? HexDecimalValue.GetValue(bytes, original) : original;
        public event EventHandler InputChanged;
        public event EventHandler CommitRequested;
        public event EventHandler CancelRequested;

        public HexDecimalInputs()
        {
            Controls.AddRange(new Control[] { hex, decLabel, dec });
            hex.TextChanged += (sender, args) => Sync(hex);
            dec.TextChanged += (sender, args) => Sync(dec);
            hex.KeyDown += HandleInputKey;
            dec.KeyDown += HandleInputKey;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int center = Width / 2;
            int labelWidth = TextRenderer.MeasureText(decLabel.Text, Font).Width;
            hex.SetBounds(0, 0, Math.Max(0, center - 2), Height);
            decLabel.SetBounds(center, 0, labelWidth, Height);
            dec.SetBounds(center + labelWidth, 0, Math.Max(0, Width - center - labelWidth), Height);
        }

        public void LoadValue(object value, bool signed)
        {
            original = value;
            this.signed = signed;
            bytes = HexDecimalValue.GetBytes(value);
            Valid = bytes != null;
            updating = true;
            hex.Text = Valid ? HexDecimalValue.FormatHex(bytes, original is byte[]) : "";
            dec.Text = Valid ? HexDecimalValue.FormatDecimal(bytes, signed) : "";
            updating = false;
            BackColor = hex.BackColor = dec.BackColor = Globals.DarkMode ? Re4QuadExtremeEditor.src.DarkMode.Shade(42) : SystemColors.Window;
            decLabel.ForeColor = hex.ForeColor = dec.ForeColor = Globals.DarkMode ? Color.White : SystemColors.WindowText;
        }

        private void Sync(TextBox active)
        {
            if (updating || bytes == null) return;
            updating = true;
            try
            {
                if (active == hex)
                {
                    bytes = HexDecimalValue.ParseHex(hex.Text, bytes.Length, original is byte[]);
                    dec.Text = HexDecimalValue.FormatDecimal(bytes, signed);
                }
                else
                {
                    bytes = HexDecimalValue.ParseDecimal(dec.Text, bytes.Length, signed);
                    hex.Text = HexDecimalValue.FormatHex(bytes, original is byte[]);
                }
                active.ForeColor = Globals.DarkMode ? Color.White : SystemColors.WindowText;
                Valid = true;
            }
            catch (FormatException)
            {
                Valid = false;
                active.ForeColor = Color.OrangeRed;
            }
            finally
            {
                updating = false;
            }
            InputChanged?.Invoke(this, EventArgs.Empty);
        }

        private void HandleInputKey(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && Valid) CommitRequested?.Invoke(this, EventArgs.Empty);
            if (e.KeyCode == Keys.Escape) CancelRequested?.Invoke(this, EventArgs.Empty);
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape)
                e.Handled = e.SuppressKeyPress = true;
        }
    }
}

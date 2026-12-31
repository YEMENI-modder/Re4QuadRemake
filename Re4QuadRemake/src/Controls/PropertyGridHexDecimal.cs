using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;

namespace Re4QuadExtremeEditor.src.Controls
{
    internal sealed class PropertyGridHexDecimal
    {
        private readonly PropertyGrid grid;
        private readonly HexDecimalInputs inputs = new HexDecimalInputs();
        private readonly Action<Action> edit;
        private GridItem row;
        private object instance;
        private object lastValue;
        private bool committing;

        public PropertyGridHexDecimal(PropertyGrid grid, Action<Action> edit)
        {
            this.grid = grid;
            this.edit = edit;
            inputs.Visible = false;
            inputs.CommitRequested += (s, e) => Commit();
            inputs.CancelRequested += (s, e) => Reload();
            inputs.Leave += (s, e) => Commit();
            var timer = new Timer { Interval = 90, Enabled = true };
            timer.Tick += (s, e) => Update();
            grid.SelectedGridItemChanged += (s, e) => Update();
            grid.SelectedObjectsChanged += (s, e) => Update();
            grid.Disposed += (s, e) => timer.Dispose();
        }

        private void Update()
        {
            if (committing || grid.IsDisposed) return;
            if (Globals.BackupConfigs?.UseSplitHexDecimal == false)
            {
                inputs.Visible = false;
                return;
            }
            var selected = grid.SelectedGridItem;
            var editor = selected?.PropertyDescriptor?.GetEditor(typeof(System.Drawing.Design.UITypeEditor)) as HexDecimalEditor;
            var view = grid.Controls.Cast<Control>().FirstOrDefault(c => c.GetType().Name == "PropertyGridView");
            var native = view?.Controls.OfType<TextBox>().FirstOrDefault(c => c.Visible);
            if (editor == null || grid.SelectedObjects.Length != 1 || !grid.Visible || native == null ||
                native.Width < 85 || native.Top < 0 || native.Bottom > view.ClientSize.Height)
            {
                inputs.Visible = false;
                return;
            }

            if (row != selected || instance != grid.SelectedObject ||
                (!inputs.ContainsFocus && !Same(lastValue, selected.Value)))
            {
                row = selected;
                instance = grid.SelectedObject;
                lastValue = row.Value;
                editor.Load(inputs, lastValue);
            }
            if (inputs.Parent != view) view.Controls.Add(inputs);
            if (inputs.Font != native.Font) inputs.Font = native.Font;
            var place = native.Bounds;
            place.Width -= PropertyGridCamButton.Reserved;
            if (inputs.Bounds != place) inputs.Bounds = place;
            inputs.Visible = true;
            if (view.Controls.GetChildIndex(inputs) > view.Controls.GetChildIndex(native)) inputs.BringToFront();
        }

        private void Reload()
        {
            if (row?.PropertyDescriptor?.GetEditor(typeof(System.Drawing.Design.UITypeEditor)) is HexDecimalEditor editor)
                editor.Load(inputs, lastValue);
        }

        private void Commit()
        {
            if (committing || row == null || instance != grid.SelectedObject) return;
            if (!inputs.Valid)
            {
                Reload();
                return;
            }
            object value = inputs.CurrentValue;
            if (Same(lastValue, value)) { Reload(); return; }

            committing = true;
            try
            {
                edit(() => row.PropertyDescriptor.SetValue(instance, value));
                lastValue = row.PropertyDescriptor.GetValue(instance);
                Reload();
            }
            finally { committing = false; }
        }

        private static bool Same(object a, object b) =>
            a is byte[] left && b is byte[] right ? left.SequenceEqual(right) : Equals(a, b);
    }
}

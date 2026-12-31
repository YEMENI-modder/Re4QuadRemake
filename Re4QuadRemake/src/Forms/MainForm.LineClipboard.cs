using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.MyProperty;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor
{
    public partial class MainForm
    {
        private const string QuadLineFormat = "RE4QuadRemake.LineArray";

        private bool EditorTextHasFocus()
        {
            if (propertyGridObjs.ContainsFocus) return true;
            Control focus = ActiveControl;
            while (focus is ContainerControl parent && parent.ActiveControl != null) focus = parent.ActiveControl;
            return focus is TextBoxBase || focus is ComboBox;
        }

        private (byte[] Bytes, Action<byte[]> Write)? GetLineArray(Object3D node)
        {
            if (node?.Parent == null) return null;
            ushort id = node.ObjLineRef;

            if (node.Group == GroupType.AEV || node.Group == GroupType.ITA)
            {
                bool aev = node.Group == GroupType.AEV;
                var methods = aev ? DataBase.FileAEV.Methods : DataBase.FileITA.Methods;
                return (methods.ReturnLine(id), bytes =>
                {
                    methods.SetLine(id, bytes);
                    DataBase.Extras.UpdateExtraNodes(id, methods.GetSpecialType(id), aev ? SpecialFileFormat.AEV : SpecialFileFormat.ITA);
                });
            }

            if (node.Group == GroupType.ESL)
            {
                var methods = DataBase.FileESL.Methods;
                return (methods.ReturnLine(id), bytes => methods.SetLine(id, bytes));
            }

            object owner = PropertyFactory.Create(node, updateMethods);
            var line = owner?.GetType().GetProperty("Line");
            if (line?.PropertyType != typeof(byte[]) || !(line.GetValue(owner) is byte[] data) || data.Length == 0) return null;
            Action<byte[]> write = line.CanWrite && line.GetCustomAttribute<ReadOnlyAttribute>()?.IsReadOnly != true
                ? (Action<byte[]>)(bytes => line.SetValue(owner, bytes)) : null;
            return (data, write);
        }

        internal static byte[] ParseLineArray(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string hex = new string(text.Where(c => !char.IsWhiteSpace(c) && c != '-' && c != '_' && c != ',').ToArray());
            if (hex.Length == 0 || hex.Length > 131070 || hex.Length % 2 != 0) return null;
            var bytes = new byte[hex.Length / 2];
            for (int i = 0; i < bytes.Length; i++)
                if (!byte.TryParse(hex.Substring(i * 2, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out bytes[i]))
                    return null;
            return bytes;
        }

        private bool HandleLineClipboard(Keys key)
        {
            if (key != (Keys.Control | Keys.C) && key != (Keys.Control | Keys.V)) return false;
            if (EditorTextHasFocus() || DataBase.SelectedNodes == null) return false;

            var nodes = DataBase.SelectedNodes.Values.OfType<Object3D>().ToArray();
            if (nodes.Length == 0) return false;
            try
            {
                if (key == (Keys.Control | Keys.C))
                {
                    if (nodes.Length != 1)
                    {
                        ShowEditStatus(Lang.T("Select one entry to copy its line array."));
                        return true;
                    }
                    var line = GetLineArray(nodes[0]);
                    if (!line.HasValue)
                    {
                        ShowEditStatus(Lang.T("This entry has no line array."));
                        return true;
                    }

                    string hex = BitConverter.ToString(line.Value.Bytes).Replace('-', ' ');
                    var data = new DataObject();
                    data.SetData(QuadLineFormat, hex);
                    data.SetText(hex);
                    Clipboard.SetDataObject(data, true, 3, 40);
                    ShowEditStatus(Lang.T("Copied {0} bytes from {1}", line.Value.Bytes.Length, nodes[0].AltText));
                    return true;
                }

                IDataObject clipboard = Clipboard.GetDataObject();
                string text = clipboard?.GetData(QuadLineFormat) as string ?? clipboard?.GetData(DataFormats.UnicodeText) as string;
                byte[] source = ParseLineArray(text);
                if (source == null)
                {
                    ShowEditStatus(Lang.T("The clipboard does not contain a hex line array."));
                    return true;
                }

                var targets = new List<Action<byte[]>>();
                foreach (var node in nodes)
                {
                    var line = GetLineArray(node);
                    if (!line.HasValue || line.Value.Write == null || source.Length != line.Value.Bytes.Length)
                    {
                        ShowEditStatus(Lang.T("Cannot paste {0} bytes into {1}. Line arrays must match in size.", source.Length, node.AltText));
                        return true;
                    }
                    targets.Add(line.Value.Write);
                }

                using (UndoManager.TrackSelected(Lang.T("Paste line array")))
                    foreach (var target in targets)
                        target((byte[])source.Clone());

                treeViewObjs_AfterSelect(treeViewObjs, new TreeViewEventArgs(treeViewObjs.SelectedNodes.Values.LastOrDefault()));
                InvalidateLinkedEntries();
                objectMove.UpdateSelection();
                UpdatePropertyGrid();
                ShowEditStatus(Lang.T("Pasted {0} bytes into {1} entries", source.Length, targets.Count));
                return true;
            }
            catch (Exception ex) when (ex is ExternalException || ex is ArgumentException || ex is System.Reflection.TargetInvocationException || ex is InvalidOperationException)
            {
                ShowEditStatus(Lang.T("Line array operation failed: {0}", (ex.InnerException ?? ex).Message));
                return true;
            }
        }
    }
}

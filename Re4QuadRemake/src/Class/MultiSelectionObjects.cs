using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.MyProperty;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>Value of the row that opens the multi select editor.</summary>
    public class MultiSelectObjInfoToProperty
    {
        public string Text { get; }
        public List<Object3D> Nodes { get; }
        public UpdateMethods UpdateMethods { get; }

        public MultiSelectObjInfoToProperty(string text, List<Object3D> nodes, UpdateMethods updateMethods)
        {
            Text = text;
            Nodes = nodes;
            UpdateMethods = updateMethods;
        }

        public override string ToString() { return Text; }
    }

    public enum MultiSelectMode { Set, Add, Sequence }

    /// <summary>A property on one of the selected objects.</summary>
    public sealed class MultiSelectTarget
    {
        public Object3D Node;
        public object Owner;
        public PropertyDescriptor Property;

        public SimpleTypeDescriptorContext Context { get { return new SimpleTypeDescriptorContext(Owner, Property); } }
        public object Value { get { return Property.GetValue(Owner); } }

        /// <summary>The value written the same way as in the PropertyGrid.</summary>
        public string Display(object value)
        {
            if (value == null) return "";
            try { return Property.Converter.ConvertToString(Context, CultureInfo.CurrentCulture, value); }
            catch (Exception) { return value.ToString(); }
        }
    }

    /// <summary>A property that can be edited on several objects at once, with every object that has it.</summary>
    public sealed class MultiSelectField
    {
        public string Name, DisplayName, Description, Category;
        public Type Type;
        public int ByteCount;
        public readonly List<MultiSelectTarget> Targets = new List<MultiSelectTarget>();

        /// <summary>Texts of the drop-down list of the property, null when it has none.</summary>
        public string[] Choices;

        public bool IsColor { get { return Type == typeof(Color) || (Type == typeof(byte[]) && ByteCount == 3 && isColorEditor); } }
        public bool IsNumber { get { return MultiSelectValues.IsInteger(Type) || Type == typeof(float); } }
        /// <summary>The property table shows this number in hexadecimal.</summary>
        public bool ShownAsHex;
        internal bool isColorEditor;

        public override string ToString() { return DisplayName; }
    }

    /// <summary>All selected objects of one list of the tree (ESL, EMI, EAR, ...).</summary>
    public sealed class MultiSelectGroup
    {
        public string Title;
        public GroupType Type;
        public List<Object3D> Nodes;

        /// <summary>
        /// Rows that make no sense for several objects: the whole line would turn them all into the same object, and the
        /// others only choose what the table shows or connect one object to another.
        /// </summary>
        private static readonly HashSet<string> Excluded = new HashSet<string>
        {
            "Line", "LinkLine", "FloatType", "CAM_SelectedKeyframe", "CAM_SwapKeyframe", "ZN_SelectedPoint", "RTP_ConnectTo", "RTP_DisconnectFrom",
            "CAM_KeyframeCount", // rebuilds the tree nodes, the selection would point to old ones
        };

        // the setters refresh the tree / view themselves: with many objects this is done once at the end instead
        private static readonly UpdateMethods Quiet = new UpdateMethods
        {
            UpdateGL = () => { }, UpdatePropertyGrid = () => { }, UpdateTreeViewObjs = () => { },
            UpdateMoveObjSelection = () => { }, UpdateOrbitCamera = () => { },
        };

        /// <summary>
        /// The selected objects by list, in selection order. An "Extras" node is another view of an ITA / AEV object, so it
        /// counts as that object.
        /// </summary>
        public static List<MultiSelectGroup> FromNodes(IEnumerable<Object3D> nodes)
        {
            var groups = new List<MultiSelectGroup>();
            var seen = new HashSet<string>();
            foreach (Object3D selected in nodes)
            {
                Object3D node = ResolveExtra(selected);
                if (node == null || node.Parent == null || !seen.Add(node.Group + ":" + node.ObjLineRef)) continue;
                MultiSelectGroup group = groups.Find(g => g.Type == node.Group);
                if (group == null)
                {
                    if (PropertyFactory.Create(node, Quiet) == null) continue;
                    group = new MultiSelectGroup { Type = node.Group, Title = node.Parent.Text, Nodes = new List<Object3D>() };
                    groups.Add(group);
                }
                group.Nodes.Add(node);
            }
            return groups;
        }

        private static Object3D ResolveExtra(Object3D node)
        {
            if (node.Group != GroupType.EXTRAS) return node;
            var link = DataBase.Extras.AssociationList[node.ObjLineRef];
            TreeNodeGroup list = link.FileFormat == SpecialFileFormat.AEV ? (TreeNodeGroup)DataBase.NodeAEV
                : link.FileFormat == SpecialFileFormat.ITA ? DataBase.NodeITA : null;
            return list == null ? null : list.Nodes.Cast<System.Windows.Forms.TreeNode>().OfType<Object3D>().FirstOrDefault(n => n.ObjLineRef == link.LineID);
        }

        /// <summary>
        /// Reads the editable properties again. The rows of an object depend on its values (AEV type, FSE type, ...), so this
        /// is also needed after a change. Objects of different types list the properties of all of them.
        /// </summary>
        public List<MultiSelectField> ReadFields()
        {
            var fields = new List<MultiSelectField>();
            var byKey = new Dictionary<string, MultiSelectField>();
            foreach (Object3D node in Nodes)
            {
                object owner = PropertyFactory.Create(node, Quiet);
                if (owner == null) continue;
                foreach (PropertyDescriptor pd in TypeDescriptor.GetProperties(owner, new Attribute[] { BrowsableAttribute.Yes }))
                {
                    if (!pd.IsBrowsable || pd.IsReadOnly || Excluded.Contains(pd.Name)) continue;
                    var info = owner.GetType().GetProperty(pd.Name);
                    if (info == null || info.GetSetMethod() == null || !MultiSelectValues.Supported(pd)) continue;

                    int bytes = pd.PropertyType == typeof(byte[]) ? ((byte[])pd.GetValue(owner) ?? new byte[0]).Length : 0;
                    if (pd.PropertyType == typeof(byte[]) && bytes == 0) continue;

                    // same name with another label = the same bytes with another meaning (AEV types)
                    string key = pd.Name + "|" + pd.DisplayName + "|" + bytes;
                    MultiSelectField field;
                    var target = new MultiSelectTarget { Node = node, Owner = owner, Property = pd };
                    if (!byKey.TryGetValue(key, out field))
                    {
                        field = new MultiSelectField
                        {
                            Name = pd.Name, DisplayName = pd.DisplayName, Description = pd.Description,
                            Category = (pd.Category ?? "").Trim(), Type = pd.PropertyType, ByteCount = bytes,
                            isColorEditor = pd.GetEditor(typeof(System.Drawing.Design.UITypeEditor)) is SelectColorUITypeEditor,
                        };
                        field.ShownAsHex = MultiSelectValues.IsInteger(field.Type) && MultiSelectValues.IsShownAsHex(target);
                        field.Choices = MultiSelectValues.ChoicesOf(target);
                        if (field.Choices == null && !field.IsNumber && pd.Converter is GridComboBox) continue; // list not loaded
                        byKey[key] = field;
                        fields.Add(field);
                    }
                    field.Targets.Add(target);
                }
            }
            // properties that only later objects have were found last: put them next to their category
            var categories = fields.Select(f => f.Category).Distinct().ToList();
            return fields.OrderBy(f => categories.IndexOf(f.Category)).ToList();
        }
    }

    /// <summary>Reading, checking and combining the values typed in the multi select editor.</summary>
    public static class MultiSelectValues
    {
        private static readonly Type[] Integers = { typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint) };

        public static bool IsInteger(Type type) { return Integers.Contains(type); }

        public static bool Supported(PropertyDescriptor pd)
        {
            Type t = pd.PropertyType;
            return IsInteger(t) || t == typeof(float) || t == typeof(byte[]) || t == typeof(string) || t == typeof(Color)
                || t == typeof(bool) || t.IsEnum || pd.Converter is GridComboBox;
        }

        public static string[] ChoicesOf(MultiSelectTarget target)
        {
            TypeConverter converter = target.Property.Converter;
            if (target.Property.PropertyType == typeof(Color)) return null;
            try
            {
                if (converter == null || !converter.GetStandardValuesSupported(target.Context)) return null;
                var texts = new List<string>();
                foreach (object value in converter.GetStandardValues(target.Context)) texts.Add(value as string ?? target.Display(value));
                texts = texts.Distinct().ToList();
                return texts.Count == 0 ? null : texts.ToArray();
            }
            catch (Exception) { return null; }
        }

        /// <summary>target: the one the list was read from, the lists of ESL equipment differ per enemy.</summary>
        public static object FromChoice(MultiSelectTarget target, string text)
        {
            return target.Property.Converter.ConvertFrom(target.Context, CultureInfo.CurrentCulture, text);
        }

        /// <summary>The converters are what decides how a number is shown, so ask with a value that differs in both.</summary>
        internal static bool IsShownAsHex(MultiSelectTarget target)
        {
            string text = target.Display(Convert.ChangeType(100, target.Property.PropertyType));
            return Regex.IsMatch(text ?? "", "^(0x)?0*64$", RegexOptions.IgnoreCase);
        }

        public static decimal Min(Type t)
        {
            return t == typeof(sbyte) ? sbyte.MinValue : t == typeof(short) ? short.MinValue : t == typeof(int) ? int.MinValue : 0m;
        }

        public static decimal Max(Type t)
        {
            // the casts are needed: C# 7.3 has no common type for the values
            return t == typeof(byte) ? (decimal)byte.MaxValue : t == typeof(sbyte) ? (decimal)sbyte.MaxValue : t == typeof(short) ? (decimal)short.MaxValue
                : t == typeof(ushort) ? (decimal)ushort.MaxValue : t == typeof(int) ? (decimal)int.MaxValue : (decimal)uint.MaxValue;
        }

        /// <summary>
        /// Reads an integer. asBits: the hexadecimal digits are the bytes of the value (FF in a signed byte is -1), as in the
        /// property table; otherwise they are a plain amount that may have a minus sign.
        /// </summary>
        public static bool TryParseInteger(string text, bool hex, Type type, bool asBits, out decimal value)
        {
            value = 0;
            text = (text ?? "").Trim();
            bool negative = text.StartsWith("-");
            if (negative) text = text.Substring(1).Trim();
            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) { hex = true; text = text.Substring(2); }
            if (hex)
            {
                ulong bits;
                if (!ulong.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out bits)) return false;
                value = bits;
                decimal range = Max(type) - Min(type) + 1;
                if (asBits && !negative && value > Max(type) && value < range) value -= range;
            }
            else if (!decimal.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value)) return false;
            if (negative) value = -value;
            return true;
        }

        public static bool TryParseFloat(string text, out double value)
        {
            text = (text ?? "").Trim().Replace(',', '.');
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                && !double.IsNaN(value) && Math.Abs(value) <= Consts.MyFloatMax;
        }

        public static bool TryParseBytes(string text, int count, out byte[] value)
        {
            value = null;
            text = Regex.Replace(text ?? "", "[\\s\\-]", "");
            if (text.Length != count * 2 || !Regex.IsMatch(text, "^[0-9A-Fa-f]*$")) return false;
            value = new byte[count];
            for (int i = 0; i < count; i++) value[i] = Convert.ToByte(text.Substring(i * 2, 2), 16);
            return true;
        }

        /// <summary>Null when the result does not fit in the type.</summary>
        public static object ToInteger(decimal value, Type type)
        {
            if (value < Min(type) || value > Max(type)) return null;
            return Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
        }

        public static object ToFloat(double value)
        {
            return Math.Abs(value) <= Consts.MyFloatMax ? (object)(float)value : null;
        }

        public static bool Same(object a, object b)
        {
            byte[] x = a as byte[], y = b as byte[];
            if (x != null && y != null) return x.SequenceEqual(y);
            if (a is Color && b is Color) return ((Color)a).ToArgb() == ((Color)b).ToArgb();
            if (a is string && b is string) return ((string)a).TrimEnd() == ((string)b).TrimEnd(); // fixed length texts are padded
            return Equals(a, b);
        }
    }
}

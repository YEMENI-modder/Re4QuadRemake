using System;
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

// A TypeConverter (not a UITypeEditor) exposing DataList via GetStandardValues, so dropdown
// properties built on this class use PropertyGrid's own built-in dropdown UI - same approach as
// CAM_TypeConverters.cs.
//
// The abstract contract (RetrieveDataList/GetDataObjectSelected/onStart) matches every existing
// subclass under ForGridComboBox/ (EnemyIDGridComboBox, ItemIDGridComboBox, AVLKeyIdGridComboBox,
// etc.), so none of them need any changes - only this base class differs. Every property that
// references a subclass must use [TypeConverter(typeof(XGridComboBox))], not
// [Editor(typeof(XGridComboBox), typeof(UITypeEditor))] - TypeConverter and UITypeEditor are
// different ComponentModel mechanisms, and PropertyGrid only picks up GetStandardValues through
// the TypeConverter attribute.
//
// DataList holds the original objects (ByteObjForListBox, UshortObjForListBox, etc. - see
// ObjForListBox.cs), matched by Equals/GetHashCode (which those wrapper classes already implement
// by ID) rather than by index, since GetStandardValues/ConvertFrom/ConvertTo are stateless calls
// PropertyGrid can make in any order.
namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    public abstract class GridComboBox : TypeConverter
    {
        private IList _dataList;
        private int _dataLanguage;

        /// <summary>
        /// Get/Set for DataList - same name/visibility as before so every subclass's
        /// RetrieveDataList (DataList = ...) compiles unchanged.
        /// </summary>
        protected IList DataList
        {
            get { return _dataList; }
            set { _dataList = value; }
        }

        /// <summary>
        /// Called once per TypeConverter instance (PropertyGrid creates one converter instance
        /// per property type and reuses it) - kept for subclasses that override it, though every
        /// current subclass leaves it empty.
        /// </summary>
        protected abstract void onStart();

        /// <summary>
        /// Populates DataList with the objects to offer (an enum's ByteObjForListBox values, an
        /// item lookup table, etc.) - same contract as the old UITypeEditor version.
        /// </summary>
        protected abstract void RetrieveDataList(ITypeDescriptorContext context);

        /// <summary>
        /// Returns the actual value to store on the property for whichever DataList entry was
        /// just matched in ConvertFrom - read it via SelectedDataObject below. Same signature as
        /// the old UITypeEditor version so every existing subclass (which all just
        /// "return SelectedDataObject;") compiles completely unchanged.
        /// </summary>
        protected abstract object GetDataObjectSelected(ITypeDescriptorContext context);

        /// <summary>
        /// The DataList entry ConvertFrom most recently matched the typed-in/picked text against -
        /// what subclasses' GetDataObjectSelected reads, mirroring the old UITypeEditor version's
        /// field of the same name (which mapped a ListBox's SelectedIndex back to the original
        /// object). Safe as instance state here for the same reason it was safe before: PropertyGrid
        /// calls ConvertFrom and then immediately GetDataObjectSelected for one single edit, never
        /// interleaved with another property's edit on the same converter instance.
        /// </summary>
        protected object SelectedDataObject { get; private set; }

        private bool _started;

        private void EnsureStarted()
        {
            if (!_started)
            {
                _started = true;
                onStart();
            }
        }

        /// <summary>True for lists that change while the editor runs (e.g. the ETS objects that are open): rebuilt every time.</summary>
        protected virtual bool RefreshDataListEveryTime { get { return false; } }

        private void EnsureDataList(ITypeDescriptorContext context)
        {
            EnsureStarted();
            if (_dataList == null || RefreshDataListEveryTime || _dataLanguage != Lang.Version)
            {
                _dataLanguage = Lang.Version;
                RetrieveDataList(context);
            }
        }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
        {
            return true;
        }

        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context)
        {
            // Not exclusive: lets CanConvertFrom/ConvertFrom still accept a typed-in value for
            // subclasses whose property also allows manual entry, same as CAM's converters do via
            // AVL_HexDecTypeConverter. Subclasses that want a strict picker-only dropdown aren't
            // affected either way, since none of the current ones expose manual parsing.
            return false;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            EnsureDataList(context);

            if (_dataList == null)
            {
                return new StandardValuesCollection(new object[0]);
            }

            return new StandardValuesCollection(_dataList.Cast<object>().ToArray());
        }

        public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
        {
            if (sourceType == typeof(string))
            {
                return true;
            }
            return base.CanConvertFrom(context, sourceType);
        }

        public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
        {
            if (destinationType == typeof(string))
            {
                return true;
            }
            return base.CanConvertTo(context, destinationType);
        }

        /// <summary>
        /// PropertyGrid calls this both when the user picks a dropdown entry (value is that
        /// entry's own ToString()) and when they type free text (manual entry, if the property
        /// allows it) - either way it arrives here as a string, so the match is by matching
        /// DataList entries' ToString() against it.
        /// </summary>
        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            if (value is string text)
            {
                EnsureDataList(context);

                if (_dataList != null)
                {
                    foreach (object entry in _dataList)
                    {
                        if (entry != null && entry.ToString() == text)
                        {
                            SelectedDataObject = entry;
                            return GetDataObjectSelected(context);
                        }
                    }
                }
            }
            return base.ConvertFrom(context, culture, value);
        }

        /// <summary>
        /// Displays the property's current raw value as whichever DataList entry's underlying
        /// value equals it (matched via each wrapper's own Equals, e.g. ByteObjForListBox.Equals
        /// comparing by ID) - falls back to the base conversion (the raw value's own ToString())
        /// if nothing in DataList matches, so an out-of-range/unknown value still displays
        /// something instead of showing blank.
        /// </summary>
        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            if (destinationType == typeof(string))
            {
                EnsureDataList(context);

                if (_dataList != null && value != null)
                {
                    foreach (object entry in _dataList)
                    {
                        if (ValueMatchesEntry(entry, value))
                        {
                            return entry.ToString();
                        }
                    }
                }
            }
            return base.ConvertTo(context, culture, value, destinationType);
        }

        /// <summary>
        /// Compares the property's raw current value (a byte/ushort/etc, not a wrapper) against
        /// one DataList entry (a ByteObjForListBox/UshortObjForListBox/etc wrapping that same raw
        /// value under its own ID field). Tries direct Equals first (covers the case where the
        /// property itself already stores wrapper objects), then falls back to comparing against
        /// each wrapper's own ID property via reflection, since the wrapper classes don't share a
        /// common interface for it.
        /// </summary>
        private static bool ValueMatchesEntry(object entry, object value)
        {
            if (entry == null) return false;
            if (entry.Equals(value)) return true;

            System.Reflection.PropertyInfo idProp = entry.GetType().GetProperty("ID");
            if (idProp != null)
            {
                object id = idProp.GetValue(entry, null);
                if (id != null && id.Equals(value)) return true;
            }

            return false;
        }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    /// <summary>Property grid of one message of the MDT file: its text in each language that uses the western font.</summary>
    [DefaultProperty(nameof(MDT_English))]
    public class NewAge_MDT_Property : NewFormatPropertyBase
    {
        public override Type GetClassType() { return typeof(NewAge_MDT_Property); }
        protected override Dictionary<ushort, byte[]> Table { get { return null; } }
        protected override GroupType Group { get { return GroupType.MDT; } }

        private static readonly string[] TextProperties =
        {
            nameof(MDT_English), nameof(MDT_French), nameof(MDT_German), nameof(MDT_Italian), nameof(MDT_Spanish)
        };

        public NewAge_MDT_Property(ushort InternalID, UpdateMethods updateMethods) : base()
        {
            Init(InternalID, updateMethods);
            for (int i = 0; i < TextProperties.Length; i++) ChangePropertyIsBrowsable(TextProperties[i], LanguageOf(i + 1) != null);
        }

        protected override void SetFloatType(bool IsHex) { }

        private static File_MDT_Group.Language LanguageOf(int index)
        {
            return DataBase.FileMDT == null ? null : DataBase.FileMDT.Readable.FirstOrDefault(l => l.Index == index);
        }

        private string Text(int index)
        {
            byte[] message = File_MDT_Group.Get(LanguageOf(index), InternalID);
            return message == null ? "" : MdtText.Decode(message);
        }

        private void SetText(int index, string text)
        {
            File_MDT_Group.Language language = LanguageOf(index);
            text = MdtText.FromLines(text ?? "");
            if (language == null || text == Text(index)) return; // the same text keeps its bytes
            string error;
            byte[] message = MdtText.Encode(text, out error);
            if (message == null) { src.MessageBox.Show(error, "MDT", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            File_MDT_Group.Set(language, InternalID, message);
            updateMethods?.UpdateTreeViewObjs();
        }

        [SldCategory("Message"), SldName("Number"), SldDescription("The number that AEV, ITA, AVL and SLD use for this message.")]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(10, 1)]
        public ushort MDT_Number { get => InternalID; }

        [SldCategory("Text"), SldName("English"), SldDescription("Text of the message. Codes: {NewLine} {NewPage} {Pause} {Color:1} {Sleep:30}..., or {0x0300}.")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(21, 2)]
        public string MDT_English { get => Text(1); set => SetText(1, value); }

        [SldCategory("Text"), SldName("French"), SldDescription("Text of the message. Codes: {NewLine} {NewPage} {Pause} {Color:1} {Sleep:30}..., or {0x0300}.")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(22, 2)]
        public string MDT_French { get => Text(2); set => SetText(2, value); }

        [SldCategory("Text"), SldName("German"), SldDescription("Text of the message. Codes: {NewLine} {NewPage} {Pause} {Color:1} {Sleep:30}..., or {0x0300}.")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(23, 2)]
        public string MDT_German { get => Text(3); set => SetText(3, value); }

        [SldCategory("Text"), SldName("Italian"), SldDescription("Text of the message. Codes: {NewLine} {NewPage} {Pause} {Color:1} {Sleep:30}..., or {0x0300}.")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(24, 2)]
        public string MDT_Italian { get => Text(4); set => SetText(4, value); }

        [SldCategory("Text"), SldName("Spanish"), SldDescription("Text of the message. Codes: {NewLine} {NewPage} {Pause} {Color:1} {Sleep:30}..., or {0x0300}.")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(25, 2)]
        public string MDT_Spanish { get => Text(5); set => SetText(5, value); }
    }
}

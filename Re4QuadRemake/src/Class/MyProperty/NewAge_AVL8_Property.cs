using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Design;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    /// <summary>Property grid of an AVL V8 entry (hidden feature). The entry is re-parsed / re-serialized on every access.</summary>
    [DefaultProperty(nameof(InternalLineID))]
    public class NewAge_AVL8_Property : GenericProperty, IInternalID
    {
        public override Type GetClassType() { return typeof(NewAge_AVL8_Property); }

        private ushort InternalID = ushort.MaxValue;
        private UpdateMethods updateMethods = null;

        public ushort GetInternalID() { return InternalID; }
        public GroupType GetGroupType() { return GroupType.AVL; }

        public NewAge_AVL8_Property(ushort InternalID, UpdateMethods updateMethods) : base()
        {
            this.InternalID = InternalID;
            this.updateMethods = updateMethods;
            SetThis(this);
            ChangePropertyName(nameof(Line), "Line (hex, variable length)");
        }

        private AvlLockRecord Rec { get { return DataBase.FileAVL != null && InternalID < DataBase.FileAVL.Locks.Count ? DataBase.FileAVL.Locks[InternalID] : null; } }
        private AvlV8.Entry E { get { AvlLockRecord r = Rec; return r == null ? new AvlV8.Entry() : AvlV8.Parse(r.Raw); } }
        private void Save(AvlV8.Entry e)
        {
            AvlLockRecord r = Rec;
            if (r == null) return;
            r.V8 = true;
            r.Raw = e.ToBytes();
            updateMethods.UpdateTreeViewObjs();
        }

        private static ByteObjForListBox Pick(Dictionary<byte, ByteObjForListBox> list, byte v) { return SldByteGridComboBox.Get(list, v); }

        [SldCategory("Line"), SldName("Internal Line ID"), SldDescription("Index of this lock in the file")]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1, 0)]
        public string InternalLineID { get => GetInternalID().ToString(); }

        [SldCategory("Line"), SldName("Line (hex, variable length)"), SldDescription("The whole entry as bytes (comment, AEV, keys, messages, lists). Length changes with keys and AEV list.")]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(8, 2)]
        public byte[] Line
        {
            get { AvlLockRecord r = Rec; return r == null ? new byte[0] : r.Raw; }
            set { if (value != null && value.Length >= 9) { Save(AvlV8.Parse(value)); updateMethods.UpdatePropertyGrid(); } }
        }

        [SldCategory("AVL V8"), SldName("Comment"), SldDescription("6 characters, ignored by the game")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x100, 3)]
        public string Comment
        {
            get => E.Comment;
            set { var e = E; e.Comment = value ?? ""; Save(e); }
        }

        [SldCategory("AVL V8"), SldName("Number Of AEV"), SldDescription("AEV index of the door")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x110, 3)]
        public byte AevNumber
        {
            get => E.Aev;
            set { var e = E; e.Aev = value; Save(e); updateMethods.UpdateGL(); }
        }

        [SldCategory("AVL V8"), SldName("Lock Mode"), SldDescription("00 ordered, 01 all keys any order, 02 one key is enough")]
        [TypeConverter(typeof(AvlLockModeGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x120, 3)]
        public ByteObjForListBox LockMode
        {
            get => Pick(AvlLockModeGridComboBox.Items, E.LockMode);
            set { if (value == null) return; var e = E; e.LockMode = value.ID; Save(e); }
        }

        [SldCategory("Keys"), SldName("Keys (ID, UsageMode, UsageMsg, UsageCount) x N"), SldDescription("4 bytes per key, up to 16 keys. Key ID | Usage Count Mode (00/01) | Usage message (FF = Lock Message) | Usage Count (extra uses)")]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x200, 4)]
        public byte[] Keys
        {
            get { var e = E; var b = new List<byte>(); foreach (var k in e.Keys) { b.Add(k.Id); b.Add(k.UsageMode); b.Add(k.UsageMsg); b.Add(k.UsageCount); } return b.ToArray(); }
            set
            {
                if (value == null) return;
                var e = E; e.Keys.Clear();
                for (int i = 0; i + 3 < value.Length && e.Keys.Count < AvlV8.MaxKeys; i += 4)
                    e.Keys.Add(new AvlV8.Key { Id = value[i], UsageMode = value[i + 1], UsageMsg = value[i + 2], UsageCount = value[i + 3] });
                Save(e); updateMethods.UpdatePropertyGrid();
            }
        }

        [SldCategory("Lock"), SldName("Lock Message"), SldDescription("FFFF = none")]
        [TypeConverter(typeof(MdtMessageConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x300, 5)]
        public ushort LockMessage { get => E.LockMsg; set { var e = E; e.LockMsg = value; Save(e); } }

        [SldCategory("Lock"), SldName("Lock Sound"), SldDescription("FFFF = none")]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x310, 5)]
        public ushort LockSound { get => E.LockSnd; set { var e = E; e.LockSnd = value; Save(e); } }

        [SldCategory("Lock"), SldName("Lock Camera"), SldDescription("FF = none")]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x320, 5)]
        public byte LockCamera { get => E.LockCam; set { var e = E; e.LockCam = value; Save(e); } }

        [SldCategory("Unlock"), SldName("Unlock Message"), SldDescription("FFFF = none")]
        [TypeConverter(typeof(MdtMessageConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x400, 6)]
        public ushort UnlockMessage { get => E.UnlockMsg; set { var e = E; e.UnlockMsg = value; Save(e); } }

        [SldCategory("Unlock"), SldName("Unlock Sound"), SldDescription("FFFF = none")]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x410, 6)]
        public ushort UnlockSound { get => E.UnlockSnd; set { var e = E; e.UnlockSnd = value; Save(e); } }

        [SldCategory("Unlock"), SldName("Unlock Camera"), SldDescription("FF = none")]
        [TypeConverter(typeof(HexNumberTypeConverter))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x420, 6)]
        public byte UnlockCamera { get => E.UnlockCam; set { var e = E; e.UnlockCam = value; Save(e); } }

        [SldCategory("Unlock"), SldName("Unlock Mode"), SldDescription("How the door asks for the key")]
        [TypeConverter(typeof(AvlUnlockModeGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x430, 6)]
        public ByteObjForListBox UnlockMode
        {
            get => Pick(AvlUnlockModeGridComboBox.Items, E.UnlockMode);
            set { if (value == null) return; var e = E; e.UnlockMode = value.ID; Save(e); }
        }

        [SldCategory("Unlock"), SldName("Key Policy"), SldDescription("00 consume the key, 01 keep it (use 01 for multi-key doors)")]
        [TypeConverter(typeof(AvlKeyPolicyGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x440, 6)]
        public ByteObjForListBox KeyPolicy
        {
            get => Pick(AvlKeyPolicyGridComboBox.Items, E.KeyPolicy);
            set { if (value == null) return; var e = E; e.KeyPolicy = value.ID; Save(e); }
        }

        [SldCategory("Unlock"), SldName("Sound Repeat"), SldDescription("What happens when the lock sound is played again")]
        [TypeConverter(typeof(AvlSoundRepeatGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x450, 6)]
        public ByteObjForListBox SoundRepeat
        {
            get => Pick(AvlSoundRepeatGridComboBox.Items, E.SoundRepeat);
            set { if (value == null) return; var e = E; e.SoundRepeat = value.ID; Save(e); }
        }

        [SldCategory("Unlock"), SldName("Sound Source"), SldDescription("Which sound bank the sound IDs come from")]
        [TypeConverter(typeof(AvlSoundSourceGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x460, 6)]
        public ByteObjForListBox SoundSource
        {
            get => Pick(AvlSoundSourceGridComboBox.Items, E.SoundSource);
            set { if (value == null) return; var e = E; e.SoundSource = value.ID; Save(e); }
        }

        [SldCategory("Unlock"), SldName("Save Unlocked"), SldDescription("Where the unlocked state is kept")]
        [TypeConverter(typeof(AvlSaveUnlockedGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x470, 6)]
        public ByteObjForListBox SaveUnlocked
        {
            get => Pick(AvlSaveUnlockedGridComboBox.Items, E.SaveUnlocked);
            set { if (value == null) return; var e = E; e.SaveUnlocked = value.ID; Save(e); }
        }

        [SldCategory("AEV lists"), SldName("AEV Success list"), SldDescription("One byte per AEV (up to 255), activated on success. Success and Failure always have the same count: the other list is padded (last value repeated) or cut to match.")]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x500, 7)]
        public byte[] AevSuccess
        {
            get => E.Success.ToArray();
            set { SetList(value, true); }
        }

        [SldCategory("AEV lists"), SldName("AEV Failure list"), SldDescription("One byte per AEV (up to 255), activated when the key is missing. Same count as the Success list.")]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x510, 7)]
        public byte[] AevFailure
        {
            get => E.Failure.ToArray();
            set { SetList(value, false); }
        }

        private void SetList(byte[] value, bool success)
        {
            if (value == null) return;
            var e = E;
            List<byte> main = value.Take(AvlV8.MaxAev).ToList();
            List<byte> other = success ? e.Failure : e.Success;
            while (other.Count > main.Count) other.RemoveAt(other.Count - 1);
            while (other.Count < main.Count) other.Add(other.Count > 0 ? other[other.Count - 1] : (byte)0);
            if (success) e.Success = main; else e.Failure = main;
            Save(e);
            updateMethods.UpdatePropertyGrid();
        }
    }
}

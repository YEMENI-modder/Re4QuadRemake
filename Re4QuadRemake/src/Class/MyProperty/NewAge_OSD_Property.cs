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
    /// <summary>Property grid of an OSD (Discard Items) block. Item / Success / Fail slots beyond the current counts are hidden.</summary>
    [DefaultProperty(nameof(InternalLineID))]
    public class NewAge_OSD_Property : GenericProperty, IInternalID
    {
        public override Type GetClassType() { return typeof(NewAge_OSD_Property); }

        private ushort InternalID = ushort.MaxValue;
        private UpdateMethods updateMethods = null;

        public ushort GetInternalID() { return InternalID; }
        public GroupType GetGroupType() { return GroupType.OSD; }

        public NewAge_OSD_Property(ushort InternalID, UpdateMethods updateMethods) : base()
        {
            this.InternalID = InternalID;
            this.updateMethods = updateMethods;
            SetThis(this);
            ApplyVisibility();
        }

        private OsdEntry E { get { var f = DataBase.FileOSD; return f != null && f.Lines.ContainsKey(InternalID) ? f.Lines[InternalID] : new OsdEntry(); } }

        private void Changed() { updateMethods.UpdateTreeViewObjs(); }

        private void ApplyVisibility()
        {
            OsdEntry e = E;
            bool trade = e.Kind == OsdEntry.KindTrade;
            var t0 = e.Trades.Count > 0 ? e.Trades[0] : null;
            ChangePropertyIsBrowsable("NumberOfItems", !trade);
            ChangePropertyIsBrowsable("TradeCount", trade);
            ChangePropertyIsBrowsable("NumberOfRequired", trade);
            ChangePropertyIsBrowsable("NumberOfGiven", trade);
            for (int i = 0; i < OsdEntry.MaxItems; i++)
            {
                bool show = !trade && i < e.Items.Count;
                ChangePropertyIsBrowsable("Item" + (i + 1) + "_ID", show);
                ChangePropertyIsBrowsable("Item" + (i + 1) + "_Qty", show);
                ChangePropertyIsBrowsable("Req" + (i + 1) + "_ID", trade && t0 != null && i < t0.Required.Count);
                ChangePropertyIsBrowsable("Req" + (i + 1) + "_Qty", trade && t0 != null && i < t0.Required.Count);
                ChangePropertyIsBrowsable("Give" + (i + 1) + "_ID", trade && t0 != null && i < t0.Give.Count);
                ChangePropertyIsBrowsable("Give" + (i + 1) + "_Qty", trade && t0 != null && i < t0.Give.Count);
            }
            for (int i = 0; i < OsdEntry.MaxSf; i++)
            {
                bool show = i < e.Success.Count;
                ChangePropertyIsBrowsable("Success" + (i + 1), show);
                ChangePropertyIsBrowsable("Fail" + (i + 1), show);
            }
        }

        private OsdEntry.Trade T0 { get { var e = E; return e.Trades.Count > 0 ? e.Trades[0] : null; } }

        private UshortObjForListBox TradeBox(List<OsdEntry.TradeItem> list, int i)
        {
            ushort v = i < list.Count ? list[i].Id : (ushort)0;
            if (ListBoxProperty.ItemsList.ContainsKey(v)) return ListBoxProperty.ItemsList[v];
            return new UshortObjForListBox(v, v.ToString("X4") + ": (unknown item)");
        }

        private static void ResizeTradeList(List<OsdEntry.TradeItem> list, int n)
        {
            n = Math.Min(n, OsdEntry.MaxItems);
            while (list.Count > n) list.RemoveAt(list.Count - 1);
            while (list.Count < n) list.Add(new OsdEntry.TradeItem());
        }

        private void SetTradeId(List<OsdEntry.TradeItem> list, int i, ushort id) { if (i < list.Count) { list[i].Id = (byte)id; } }

        private static ByteObjForListBox Pick(Dictionary<byte, ByteObjForListBox> list, byte v) { return SldByteGridComboBox.Get(list, v); }

        private UshortObjForListBox ItemBox(int i)
        {
            var items = E.Items;
            ushort v = i < items.Count ? items[i] : (ushort)0;
            if (ListBoxProperty.ItemsList.ContainsKey(v)) return ListBoxProperty.ItemsList[v];
            return new UshortObjForListBox(v, v.ToString("X4") + ": (unknown item)");
        }

        private void SetItem(int i, ushort id) { var e = E; if (i < e.Items.Count) { e.Items[i] = id; Changed(); } }
        private void SetQty(int i, ushort q) { var e = E; if (i < e.Quantities.Count) { e.Quantities[i] = q; } }
        private void SetSuccess(int i, byte v) { var e = E; if (i < e.Success.Count) { e.Success[i] = v; } }
        private void SetFail(int i, byte v) { var e = E; if (i < e.Fail.Count) { e.Fail[i] = v; } }

        [SldCategory("Line"), SldName("Internal Line ID"), SldDescription("Index of this block in the file")]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1, 0)]
        public string InternalLineID { get => GetInternalID().ToString(); }

        [SldCategory("OSD"), SldName("OSD Operation"), SldDescription("Block header: FALSE = 00 00 00 00, Disc = takes items; Give and Trade (hidden OSD V2 / V3 features) give items / take then give")]
        [TypeConverter(typeof(OsdOperationGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x100, 1)]
        public ByteObjForListBox OsdOperation
        {
            get => Pick(OsdOperationGridComboBox.Items, E.Kind);
            set
            {
                if (value == null) return;
                byte k = value.ID;
                if (!SldPreview.Unlocked && k > 1) k = 1;
                var e = E;
                if (k == OsdEntry.KindTrade && e.Trades.Count == 0) { e.Trades.Add(new OsdEntry.Trade()); }
                e.Kind = k;
                ApplyVisibility(); Changed(); updateMethods.UpdatePropertyGrid();
            }
        }

        [SldCategory("OSD"), SldName("AEV Index"), SldDescription("AEV that triggers the discard")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x110, 1)]
        public byte AevIndex
        {
            get => E.Aev;
            set { E.Aev = value; Changed(); }
        }

        [SldCategory("Items"), SldName("Number of Items"), SldDescription("0 to 16 (decimal)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x200, 2)]
        public byte NumberOfItems
        {
            get => (byte)E.Items.Count;
            set
            {
                var e = E; int n = Math.Min((int)value, OsdEntry.MaxItems);
                while (e.Items.Count > n) { e.Items.RemoveAt(e.Items.Count - 1); }
                while (e.Items.Count < n) { e.Items.Add(0); }
                e.Normalize();
                ApplyVisibility(); Changed(); updateMethods.UpdatePropertyGrid();
            }
        }

        [SldCategory("Success / Fail"), SldName("Number of Success/Fail AEVs"), SldDescription("0 to 16 (decimal); Success and Fail always have the same count")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x400, 3)]
        public byte NumberOfSuccessFail
        {
            get => (byte)E.Success.Count;
            set
            {
                var e = E; int n = Math.Min((int)value, OsdEntry.MaxSf);
                while (e.Success.Count > n) { e.Success.RemoveAt(e.Success.Count - 1); }
                while (e.Fail.Count > n) { e.Fail.RemoveAt(e.Fail.Count - 1); }
                while (e.Success.Count < n) { e.Success.Add(0xFF); }
                while (e.Fail.Count < n) { e.Fail.Add(0xFF); }
                ApplyVisibility(); Changed(); updateMethods.UpdatePropertyGrid();
            }
        }

        [SldCategory("Items"), SldName("Item 1 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(528, 2)]
        public UshortObjForListBox Item1_ID
        {
            get => ItemBox(0);
            set { if (value != null) SetItem(0, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 1 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(529, 2)]
        public ushort Item1_Qty
        {
            get => 0 < E.Quantities.Count ? E.Quantities[0] : (ushort)0;
            set { SetQty(0, value); }
        }

        [SldCategory("Items"), SldName("Item 2 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(530, 2)]
        public UshortObjForListBox Item2_ID
        {
            get => ItemBox(1);
            set { if (value != null) SetItem(1, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 2 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(531, 2)]
        public ushort Item2_Qty
        {
            get => 1 < E.Quantities.Count ? E.Quantities[1] : (ushort)0;
            set { SetQty(1, value); }
        }

        [SldCategory("Items"), SldName("Item 3 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(532, 2)]
        public UshortObjForListBox Item3_ID
        {
            get => ItemBox(2);
            set { if (value != null) SetItem(2, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 3 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(533, 2)]
        public ushort Item3_Qty
        {
            get => 2 < E.Quantities.Count ? E.Quantities[2] : (ushort)0;
            set { SetQty(2, value); }
        }

        [SldCategory("Items"), SldName("Item 4 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(534, 2)]
        public UshortObjForListBox Item4_ID
        {
            get => ItemBox(3);
            set { if (value != null) SetItem(3, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 4 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(535, 2)]
        public ushort Item4_Qty
        {
            get => 3 < E.Quantities.Count ? E.Quantities[3] : (ushort)0;
            set { SetQty(3, value); }
        }

        [SldCategory("Items"), SldName("Item 5 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(536, 2)]
        public UshortObjForListBox Item5_ID
        {
            get => ItemBox(4);
            set { if (value != null) SetItem(4, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 5 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(537, 2)]
        public ushort Item5_Qty
        {
            get => 4 < E.Quantities.Count ? E.Quantities[4] : (ushort)0;
            set { SetQty(4, value); }
        }

        [SldCategory("Items"), SldName("Item 6 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(538, 2)]
        public UshortObjForListBox Item6_ID
        {
            get => ItemBox(5);
            set { if (value != null) SetItem(5, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 6 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(539, 2)]
        public ushort Item6_Qty
        {
            get => 5 < E.Quantities.Count ? E.Quantities[5] : (ushort)0;
            set { SetQty(5, value); }
        }

        [SldCategory("Items"), SldName("Item 7 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(540, 2)]
        public UshortObjForListBox Item7_ID
        {
            get => ItemBox(6);
            set { if (value != null) SetItem(6, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 7 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(541, 2)]
        public ushort Item7_Qty
        {
            get => 6 < E.Quantities.Count ? E.Quantities[6] : (ushort)0;
            set { SetQty(6, value); }
        }

        [SldCategory("Items"), SldName("Item 8 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(542, 2)]
        public UshortObjForListBox Item8_ID
        {
            get => ItemBox(7);
            set { if (value != null) SetItem(7, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 8 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(543, 2)]
        public ushort Item8_Qty
        {
            get => 7 < E.Quantities.Count ? E.Quantities[7] : (ushort)0;
            set { SetQty(7, value); }
        }

        [SldCategory("Items"), SldName("Item 9 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(544, 2)]
        public UshortObjForListBox Item9_ID
        {
            get => ItemBox(8);
            set { if (value != null) SetItem(8, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 9 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(545, 2)]
        public ushort Item9_Qty
        {
            get => 8 < E.Quantities.Count ? E.Quantities[8] : (ushort)0;
            set { SetQty(8, value); }
        }

        [SldCategory("Items"), SldName("Item 10 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(546, 2)]
        public UshortObjForListBox Item10_ID
        {
            get => ItemBox(9);
            set { if (value != null) SetItem(9, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 10 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(547, 2)]
        public ushort Item10_Qty
        {
            get => 9 < E.Quantities.Count ? E.Quantities[9] : (ushort)0;
            set { SetQty(9, value); }
        }

        [SldCategory("Items"), SldName("Item 11 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(548, 2)]
        public UshortObjForListBox Item11_ID
        {
            get => ItemBox(10);
            set { if (value != null) SetItem(10, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 11 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(549, 2)]
        public ushort Item11_Qty
        {
            get => 10 < E.Quantities.Count ? E.Quantities[10] : (ushort)0;
            set { SetQty(10, value); }
        }

        [SldCategory("Items"), SldName("Item 12 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(550, 2)]
        public UshortObjForListBox Item12_ID
        {
            get => ItemBox(11);
            set { if (value != null) SetItem(11, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 12 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(551, 2)]
        public ushort Item12_Qty
        {
            get => 11 < E.Quantities.Count ? E.Quantities[11] : (ushort)0;
            set { SetQty(11, value); }
        }

        [SldCategory("Items"), SldName("Item 13 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(552, 2)]
        public UshortObjForListBox Item13_ID
        {
            get => ItemBox(12);
            set { if (value != null) SetItem(12, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 13 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(553, 2)]
        public ushort Item13_Qty
        {
            get => 12 < E.Quantities.Count ? E.Quantities[12] : (ushort)0;
            set { SetQty(12, value); }
        }

        [SldCategory("Items"), SldName("Item 14 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(554, 2)]
        public UshortObjForListBox Item14_ID
        {
            get => ItemBox(13);
            set { if (value != null) SetItem(13, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 14 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(555, 2)]
        public ushort Item14_Qty
        {
            get => 13 < E.Quantities.Count ? E.Quantities[13] : (ushort)0;
            set { SetQty(13, value); }
        }

        [SldCategory("Items"), SldName("Item 15 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(556, 2)]
        public UshortObjForListBox Item15_ID
        {
            get => ItemBox(14);
            set { if (value != null) SetItem(14, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 15 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(557, 2)]
        public ushort Item15_Qty
        {
            get => 14 < E.Quantities.Count ? E.Quantities[14] : (ushort)0;
            set { SetQty(14, value); }
        }

        [SldCategory("Items"), SldName("Item 16 ID"), SldDescription("Item to discard")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(558, 2)]
        public UshortObjForListBox Item16_ID
        {
            get => ItemBox(15);
            set { if (value != null) SetItem(15, value.ID); }
        }

        [SldCategory("Items"), SldName("Item 16 Quantity"), SldDescription("Quantity to discard (decimal, 65535 = all)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(559, 2)]
        public ushort Item16_Qty
        {
            get => 15 < E.Quantities.Count ? E.Quantities[15] : (ushort)0;
            set { SetQty(15, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 1"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1040, 3)]
        public byte Success1
        {
            get => 0 < E.Success.Count ? E.Success[0] : (byte)0xFF;
            set { SetSuccess(0, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 1"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1041, 3)]
        public byte Fail1
        {
            get => 0 < E.Fail.Count ? E.Fail[0] : (byte)0xFF;
            set { SetFail(0, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 2"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1042, 3)]
        public byte Success2
        {
            get => 1 < E.Success.Count ? E.Success[1] : (byte)0xFF;
            set { SetSuccess(1, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 2"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1043, 3)]
        public byte Fail2
        {
            get => 1 < E.Fail.Count ? E.Fail[1] : (byte)0xFF;
            set { SetFail(1, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 3"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1044, 3)]
        public byte Success3
        {
            get => 2 < E.Success.Count ? E.Success[2] : (byte)0xFF;
            set { SetSuccess(2, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 3"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1045, 3)]
        public byte Fail3
        {
            get => 2 < E.Fail.Count ? E.Fail[2] : (byte)0xFF;
            set { SetFail(2, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 4"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1046, 3)]
        public byte Success4
        {
            get => 3 < E.Success.Count ? E.Success[3] : (byte)0xFF;
            set { SetSuccess(3, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 4"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1047, 3)]
        public byte Fail4
        {
            get => 3 < E.Fail.Count ? E.Fail[3] : (byte)0xFF;
            set { SetFail(3, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 5"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1048, 3)]
        public byte Success5
        {
            get => 4 < E.Success.Count ? E.Success[4] : (byte)0xFF;
            set { SetSuccess(4, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 5"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1049, 3)]
        public byte Fail5
        {
            get => 4 < E.Fail.Count ? E.Fail[4] : (byte)0xFF;
            set { SetFail(4, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 6"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1050, 3)]
        public byte Success6
        {
            get => 5 < E.Success.Count ? E.Success[5] : (byte)0xFF;
            set { SetSuccess(5, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 6"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1051, 3)]
        public byte Fail6
        {
            get => 5 < E.Fail.Count ? E.Fail[5] : (byte)0xFF;
            set { SetFail(5, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 7"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1052, 3)]
        public byte Success7
        {
            get => 6 < E.Success.Count ? E.Success[6] : (byte)0xFF;
            set { SetSuccess(6, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 7"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1053, 3)]
        public byte Fail7
        {
            get => 6 < E.Fail.Count ? E.Fail[6] : (byte)0xFF;
            set { SetFail(6, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 8"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1054, 3)]
        public byte Success8
        {
            get => 7 < E.Success.Count ? E.Success[7] : (byte)0xFF;
            set { SetSuccess(7, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 8"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1055, 3)]
        public byte Fail8
        {
            get => 7 < E.Fail.Count ? E.Fail[7] : (byte)0xFF;
            set { SetFail(7, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 9"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1056, 3)]
        public byte Success9
        {
            get => 8 < E.Success.Count ? E.Success[8] : (byte)0xFF;
            set { SetSuccess(8, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 9"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1057, 3)]
        public byte Fail9
        {
            get => 8 < E.Fail.Count ? E.Fail[8] : (byte)0xFF;
            set { SetFail(8, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 10"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1058, 3)]
        public byte Success10
        {
            get => 9 < E.Success.Count ? E.Success[9] : (byte)0xFF;
            set { SetSuccess(9, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 10"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1059, 3)]
        public byte Fail10
        {
            get => 9 < E.Fail.Count ? E.Fail[9] : (byte)0xFF;
            set { SetFail(9, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 11"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1060, 3)]
        public byte Success11
        {
            get => 10 < E.Success.Count ? E.Success[10] : (byte)0xFF;
            set { SetSuccess(10, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 11"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1061, 3)]
        public byte Fail11
        {
            get => 10 < E.Fail.Count ? E.Fail[10] : (byte)0xFF;
            set { SetFail(10, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 12"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1062, 3)]
        public byte Success12
        {
            get => 11 < E.Success.Count ? E.Success[11] : (byte)0xFF;
            set { SetSuccess(11, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 12"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1063, 3)]
        public byte Fail12
        {
            get => 11 < E.Fail.Count ? E.Fail[11] : (byte)0xFF;
            set { SetFail(11, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 13"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1064, 3)]
        public byte Success13
        {
            get => 12 < E.Success.Count ? E.Success[12] : (byte)0xFF;
            set { SetSuccess(12, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 13"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1065, 3)]
        public byte Fail13
        {
            get => 12 < E.Fail.Count ? E.Fail[12] : (byte)0xFF;
            set { SetFail(12, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 14"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1066, 3)]
        public byte Success14
        {
            get => 13 < E.Success.Count ? E.Success[13] : (byte)0xFF;
            set { SetSuccess(13, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 14"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1067, 3)]
        public byte Fail14
        {
            get => 13 < E.Fail.Count ? E.Fail[13] : (byte)0xFF;
            set { SetFail(13, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 15"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1068, 3)]
        public byte Success15
        {
            get => 14 < E.Success.Count ? E.Success[14] : (byte)0xFF;
            set { SetSuccess(14, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 15"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1069, 3)]
        public byte Fail15
        {
            get => 14 < E.Fail.Count ? E.Fail[14] : (byte)0xFF;
            set { SetFail(14, value); }
        }

        [SldCategory("Success / Fail"), SldName("Success AEV 16"), SldDescription("AEV activated on success; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1070, 3)]
        public byte Success16
        {
            get => 15 < E.Success.Count ? E.Success[15] : (byte)0xFF;
            set { SetSuccess(15, value); }
        }

        [SldCategory("Success / Fail"), SldName("Fail AEV 16"), SldDescription("AEV activated on fail; FF = none")]
        [TypeConverter(typeof(AevNumberGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(1071, 3)]
        public byte Fail16
        {
            get => 15 < E.Fail.Count ? E.Fail[15] : (byte)0xFF;
            set { SetFail(15, value); }
        }

        [SldCategory("Trade"), SldName("Trade Count"), SldDescription("Number of trades (only the FIRST one is executed by the patch; the others are kept and saved)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x300, 4)]
        public byte TradeCount
        {
            get => (byte)E.Trades.Count;
            set
            {
                var e = E; int n = Math.Min((int)value, 16);
                while (e.Trades.Count > n) e.Trades.RemoveAt(e.Trades.Count - 1);
                while (e.Trades.Count < n) e.Trades.Add(new OsdEntry.Trade());
                ApplyVisibility(); Changed(); updateMethods.UpdatePropertyGrid();
            }
        }

        [SldCategory("Trade"), SldName("Number of Required Items"), SldDescription("Items taken (0 to 16, decimal) - first trade")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x301, 4)]
        public byte NumberOfRequired
        {
            get => (byte)(T0 == null ? 0 : T0.Required.Count);
            set { var t = T0; if (t == null) return; ResizeTradeList(t.Required, value); ApplyVisibility(); updateMethods.UpdatePropertyGrid(); }
        }

        [SldCategory("Trade"), SldName("Number of Given Items"), SldDescription("Items given after taking (0 to 16, decimal) - first trade")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(0x302, 4)]
        public byte NumberOfGiven
        {
            get => (byte)(T0 == null ? 0 : T0.Give.Count);
            set { var t = T0; if (t == null) return; ResizeTradeList(t.Give, value); ApplyVisibility(); updateMethods.UpdatePropertyGrid(); }
        }

        [SldCategory("Trade"), SldName("Required Item 1 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(784, 4)]
        public UshortObjForListBox Req1_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 0);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 0, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 1 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(785, 4)]
        public ushort Req1_Qty
        {
            get => T0 != null && 0 < T0.Required.Count ? T0.Required[0].Qty : (ushort)0;
            set { if (T0 != null && 0 < T0.Required.Count) T0.Required[0].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 1 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(832, 4)]
        public UshortObjForListBox Give1_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 0);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 0, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 1 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(833, 4)]
        public ushort Give1_Qty
        {
            get => T0 != null && 0 < T0.Give.Count ? T0.Give[0].Qty : (ushort)0;
            set { if (T0 != null && 0 < T0.Give.Count) T0.Give[0].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 2 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(786, 4)]
        public UshortObjForListBox Req2_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 1);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 1, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 2 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(787, 4)]
        public ushort Req2_Qty
        {
            get => T0 != null && 1 < T0.Required.Count ? T0.Required[1].Qty : (ushort)0;
            set { if (T0 != null && 1 < T0.Required.Count) T0.Required[1].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 2 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(834, 4)]
        public UshortObjForListBox Give2_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 1);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 1, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 2 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(835, 4)]
        public ushort Give2_Qty
        {
            get => T0 != null && 1 < T0.Give.Count ? T0.Give[1].Qty : (ushort)0;
            set { if (T0 != null && 1 < T0.Give.Count) T0.Give[1].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 3 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(788, 4)]
        public UshortObjForListBox Req3_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 2);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 2, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 3 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(789, 4)]
        public ushort Req3_Qty
        {
            get => T0 != null && 2 < T0.Required.Count ? T0.Required[2].Qty : (ushort)0;
            set { if (T0 != null && 2 < T0.Required.Count) T0.Required[2].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 3 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(836, 4)]
        public UshortObjForListBox Give3_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 2);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 2, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 3 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(837, 4)]
        public ushort Give3_Qty
        {
            get => T0 != null && 2 < T0.Give.Count ? T0.Give[2].Qty : (ushort)0;
            set { if (T0 != null && 2 < T0.Give.Count) T0.Give[2].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 4 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(790, 4)]
        public UshortObjForListBox Req4_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 3);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 3, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 4 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(791, 4)]
        public ushort Req4_Qty
        {
            get => T0 != null && 3 < T0.Required.Count ? T0.Required[3].Qty : (ushort)0;
            set { if (T0 != null && 3 < T0.Required.Count) T0.Required[3].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 4 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(838, 4)]
        public UshortObjForListBox Give4_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 3);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 3, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 4 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(839, 4)]
        public ushort Give4_Qty
        {
            get => T0 != null && 3 < T0.Give.Count ? T0.Give[3].Qty : (ushort)0;
            set { if (T0 != null && 3 < T0.Give.Count) T0.Give[3].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 5 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(792, 4)]
        public UshortObjForListBox Req5_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 4);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 4, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 5 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(793, 4)]
        public ushort Req5_Qty
        {
            get => T0 != null && 4 < T0.Required.Count ? T0.Required[4].Qty : (ushort)0;
            set { if (T0 != null && 4 < T0.Required.Count) T0.Required[4].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 5 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(840, 4)]
        public UshortObjForListBox Give5_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 4);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 4, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 5 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(841, 4)]
        public ushort Give5_Qty
        {
            get => T0 != null && 4 < T0.Give.Count ? T0.Give[4].Qty : (ushort)0;
            set { if (T0 != null && 4 < T0.Give.Count) T0.Give[4].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 6 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(794, 4)]
        public UshortObjForListBox Req6_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 5);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 5, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 6 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(795, 4)]
        public ushort Req6_Qty
        {
            get => T0 != null && 5 < T0.Required.Count ? T0.Required[5].Qty : (ushort)0;
            set { if (T0 != null && 5 < T0.Required.Count) T0.Required[5].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 6 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(842, 4)]
        public UshortObjForListBox Give6_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 5);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 5, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 6 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(843, 4)]
        public ushort Give6_Qty
        {
            get => T0 != null && 5 < T0.Give.Count ? T0.Give[5].Qty : (ushort)0;
            set { if (T0 != null && 5 < T0.Give.Count) T0.Give[5].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 7 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(796, 4)]
        public UshortObjForListBox Req7_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 6);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 6, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 7 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(797, 4)]
        public ushort Req7_Qty
        {
            get => T0 != null && 6 < T0.Required.Count ? T0.Required[6].Qty : (ushort)0;
            set { if (T0 != null && 6 < T0.Required.Count) T0.Required[6].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 7 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(844, 4)]
        public UshortObjForListBox Give7_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 6);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 6, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 7 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(845, 4)]
        public ushort Give7_Qty
        {
            get => T0 != null && 6 < T0.Give.Count ? T0.Give[6].Qty : (ushort)0;
            set { if (T0 != null && 6 < T0.Give.Count) T0.Give[6].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 8 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(798, 4)]
        public UshortObjForListBox Req8_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 7);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 7, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 8 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(799, 4)]
        public ushort Req8_Qty
        {
            get => T0 != null && 7 < T0.Required.Count ? T0.Required[7].Qty : (ushort)0;
            set { if (T0 != null && 7 < T0.Required.Count) T0.Required[7].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 8 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(846, 4)]
        public UshortObjForListBox Give8_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 7);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 7, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 8 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(847, 4)]
        public ushort Give8_Qty
        {
            get => T0 != null && 7 < T0.Give.Count ? T0.Give[7].Qty : (ushort)0;
            set { if (T0 != null && 7 < T0.Give.Count) T0.Give[7].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 9 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(800, 4)]
        public UshortObjForListBox Req9_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 8);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 8, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 9 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(801, 4)]
        public ushort Req9_Qty
        {
            get => T0 != null && 8 < T0.Required.Count ? T0.Required[8].Qty : (ushort)0;
            set { if (T0 != null && 8 < T0.Required.Count) T0.Required[8].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 9 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(848, 4)]
        public UshortObjForListBox Give9_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 8);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 8, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 9 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(849, 4)]
        public ushort Give9_Qty
        {
            get => T0 != null && 8 < T0.Give.Count ? T0.Give[8].Qty : (ushort)0;
            set { if (T0 != null && 8 < T0.Give.Count) T0.Give[8].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 10 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(802, 4)]
        public UshortObjForListBox Req10_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 9);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 9, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 10 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(803, 4)]
        public ushort Req10_Qty
        {
            get => T0 != null && 9 < T0.Required.Count ? T0.Required[9].Qty : (ushort)0;
            set { if (T0 != null && 9 < T0.Required.Count) T0.Required[9].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 10 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(850, 4)]
        public UshortObjForListBox Give10_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 9);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 9, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 10 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(851, 4)]
        public ushort Give10_Qty
        {
            get => T0 != null && 9 < T0.Give.Count ? T0.Give[9].Qty : (ushort)0;
            set { if (T0 != null && 9 < T0.Give.Count) T0.Give[9].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 11 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(804, 4)]
        public UshortObjForListBox Req11_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 10);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 10, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 11 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(805, 4)]
        public ushort Req11_Qty
        {
            get => T0 != null && 10 < T0.Required.Count ? T0.Required[10].Qty : (ushort)0;
            set { if (T0 != null && 10 < T0.Required.Count) T0.Required[10].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 11 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(852, 4)]
        public UshortObjForListBox Give11_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 10);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 10, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 11 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(853, 4)]
        public ushort Give11_Qty
        {
            get => T0 != null && 10 < T0.Give.Count ? T0.Give[10].Qty : (ushort)0;
            set { if (T0 != null && 10 < T0.Give.Count) T0.Give[10].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 12 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(806, 4)]
        public UshortObjForListBox Req12_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 11);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 11, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 12 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(807, 4)]
        public ushort Req12_Qty
        {
            get => T0 != null && 11 < T0.Required.Count ? T0.Required[11].Qty : (ushort)0;
            set { if (T0 != null && 11 < T0.Required.Count) T0.Required[11].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 12 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(854, 4)]
        public UshortObjForListBox Give12_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 11);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 11, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 12 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(855, 4)]
        public ushort Give12_Qty
        {
            get => T0 != null && 11 < T0.Give.Count ? T0.Give[11].Qty : (ushort)0;
            set { if (T0 != null && 11 < T0.Give.Count) T0.Give[11].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 13 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(808, 4)]
        public UshortObjForListBox Req13_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 12);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 12, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 13 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(809, 4)]
        public ushort Req13_Qty
        {
            get => T0 != null && 12 < T0.Required.Count ? T0.Required[12].Qty : (ushort)0;
            set { if (T0 != null && 12 < T0.Required.Count) T0.Required[12].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 13 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(856, 4)]
        public UshortObjForListBox Give13_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 12);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 12, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 13 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(857, 4)]
        public ushort Give13_Qty
        {
            get => T0 != null && 12 < T0.Give.Count ? T0.Give[12].Qty : (ushort)0;
            set { if (T0 != null && 12 < T0.Give.Count) T0.Give[12].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 14 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(810, 4)]
        public UshortObjForListBox Req14_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 13);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 13, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 14 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(811, 4)]
        public ushort Req14_Qty
        {
            get => T0 != null && 13 < T0.Required.Count ? T0.Required[13].Qty : (ushort)0;
            set { if (T0 != null && 13 < T0.Required.Count) T0.Required[13].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 14 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(858, 4)]
        public UshortObjForListBox Give14_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 13);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 13, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 14 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(859, 4)]
        public ushort Give14_Qty
        {
            get => T0 != null && 13 < T0.Give.Count ? T0.Give[13].Qty : (ushort)0;
            set { if (T0 != null && 13 < T0.Give.Count) T0.Give[13].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 15 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(812, 4)]
        public UshortObjForListBox Req15_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 14);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 14, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 15 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(813, 4)]
        public ushort Req15_Qty
        {
            get => T0 != null && 14 < T0.Required.Count ? T0.Required[14].Qty : (ushort)0;
            set { if (T0 != null && 14 < T0.Required.Count) T0.Required[14].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 15 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(860, 4)]
        public UshortObjForListBox Give15_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 14);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 14, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 15 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(861, 4)]
        public ushort Give15_Qty
        {
            get => T0 != null && 14 < T0.Give.Count ? T0.Give[14].Qty : (ushort)0;
            set { if (T0 != null && 14 < T0.Give.Count) T0.Give[14].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Required Item 16 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(814, 4)]
        public UshortObjForListBox Req16_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Required, 15);
            set { if (value != null && T0 != null) SetTradeId(T0.Required, 15, value.ID); }
        }

        [SldCategory("Trade"), SldName("Required Item 16 Quantity"), SldDescription("Minimum needed and taken (65535 = no minimum, takes everything you have)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(815, 4)]
        public ushort Req16_Qty
        {
            get => T0 != null && 15 < T0.Required.Count ? T0.Required[15].Qty : (ushort)0;
            set { if (T0 != null && 15 < T0.Required.Count) T0.Required[15].Qty = value; }
        }

        [SldCategory("Trade"), SldName("Given Item 16 ID"), SldDescription("Item id (Trade only supports ids up to FF)")]
        [TypeConverter(typeof(ItemIDGridComboBox))]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(862, 4)]
        public UshortObjForListBox Give16_ID
        {
            get => T0 == null ? new UshortObjForListBox(0, "0000") : TradeBox(T0.Give, 15);
            set { if (value != null && T0 != null) SetTradeId(T0.Give, 15, value.ID); }
        }

        [SldCategory("Trade"), SldName("Given Item 16 Quantity"), SldDescription("Quantity given (0 or 65535 = default quantity of the item)")]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(863, 4)]
        public ushort Give16_Qty
        {
            get => T0 != null && 15 < T0.Give.Count ? T0.Give[15].Qty : (ushort)0;
            set { if (T0 != null && 15 < T0.Give.Count) T0.Give[15].Qty = value; }
        }
    }
}

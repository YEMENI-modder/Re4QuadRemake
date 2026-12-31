using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    /// <summary>Dropdown lists (GridComboBox) for the enum-like SLD fields.</summary>
    public abstract class SldByteGridComboBox : GridComboBox
    {
        protected abstract Dictionary<byte, ByteObjForListBox> List { get; }
        protected override void RetrieveDataList(ITypeDescriptorContext context) { DataList = List.Values.ToArray(); }
        protected override object GetDataObjectSelected(ITypeDescriptorContext context) { return SelectedDataObject; }
        protected override void onStart() { }
        protected static Dictionary<byte, ByteObjForListBox> Make(params string[] items)
        {
            var d = new Dictionary<byte, ByteObjForListBox>();
            for (int i = 0; i < items.Length; i++) { d[(byte)i] = new ByteObjForListBox((byte)i, i.ToString("X2") + ": " + Lang.T(items[i])); }
            return d;
        }
        public static ByteObjForListBox Get(Dictionary<byte, ByteObjForListBox> list, byte v)
        {
            ByteObjForListBox o;
            return list.TryGetValue(v, out o) ? o : new ByteObjForListBox(v, v.ToString("X2") + ": " + Lang.T("(unknown value)"));
        }
    }

    public class SldTypeGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Respawn - hidden, appears at AEV (static)", "Move - moving (present from room start)", "Mix: one AEV (appears then moves)", "Mix: respawn AEV + move AEV", "Swing - continuous swing/rolling");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class SldSourceGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Position + rotation from file", "Position + rotation from BIN", "Position from BIN, rotation from file", "Rotation from BIN, position from file");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class SldMoveModeGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Absolute (start to target)", "Relative (target = amount added to start)");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class SldWhatMoveGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Position + rotation", "Position only", "Rotation only");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class SldSaveStateGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Saves state", "Doesn't save (restarts)");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class SldAevActiveGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Touch - touching the AEV starts the move", "Stay - must stay inside the AEV (stops when you leave)");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class SldBarrierGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("With barrier (barrier AEV follows the model)", "No barrier");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class SldBarrierFollowGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Model position + rotation", "Position only (no rotation)");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class SldSwingModeGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Z - left / right", "X - forward / back", "Y - spin around vertical axis", "X + Y", "X + Z", "Z + Y", "X + Z + Y");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class OsdOperationGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("FALSE - header 00 00 00 00", "Disc - takes items (TRUE)", "Give - gives items", "Trade - takes items then gives items");
        // Give / Trade (OSD V2 / V3) only exist for the hidden unlock
        protected override Dictionary<byte, ByteObjForListBox> List
        {
            get { return SldPreview.Unlocked ? Items : Items.Where(k => k.Key <= 1).ToDictionary(k => k.Key, k => k.Value); }
        }
    }

    public class AvlLockModeGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Ordered - one key active at a time (in order)", "All keys, any order", "Any one key is enough");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class AvlUnlockModeGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Item list (original)", "Auto - opens item list if you hold an active key", "Direct - opens if inventory satisfies the lock", "No key needed");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class AvlKeyPolicyGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Consume key", "Keep key");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class AvlSoundRepeatGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("No overlap (default)", "Stop and restart", "Allow overlap");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class AvlSoundSourceGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Room (block 6)", "Core (block 0)", "BGM (stream)");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class AvlSaveUnlockedGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Saved in room-save", "Open for the session only (not saved)", "Re-locks right after (key works again)");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

    public class AvlUsageModeGridComboBox : SldByteGridComboBox
    {
        public static Dictionary<byte, ByteObjForListBox> Items => Make("Normal", "Counted usage");
        protected override Dictionary<byte, ByteObjForListBox> List { get { return Items; } }
    }

}

using System;
using System.Collections.Generic;
using System.Windows.Forms;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.Re4Eff
{
    /// <summary>
    /// View > Item Options > "Show Aura Type How in Game".
    /// Reproduces what bio4.exe (UHD 1.0.6) does with the "Item Aura Type" byte of an ITA item. Everything below comes from the
    /// decompiled game, nothing is guessed:
    ///   - ITA record +0x80 (SCE_AT_DATA_ITEM.eff_type_24) is the aura type.
    ///   - Room item loop that enables the items before SceAtSetItem (bio4-106.c, the function with `*(_BYTE *)(v1 + 0x80)`): aura 0 or 6 is replaced\n    ///     by sceAtCheckItemEffectCol(item id) (RVA 002B57E0; it returns 8 for item 0x8C):
    ///       item id 0x8C -> 8, else by ITEM_INFO.type_2 (itemInfo, RVA 00304DB0): 0,5,7 -> 2 | 1,2,3,4 -> 5 | 6 -> 4 | other -> 3.
    ///   - sceAtItemEffSet (RVA 002B6630), branch "item has a model": aura -> EstSet_0 ids (owner 0 = core EFF, Table 1 id -> Table 7 group):
    ///       1 -> 0x2D | 2 -> 0x33 + 0x21 | 3 -> 0x2C | 4 -> 0x31 | 5 -> 0x2F | 7 -> 0x46 + 0x21
    ///       8 -> 0x33 (1000 units lower, 800 below the item) + 0x21 | 9 -> 0x4D | any other value -> nothing.
    /// The effects themselves are read from the core EFF (BIO4\Etc\Core\core_001.EFF) and run by the same simulator as "EFF Show In Game".
    /// </summary>
    internal static class ItemAura
    {
        // ITEM_INFO.type_2 of item ids 0x000..0x10F, ids above it use the default case of itemInfo (7).
        private static readonly byte[] ItemType2 = new byte[] { 2,3,3,1,2,6,6,2,6,6,6,7,14,7,3,7,1,2,6,6,6,6,6,3,2,6,2,7,6,7,7,7,2,1,9,1,1,1,1,1,1,1,1,7,1,1,1,1,1,7,1,7,1,3,1,1,3,7,7,7,7,7,1,9,1,1,9,9,9,9,2,1,10,10,10,10,10,10,10,10,10,1,1,1,11,11,12,12,5,5,5,5,5,5,5,12,12,12,5,5,5,5,5,5,5,7,2,1,1,3,7,7,5,8,2,8,7,8,7,12,8,8,7,7,11,11,11,11,7,7,7,7,7,7,7,7,7,5,5,7,7,7,7,5,5,5,7,5,1,6,5,6,5,1,5,5,5,5,5,5,7,12,5,7,7,7,7,7,6,11,9,1,10,10,10,10,10,10,10,10,10,10,10,10,5,12,12,12,5,5,5,5,5,5,5,7,7,9,5,12,12,12,5,5,5,5,5,5,5,5,12,12,12,5,5,5,5,5,5,5,13,13,13,13,13,13,13,13,13,13,13,13,13,13,13,13,13,13,13,13,13,13,13,13,10,10,10,10,10,10,10,10,10,10,11,7,7,7,7,7,7,7,10,10,10,10,10,11,11,11,11,11 };

        public struct AuraItem
        {
            public ushort Id;         // line of the item in the ITA
            public Vector3 PosGame;   // game units (editor world * 100)
            public int Effect;        // final eff_type after the 0 / 6 substitution
        }

        private static int ItemType(ushort itemId)
        {
            return itemId < ItemType2.Length ? ItemType2[itemId] : 7;
        }

        /// <summary>sceAtCheckItemEffectCol.</summary>
        private static int AutoEffect(ushort itemId)
        {
            if (itemId == 0x8C) return 8;
            switch (ItemType(itemId))
            {
                case 0: case 5: case 7: return 2;
                case 1: case 2: case 3: case 4: return 5;
                case 6: return 4;
                default: return 3;
            }
        }

        public static int ResolveEffect(ushort itemId, ushort auraType)
        {
            byte a = (byte)auraType;                 // the game reads one byte (+0x80)
            if (a == 0 || a == 6) return AutoEffect(itemId);
            return a;
        }

        /// <summary>Est ids (core EFF) started by an aura type, in the order of the game.</summary>
        public static int[] EstIds(int effect)
        {
            switch (effect)
            {
                case 1: return new int[] { 0x2D };
                case 2: return new int[] { 0x33, 0x21 };
                case 3: return new int[] { 0x2C };
                case 4: return new int[] { 0x31 };
                case 5: return new int[] { 0x2F };
                case 7: return new int[] { 0x46, 0x21 };
                case 8: return new int[] { 0x33, 0x21 };
                case 9: return new int[] { 0x4D };
                default: return new int[0];
            }
        }

        /// <summary>Extra Y (game units) of one Est: type 8 starts its first effect 800 below the item.</summary>
        public static float EstYOffset(int effect, int estIndex)
        {
            return (effect == 8 && estIndex == 0) ? -800f : 0f;
        }

        /// <summary>Items of the current ITA (visible ones only) with their final aura.</summary>
        public static List<AuraItem> Collect()
        {
            var list = new List<AuraItem>();
            if (!Globals.ItemAuraShowInGame || !Globals.RenderItemsITA) return list;
            if (DataBase.FileITA == null || DataBase.NodeITA == null) return list;
            foreach (TreeNode n in DataBase.NodeITA.Nodes)
            {
                Object3D o = n as Object3D;
                if (o == null || DataBase.HiddenNodes.ContainsKey(n.GetHashCode())) continue;
                ushort id = o.ObjLineRef;
                if (!DataBase.FileITA.Lines.ContainsKey(id)) continue;
                if (DataBase.FileITA.Methods.GetSpecialType(id) != SpecialType.T03_Items) continue;
                int eff = ResolveEffect(DataBase.FileITA.Methods.ReturnItemNumber(id), DataBase.FileITA.Methods.ReturnItemAuraType(id));
                if (EstIds(eff).Length == 0) continue;
                AuraItem a;
                a.Id = id;
                a.PosGame = DataBase.FileITA.MethodsForGL.GetItemPosition(id) * 100f;
                a.Effect = eff;
                list.Add(a);
            }
            return list;
        }

        /// <summary>Hash of everything that changes the aura simulation (rebuild trigger).</summary>
        public static ulong Signature(List<AuraItem> items)
        {
            ulong h = 1469598103934665603UL;
            h = (h ^ (Globals.ItemAuraShowInGame ? 1UL : 0UL)) * 1099511628211UL;
            foreach (AuraItem a in items)
            {
                h = (h ^ (ulong)BitConverter.ToUInt32(BitConverter.GetBytes(a.PosGame.X), 0)) * 1099511628211UL;
                h = (h ^ (ulong)BitConverter.ToUInt32(BitConverter.GetBytes(a.PosGame.Y), 0)) * 1099511628211UL;
                h = (h ^ (ulong)BitConverter.ToUInt32(BitConverter.GetBytes(a.PosGame.Z), 0)) * 1099511628211UL;
                h = (h ^ (ulong)a.Effect) * 1099511628211UL;
                h = (h ^ a.Id) * 1099511628211UL;
            }
            return h;
        }
    }
}

using System;
using System.Collections.Generic;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// What the ganados hold and wear, from bio4.exe: em10WeaponInit / em10MakeWeapon / em10WeaponSet /
    /// em10WeaponSet2 / em10ShieldSet (ESL bytes 0x04-0x07, hand and offset), em10SetAccesory,
    /// em10SackSet and em10SetWaitMotion (standing motion). The files are in EmWeaponTables.
    /// </summary>
    public static class EmWeapons
    {
        public sealed class Weapon
        {
            public string Bin, Tpl;                 // "em10/em10_592.BIN"
            public int Bone;                        // part of the enemy that holds it
            public float X, Y, Z, RotX, RotY, RotZ; // BIN units and radians, relative to that part
        }

        public sealed class Loadout
        {
            public List<Weapon> Weapons = new List<Weapon>(); // rigid: weapons, shield, hats, glasses
            public List<Weapon> Skinned = new List<Weapon>(); // follow the skeleton: hijab, hood, sack
            public string HideBin = "";                       // body part not drawn
            public int StandEntry = 1;                        // entry number of the standing .fcv
            public string Key = "";
            public byte Set;                                   // ESL byte 0x03
            public int Em, SubType;                            // enemy number (0x00-0x4F) and ESL byte 0x02
            public int Segment;                                // 0, 0x50 or 0xA0 ("No Sound" copies)
            public int Held;                                   // weapon type in the hand, 0 = none
            public Weapon HeldWeapon;
            public bool IronHelmet;                            // Mega Dr. Salvador, drawn by EmHelmet
        }

        private const uint LeftHand = 0x01000000;

        /// <param name="enemyId">ESL bytes 0x01 and 0x02, e.g. 0x1002.</param>
        /// <param name="flags">ESL bytes 0x04-0x07 as a little endian number.</param>
        public static Loadout For(ushort enemyId, uint flags)
        {
            var result = new Loadout();
            int[] row = EmWeaponTables.Get(enemyId);
            if (row == null) return result;
            var e = new Enemy { Em = enemyId >> 8, Row = row, Result = result };
            int subType = row[0], ganado = row[1];

            // default weapon set by EmXXSet whatever the ESL says (Mega Dr. Salvador: chainsaw)
            flags |= (uint)row[EmWeaponTables.Forced];

            // em10SetAccesory runs before em10WeaponInit, both may change the flags
            AddAccessories(e, subType, ref flags);

            int type = 0;
            if (subType != 0x0A && subType != 0x0D && subType != 0x02)
            {
                type = WeaponType(e, ganado, subType, ref flags);
                if (type != 0 && !AddHeld(e, type, flags)) type = 0;
                if (type != 0) { result.Held = type; result.HeldWeapon = result.Weapons[result.Weapons.Count - 1]; }
                if ((flags & 0x2000) != 0) AddOnBack(e, ganado, flags);
            }

            bool shield = ganado != 0 && (flags & 0x80000000) != 0
                && subType != 0x0A && subType != 0x0D && subType != 0x02 && subType != 0x16 && subType != 0x18;
            if (shield) AddShield(e, flags);

            if (type == 4) AddSack(e, subType);

            // the game protects the head but has no model for it
            result.IronHelmet = e.Em == 0x20 && subType == 0x16 && (flags & 0x200) != 0;

            switch (type) // em10SetWaitMotion
            {
                case 1: result.StandEntry = 326; break;
                case 4: result.StandEntry = 226; break;
                case 6: result.StandEntry = 310; break;
                case 7: case 9: case 0x0B: result.StandEntry = 211; break;
                case 0x0C: result.StandEntry = 376; break;
            }
            if (shield) result.StandEntry = 353;
            if (subType == 0x06) result.StandEntry = 160;
            if (subType == 0x0A || subType == 0x0D) result.StandEntry = 260;
            if (subType == 0x02) result.StandEntry = 395;

            foreach (Weapon w in result.Weapons) result.Key += "|" + w.Bin + ":" + w.Tpl + ":" + w.Bone + ":" + w.X + ":" + w.RotX;
            foreach (Weapon w in result.Skinned) result.Key += "|" + w.Bin + ":" + w.Tpl;
            if (result.IronHelmet) result.Key += "|helmet";
            if (result.HideBin.Length != 0) result.Key += "|-" + result.HideBin;
            if (result.StandEntry != 1) result.Key += "|s" + result.StandEntry;
            return result;
        }

        private sealed class Enemy
        {
            public int Em;
            public int[] Row;
            public Loadout Result;

            /// <summary>The model file of the head, for the parts that replace it.</summary>
            public string Head { get { return Row[EmWeaponTables.HeadBin] < 0 ? "" : Part(Row[EmWeaponTables.HeadBin], 0).Bin; } }

            public int Wmd(int n) { return Row[EmWeaponTables.Wmd + n]; }
            public int Md(int n) { return Row[EmWeaponTables.Md + n]; }

            public Weapon Part(int bin, int tpl)
            {
                string name = "em" + Em.ToString("x2");
                return new Weapon { Bin = name + "/" + name + "_" + bin + ".BIN", Tpl = name + "/" + name + "_" + tpl + ".TPL" };
            }

            /// <summary>Adds a part that follows the skeleton, when the enemy has it.</summary>
            public bool Skin(int bin, int tpl)
            {
                if (bin < 0 || tpl < 0) return false;
                Result.Skinned.Add(Part(bin, tpl));
                return true;
            }

            /// <summary>Adds a rigid part held by a bone, when the enemy has it.</summary>
            public bool Rigid(int bin, int tpl, int bone, float x, float y, float z, float rx = 0f, float ry = 0f, float rz = 0f)
            {
                if (bin < 0 || tpl < 0) return false;
                Weapon w = Part(bin, tpl);
                w.Bone = bone;
                w.X = x; w.Y = y; w.Z = z; w.RotX = rx; w.RotY = ry; w.RotZ = rz;
                Result.Weapons.Add(w);
                return true;
            }
        }

        private static int WeaponType(Enemy e, int ganado, int subType, ref uint flags)
        {
            int type = 0;
            if ((flags & 0x40000000) != 0)
            {
                if (ganado != 0) type = 0x0C;
                else if (Has(e, 2)) type = 5;
            }
            if (Has(e, 0x1C) && (flags & 0x04000000) != 0) type = ganado != 2 ? 6 : 0x0F;
            if (Has(e, 0) && ganado == 0 && (flags & 0x80000000) != 0) type = 1;
            if (Has(e, 0x18) && (flags & 0x20000000) != 0)
            {
                if (ganado != 0) { flags &= ~0x2000u; type = 0x0B; }
                else if ((flags & 0x2000) == 0) type = 2;
            }
            bool onBack = (flags & 0x2000) != 0; // drawn only when the ganado sees Leon
            if (Has(e, 0x16) && (flags & 0x08000000) != 0 && !onBack) type = ganado != 2 ? 3 : 2;
            if (Has(e, 0x24) && (flags & 0x4000) != 0 && !onBack) type = 0x0A;
            if (Has(e, 0x1A) && (flags & 0x10000000) != 0) type = 4;
            if (Has(e, 0x1E) && (flags & 0x800) != 0) type = ganado != 2 ? 7 : 0x10;
            if (Has(e, 0x20) && subType == 0x06) flags |= 0x1A000u;
            if ((flags & 0x8000) != 0 && (flags & 0x2000) == 0) type = 8;
            if ((flags & 0x20000) != 0)
            {
                if ((flags & 0x2000) == 0) type = 9;
                flags &= ~0x100000u;
            }
            return type;
        }

        private static bool Has(Enemy e, int wmd)
        {
            return e.Wmd(wmd) >= 0 && e.Wmd(wmd + 1) >= 0;
        }

        /// <summary>em10MakeWeapon: the files of a weapon type. False when the enemy does not have them.</summary>
        private static bool Files(Enemy e, int type, out int bin, out int tpl)
        {
            int n;
            bin = tpl = -1;
            switch (type)
            {
                case 1: n = 0x00; break;
                case 2: n = e.Row[1] == 2 ? 0x16 : 0x18; break;
                case 3: n = 0x16; break;
                case 4: n = 0x1A; break;
                case 5: n = 0x02; break;
                case 6: case 0x0F: n = 0x1C; break;
                case 7: case 0x10: n = 0x1E; break;
                case 8: n = 0x20; break;
                case 9: bin = 158; tpl = 159; return true;
                case 0x0A: n = 0x24; break;
                case 0x0B: n = 0x18; break;
                case 0x0C: bin = 392; tpl = 393; return true;
                default: return false;
            }
            bin = e.Wmd(n);
            tpl = e.Wmd(n + 1);
            return bin >= 0 && tpl >= 0;
        }

        private static bool AddHeld(Enemy e, int type, uint flags)
        {
            int bin, tpl;
            if (!Files(e, type, out bin, out tpl)) return false;

            float x = -313.85f, y = -21.2f, z = 102.21f, rx = 0f, ry = -1.0402162f, rz = 0f;
            switch (type) // em10WeaponSet
            {
                case 1: x = -843.58f; y = 5.81f; z = 866.87f; ry = -0.7166758f; break;
                case 4: x = -304.24f; y = -17.86f; z = -57.43f; rx = 1.48353f; ry = 0f; rz = -1.5707964f; break;
                case 5: x = -80f; y = -35f; z = -10f; ry = -2.0943952f; break;
                case 6: x = -403f; y = -120.94f; z = 296.24f; ry = -0.73522f; break;
                case 8: x = -384.25f; y = -24.01f; z = 17.94f; rx = 1.5707964f; ry = 0f; rz = -1.5707964f; break;
                case 0x0B: x = -86f; y = -28f; z = -6f; ry = -0.7853982f; break;
                case 0x0C: x = 220f; y = 120f; z = 25f; ry = 0f; break;
            }

            int bone = 0x0A;
            if ((flags & LeftHand) != 0 && type != 4 && type != 6)
            {
                bone = 0x10;
                x = -x;
                if (type == 1 || type == 8 || type == 0x0C) { ry = -ry; rz = -rz; }
                else rz = (float)Math.PI - rz;
            }
            return e.Rigid(bin, tpl, bone, x, y, z, rx, ry, rz);
        }

        private static void AddOnBack(Enemy e, int ganado, uint flags)
        {
            int type = 0;
            if ((flags & 0x20000000) != 0) type = ganado != 0 ? 0x0B : 2;
            if ((flags & 0x08000000) != 0) type = ganado != 2 ? 3 : 2;
            if ((flags & 0x4000) != 0) type = 0x0A;
            if ((flags & 0x8000) != 0) type = 8;
            if ((flags & 0x20000) != 0) type = 9;

            int bin, tpl;
            if (type == 0 || !Files(e, type, out bin, out tpl)) return;
            if ((flags & LeftHand) != 0) e.Rigid(bin, tpl, 0x11, -140f, -30f, -150f, -1.5707964f, 0f, 1.2566371f);
            else e.Rigid(bin, tpl, 0x11, 140f, -30f, -150f, 1.5707964f, 0f, 1.8849556f);
        }

        private static void AddShield(Enemy e, uint flags)
        {
            if ((flags & LeftHand) != 0) e.Rigid(351, 352, 0x0A, 237f, 0.02f, 14f, 0f, 1.5707964f);
            else e.Rigid(351, 352, 0x10, -237f, 0.02f, 14f, 0f, -1.5707964f);
        }

        private static void AddSack(Enemy e, int subType)
        {
            if (!e.Skin(e.Md(0x15), e.Md(0x16))) return;
            if (subType == 0x0B || subType == 0x0C) e.Result.HideBin = e.Head; // the sack replaces the head
        }

        // em10SetAccesory
        private static void AddAccessories(Enemy e, int subType, ref uint flags)
        {
            switch (subType)
            {
                case 0x0A:
                case 0x0D:
                    return;
                case 0x02:
                    e.Rigid(603, 604, 4, 0f, 155.38f, 23.4f);
                    return;
                case 0x05: case 0x07: case 0x08: case 0x09:
                    AddHoods(e, ref flags);
                    return;
                case 0x0E: case 0x0F: case 0x10: case 0x11: case 0x12:
                case 0x13: case 0x14: case 0x15: case 0x17: case 0x18:
                    AddHelmets(e, flags);
                    return;
            }

            // only one hat: the first matching bit wins
            if (!Hat(e, flags, 0x800000, 0x0B, 0x0C, 125.7f, 20f)
                && !Hat(e, flags, 0x80000, 0x0B, 0x0D, 125.7f, 20f)
                && !Hat(e, flags, 0x400000, 0x0E, 0x0F, 5f, 0f)
                && !Hat(e, flags, 0x40000, 0x0E, 0x10, 5f, 0f)
                && !Hat(e, flags, 0x200, 0x11, 0x12, 87f, 11f))
            {
                Hat(e, flags, 0x100, 0x11, 0x13, 87f, 11f);
            }
            Hat(e, flags, 0x200000, 0x14, 0x15, 54.71f, 72.73f); // glasses

            if ((flags & 0x400000) != 0) e.Skin(e.Md(0x17), e.Md(0x18)); // hijab
            if ((flags & 0x40000) != 0) e.Skin(e.Md(0x17), e.Md(0x19));
        }

        private static bool Hat(Enemy e, uint flags, uint bit, int bin, int tpl, float y, float z)
        {
            return (flags & bit) != 0 && e.Rigid(e.Wmd(bin), e.Wmd(tpl), 4, 0f, y, z);
        }

        private static void AddHoods(Enemy e, ref uint flags)
        {
            int bodyTpl = e.Row[EmWeaponTables.BodyTpl];
            if ((flags & 0x40002) != 0 && (flags & 0x81000) == 0) flags |= 0x80000;
            if ((flags & 0x300) != 0) flags = (flags & 0xFFF7EFFF) | 0x1000;

            if ((flags & 0x80000) != 0) e.Skin(e.Md(0x1A), bodyTpl);
            if ((flags & 0x1000) != 0 && e.Skin(e.Md(0x1B), bodyTpl))
            {
                e.Result.HideBin = e.Head;
                flags &= 0xFFDFBFFF;
            }
            if ((flags & 0x800000) != 0) e.Skin(e.Md(0x1C), e.Md(0x1D));
            if ((flags & 0x400000) != 0) e.Skin(e.Md(0x1E), e.Md(0x1F));
            bool third = (flags & 0x40000) != 0 && e.Skin(e.Md(0x20), e.Md(0x21));
            if ((flags & 2) != 0 && !third) e.Skin(e.Md(0x20), 540);
            if ((flags & 0x200) != 0 && e.Skin(e.Md(0x22), e.Md(0x23))) e.Result.HideBin = e.Head;
            if ((flags & 0x100) != 0) e.Skin(e.Md(0x24), e.Md(0x25));
            bool sixth = (flags & 0x200000) != 0 && e.Skin(e.Md(0x26), e.Md(0x27));
            if ((flags & 0x4000) != 0 && !sixth) e.Skin(e.Md(0x26), e.Md(0x28));
        }

        private static void AddHelmets(Enemy e, uint flags)
        {
            bool cap = (flags & 0x800000) != 0 && e.Rigid(609, 610, 4, 0f, 80f, 0f);
            if (!cap && (flags & 0x200000) != 0) cap = e.Rigid(606, 607, 4, 0f, 80f, 0f);
            if (!cap && (flags & 0x80000) != 0) e.Rigid(606, 607, 4, 0f, 80f, 0f);

            if ((flags & 0x200) != 0 && e.Skin(587, 588)) e.Result.HideBin = e.Head;
            bool third = (flags & 0x100) != 0 && e.Skin(575, 576);
            if ((flags & 2) != 0 && !third) e.Skin(577, e.Row[EmWeaponTables.BodyTpl]);
            bool hood = (flags & 0x40000) != 0 && e.Skin(569, 570);
            if (!hood && (flags & 0x4000) != 0) hood = e.Skin(571, 572);
            if (!hood && (flags & 0x1000) != 0) e.Skin(573, 574);
        }
    }
}

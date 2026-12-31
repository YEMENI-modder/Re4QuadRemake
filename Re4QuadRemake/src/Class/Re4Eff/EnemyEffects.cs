using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenTK;
using SimpleEndianBinaryIO;

namespace Re4QuadExtremeEditor.src.Class.Re4Eff
{
    /// <summary>The .EFF inside an enemy archive (emXX.udas): its effects by Est id and the textures that the core EFF does not have.</summary>
    internal sealed class EffLibrary
    {
        private readonly Dictionary<int, int> textureOrder = new Dictionary<int, int>();
        private readonly Dictionary<int, KeyValuePair<byte[], List<byte[]>>> ests = new Dictionary<int, KeyValuePair<byte[], List<byte[]>>>();
        private readonly List<byte[]> table6 = new List<byte[]>();
        private readonly Dictionary<int, EffAnim> textures = new Dictionary<int, EffAnim>();
        private readonly EFF_SPLIT.FileContent[] tpl;
        private int generation = -1;

        public EffLibrary(byte[] file)
        {
            const Endianness e = Endianness.LittleEndian;
            using (var stream = new MemoryStream(file))
            {
                var br = new EndianBinaryReader(stream, e);
                var tables = EFF_SPLIT.Extract.ExtractFile(br, e);
                for (int i = 0; i < tables.Table00.Entries.Length; i++)
                {
                    byte[] v = tables.Table00.Entries[i].Value;
                    if (v == null || v.Length < 2) continue;
                    int id = BitConverter.ToUInt16(v, 0);
                    if (!textureOrder.ContainsKey(id)) textureOrder.Add(id, i);
                }
                // EspGetEstAddr: the place of the id in table 1 is the number of the group in table 7
                var ids = tables.Table01.Entries;
                var groups = tables.Table07_Effect_0_Type.Groups;
                for (int i = 0; i < ids.Length && i < groups.Length; i++)
                {
                    byte[] v = ids[i].Value;
                    if (v == null || v.Length < 2 || groups[i] == null) continue;
                    int id = BitConverter.ToUInt16(v, 0);
                    if (ests.ContainsKey(id)) continue; // the game takes the first one
                    ests.Add(id, new KeyValuePair<byte[], List<byte[]>>(groups[i].Header,
                        groups[i].Entries.Where(x => x.Value != null && x.Value.Length >= 300).Select(x => x.Value).ToList()));
                }
                foreach (var entry in tables.Table06.Entries) table6.Add(entry.Value);
                stream.Position = 4 + 5 * 4; // offset of table 5
                tpl = EFF_SPLIT.UhdExtract.ExtractTable05_TPL(br, br.ReadUInt32(), false, e);
            }
        }

        public IEnumerable<int> EstIds { get { return ests.Keys; } }

        public bool TryGetEst(int id, out byte[] header, out List<byte[]> entries)
        {
            KeyValuePair<byte[], List<byte[]>> est;
            bool found = ests.TryGetValue(id, out est);
            header = est.Key;
            entries = est.Value;
            return found;
        }

        /// <summary>Null when the texture is not there (the game then draws nothing).</summary>
        public EffAnim GetTexture(int id)
        {
            // the GL textures are deleted when another .EFF is opened
            EffTable4LinkedModels.CheckOwner();
            if (generation != EffTable4LinkedModels.Generation) { textures.Clear(); generation = EffTable4LinkedModels.Generation; }
            EffAnim anim;
            if (textures.TryGetValue(id, out anim)) return anim;
            int order;
            try
            {
                if (textureOrder.TryGetValue(id, out order) && order < table6.Count && tpl != null && order < tpl.Length && tpl[order] != null)
                    anim = EffTextureLibrary.BuildAnim(null, order, table6[order], Endianness.LittleEndian, tpl[order].Arr);
            }
            catch (Exception ex) { EmModels.Log("effect texture " + id.ToString("X2") + ": " + ex.Message); }
            return textures[id] = anim;
        }
    }

    /// <summary>View > Enemy > EFF Enemy Moment.</summary>
    public enum EnemyEffectStage { Always, Attack, Damage, Death }

    /// <summary>An effect of an enemy: from its own archive, or from the core EFF (Library = null).</summary>
    internal sealed class EnemyEffect
    {
        public EffLibrary Library;
        public int Est;
        public int WeaponBone = -1; // >= 0: on the weapon held by this bone, else on the body
        public Anim.Mat WeaponPlace;
        public EnemyEffectStage Stage;
        public int Turn, Turns;     // effects of an attack, a hit or a death are shown one after the other
        public EffectPlace On;
        public int Bone;            // for EffectPlace.Bone
    }

    /// <summary>
    /// What EstSet_0 is called with. Model = the enemy or its weapon, the effect picks the part itself. Ground = the position of the enemy,
    /// without a part. Bone = the position of one part, the effect is turned like the enemy.
    /// </summary>
    internal enum EffectPlace { Model, Weapon, Ground, Bone }

    /// <summary>One line of the table in EnemyEffects.OfAction.</summary>
    internal struct EffectCall
    {
        public EnemyEffectStage Stage;
        public int Turn, Est, Entry;
        public EffectPlace On;
    }

    /// <summary>
    /// View > Enemy > Show EFF Enemy. The effects come from the EstSet_0 calls that bio4.exe 1.0.6 makes when an enemy appears
    /// (EmXX_R0_Init, em10InitRtnSet, cEmWep::setEffAlways). The ones of attacks, hits and death (see OfAction) are chosen with
    /// View > Enemy > EFF Enemy Moment; the game starts them from a motion or a hit, here they are played one after the other.
    /// Every effect is simulated once, relative to the model part it hangs on, and drawn at each enemy that has it.
    /// </summary>
    internal static class EnemyEffects
    {
        public sealed class Place
        {
            public EmModels.Enemy Enemy;
            public EnemyEffect Effect;
            public Vector3 Position, Scale;
            public Matrix4 Rotation;

            /// <summary>Point of the part (game units) to the world (game units).</summary>
            /// <param name="upright">Tool_flg 0x20 (EspSeqSet): at the part but turned like the whole model, so that fire goes up.</param>
            public Vector3 ToWorld(Vector3 point, byte part, bool upright)
            {
                if (Effect.On == EffectPlace.Ground || Effect.On == EffectPlace.Bone)
                {
                    Vector3 from = Effect.On == EffectPlace.Ground ? Vector3.Zero : ToVector(Enemy.Animator.BoneMatrix(Effect.Bone).Translation);
                    return Vector3.TransformVector((from + point) * Scale, Rotation) + Position * 100f;
                }
                Anim.Mat place = Effect.WeaponBone >= 0 ? Enemy.Animator.BoneMatrix(Effect.WeaponBone) * Effect.WeaponPlace
                    : part < 0xF8 ? Enemy.Animator.BoneMatrix(part) : Anim.Mat.Identity;
                var p = new Anim.V3(point.X, point.Y, point.Z);
                if (!upright) return ModelToWorld(place.Point(p));

                // a weapon is a model of its own, with its own angle
                if (Effect.WeaponBone >= 0) p = Effect.WeaponPlace.Direction(p);
                var turned = new Vector3(p.X, p.Y, p.Z) * Scale;
                return ModelToWorld(place.Translation) + (Effect.WeaponBone >= 0 ? turned : Vector3.TransformVector(turned, Rotation));
            }

            private static Vector3 ToVector(Anim.V3 p) { return new Vector3(p.X, p.Y, p.Z); }

            private Vector3 ModelToWorld(Anim.V3 p)
            {
                return Vector3.TransformVector(new Vector3(p.X, p.Y, p.Z) * Scale, Rotation) + Position * 100f;
            }
        }

        /// <summary>One simulation and where it is drawn in this frame.</summary>
        public sealed class Shown
        {
            public EffLibrary Library;
            public int Est;
            public EffectPlace On;
            public int Turn, Turns; // Turns = 0: always there
            public readonly List<Place> Places = new List<Place>();
        }

        public static readonly List<Shown> Current = new List<Shown>();

        public static void BeginFrame() { Current.Clear(); }

        public static void Add(EmModels.Enemy enemy, Vector3 position, Matrix4 rotation, Vector3 scale)
        {
            if (!Globals.ShowEnemyEffects) return;
            EnemyEffectStage stage = Globals.EnemyEffectStage;
            foreach (EnemyEffect effect in enemy.Effects)
            {
                // a dead enemy loses what it always had
                if (effect.Stage != stage && (effect.Stage != EnemyEffectStage.Always || stage == EnemyEffectStage.Death)) continue;
                if (effect.Library == null && !EyesShine()) continue;
                Shown shown = Current.Find(x => x.Library == effect.Library && x.Est == effect.Est && x.On == effect.On && x.Turn == effect.Turn && x.Turns == effect.Turns);
                if (shown == null) Current.Add(shown = new Shown { Library = effect.Library, Est = effect.Est, On = effect.On, Turn = effect.Turn, Turns = effect.Turns });
                shown.Places.Add(new Place { Enemy = enemy, Effect = effect, Position = position, Rotation = rotation, Scale = scale });
            }
        }

        /// <summary>Changes only when other effects are needed: moving an enemy does not start them again.</summary>
        public static ulong Signature()
        {
            ulong h = 1469598103934665603UL;
            foreach (Shown s in Current)
            {
                h = (h ^ (ulong)(uint)System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(s.Library)) * 1099511628211UL;
                h = (h ^ (ulong)s.Est ^ (ulong)s.On << 16 ^ (ulong)s.Turn << 24 ^ (ulong)s.Turns << 32) * 1099511628211UL;
            }
            return h;
        }

        /// <summary>GetEm10EyeEffectEnable: only in some rooms.</summary>
        private static bool EyesShine()
        {
            var info = DataBase.SelectedRoom == null ? null : DataBase.SelectedRoom.GetRoomInfo;
            int room;
            if (info == null || string.IsNullOrEmpty(info.RoomKey) || info.RoomKey.Length < 4
                || !int.TryParse(info.RoomKey.Substring(1, 3), System.Globalization.NumberStyles.HexNumber, null, out room)) return false;
            if (room >= 0x10C && room <= 0x11E) return room != 0x119;
            if (room >= 0x300 && room < 0x500) return true;
            return room >= 0x508 && (room < 0x50C || room > 0x510);
        }

        /// <summary>Entry of the .EFF in emXX.udas (the EspDataLoad call of EmXX_R0_Init).</summary>
        public static int EntryOf(int em)
        {
            switch (em)
            {
                case 0x22: case 0x27: case 0x29: return 2;
                case 0x25: case 0x26: case 0x2E: return 3;
                case 0x2F: case 0x32: return 4;
                case 0x31: case 0x35: return 5;
                case 0x28: case 0x38: return 7;
                case 0x2A: return 14;
                case 0x36: return 33;
                default: return 0;
            }
        }

        /// <summary>Part whose position the hits of this enemy are shown at: the game takes the part that was hit.</summary>
        public static int HitBone(int em) { return em >= 0x10 && em <= 0x20 ? 2 : 1; }

        /// <summary>
        /// The effects of attacks, hits and death: the EstSet_0 calls of the functions emXX_R1_...Atk, ..._Dm_..., ..._Die_..., emXXBloodSet.
        /// Only the ones on the enemy or its weapon: what appears on the player, on walls or on loose parts is not here.
        /// </summary>
        public static List<EffectCall> OfAction(int em, int type, int held)
        {
            var calls = new List<EffectCall>();
            int entry = EntryOf(em);
            Action<EnemyEffectStage, EffectPlace, int[]> add = (stage, on, ests) =>
            {
                int turn = calls.Where(x => x.Stage == stage).Select(x => x.Turn + 1).DefaultIfEmpty(0).Max();
                foreach (int est in ests) calls.Add(new EffectCall { Stage = stage, Turn = turn, Est = est, Entry = entry, On = on });
            };
            const EnemyEffectStage attack = EnemyEffectStage.Attack, damage = EnemyEffectStage.Damage, death = EnemyEffectStage.Death;
            const EffectPlace body = EffectPlace.Model, weapon = EffectPlace.Weapon, ground = EffectPlace.Ground, bone = EffectPlace.Bone;

            if (em >= 0x10 && em <= 0x20 && em != 0x18)
            {
                bool parasite = type == 0x0A || type == 0x0D; // the ones that are only a parasite
                if (type == 0x18) add(attack, body, new[] { 0x98 });                // em10_R1_AxeAtk
                switch (held)
                {
                    case 1: add(attack, weapon, new[] { 0x44 }); break;             // em10_R1_SukiAtk
                    case 2: add(attack, weapon, new[] { 0x89 }); break;             // em10_R1_ThrowAxe
                    case 3: add(attack, body, new[] { 0x43 }); add(attack, weapon, new[] { 0x8A }); break; // em10_R1_ScytheAtk, ThrowAxe
                    case 4: add(attack, body, new[] { 0x2B }); add(attack, weapon, new[] { 0x50 }); break; // em10_R1_C_SawStart, C_SawHit
                    case 7: add(attack, body, new[] { 0x23 }); break;               // em10_R1_TorchFrame
                    case 9: add(attack, body, new[] { 0x30 }); break;               // the dynamite goes off
                }
                add(damage, bone, new[] { parasite ? 0x26 : 1 });                   // em10BloodSet
                add(damage, body, new[] { 0x1A });                                  // em10_R1_Dm_Small, Dm_Blow: falls down
                add(damage, body, new[] { 0x1E });                                  // em10DmCk: on fire
                if (parasite) add(death, body, new[] { 0x85 });                     // em10_R1_Die_Normal
                else
                {
                    if (type != 6 && type != 2 && type != 0x1A && held != 4) add(death, body, new[] { 3, 6 }); // em10LostHead
                    add(death, body, new[] { 0x1A });
                    add(death, ground, new[] { 0x18 });
                }
                bool large = type == 2 || (type >= 5 && type <= 9) || type == 0x0B || type == 0x0C;
                if (type != 0x16) add(death, body, new[] { large ? 0x59 : 0x19 });  // em10_R1_Die_Lost
                return calls;
            }
            switch (em)
            {
                case 0x22: add(attack, body, new[] { 0x0D }); add(attack, body, new[] { 0x0B }); add(damage, ground, new[] { 4 }); add(death, body, new[] { 5 }); break;
                case 0x24: add(death, body, new[] { 1 }); add(death, body, new[] { 3 }); break;
                case 0x25: add(attack, body, new[] { 3 }); add(attack, body, new[] { 0x0C }); add(damage, bone, new[] { 0x0E }); add(death, body, new[] { 4 }); break;
                case 0x26: add(attack, body, new[] { 3 }); add(death, body, new[] { 2 }); break;
                case 0x27: add(damage, body, new[] { 8 }); add(death, ground, new[] { 5 }); break;
                case 0x2A: if (type == 1) add(death, body, new[] { 0 }); else if (type == 2) add(death, body, new[] { 4 }); break;
                case 0x2B:
                    add(attack, body, new[] { 0x15 }); add(attack, body, new[] { 0x13 }); add(attack, body, new[] { 0x0E });
                    add(damage, body, new[] { 0x0A }); add(damage, body, new[] { 0x0B });
                    add(death, body, new[] { 0x11 });
                    break;
                case 0x2C:
                    add(attack, body, new[] { 2, 0x10 }); add(attack, body, new[] { 2, 0x14 }); add(attack, body, new[] { 2, 0x12 });
                    add(damage, body, new[] { 0x28 }); add(damage, body, new[] { 0x29 });
                    add(death, body, new[] { 0x33 }); add(death, body, new[] { 0x31 });
                    break;
                case 0x2D:
                    add(attack, body, new[] { 2 }); add(attack, body, new[] { 3 }); add(attack, body, new[] { 1 }); add(attack, body, new[] { 6 });
                    add(damage, ground, new[] { 0x0C });
                    add(death, body, new[] { 0x2A });
                    break;
                case 0x2E: add(damage, body, new[] { 0 }); add(death, ground, new[] { 1 }); break;
                case 0x2F: add(attack, body, new[] { 7 }); add(attack, body, new[] { 0x10 }); add(attack, body, new[] { 0x0E }); add(damage, body, new[] { 0x13 }); break;
                case 0x31:
                    add(attack, body, new[] { 0x20 }); add(attack, body, new[] { 0x1A }); add(attack, body, new[] { 0x1C });
                    add(damage, body, new[] { 0x12 }); add(damage, body, new[] { 0x17 }); add(damage, body, new[] { 0x16 });
                    add(death, body, new[] { 0x2E });
                    break;
                case 0x32:
                    add(attack, body, new[] { 0x0B }); add(attack, body, new[] { 0x0A }); add(attack, body, new[] { 0x1E });
                    add(damage, body, new[] { 0x1D, 8 }); add(damage, body, new[] { 0x1F, 8 }); add(damage, body, new[] { 0x20, 8 });
                    add(death, body, new[] { 0x27 }); add(death, body, new[] { 0x2B });
                    break;
                case 0x35:
                    if (type == 1) add(attack, body, new[] { 6 }); else { add(attack, body, new[] { 0x13 }); add(attack, body, new[] { 0x12 }); add(attack, body, new[] { 0x1F }); }
                    add(damage, bone, new[] { 0x0B });
                    if (type != 1) add(death, body, new[] { 0x18 }); // em35_R1_Divide
                    break;
                case 0x36:
                    add(attack, body, new[] { 7 }); add(attack, body, new[] { 0x0B });
                    add(damage, bone, new[] { 6 }); add(damage, body, new[] { 1, 0x3B });
                    add(death, body, new[] { 0x3C }); add(death, body, new[] { 0x47 });
                    break;
                case 0x38:
                    if (type == 0) add(attack, body, new[] { 6 }); else { add(attack, body, new[] { 0x14 }); add(attack, body, new[] { 0x1B }); add(attack, body, new[] { 0x18 }); }
                    add(damage, body, new[] { 9 }); add(damage, body, new[] { 0x0B });
                    break;
                case 0x39:
                    add(attack, body, new[] { 0x17 }); add(attack, body, new[] { 0x18 }); add(attack, body, new[] { 0x30 }); add(attack, body, new[] { 0x31 }); add(attack, body, new[] { 0x32 });
                    add(damage, body, new[] { 0x16 }); add(damage, body, new[] { 0x15 });
                    add(death, body, new[] { 0x3F });
                    break;
                case 0x3C:
                    add(attack, body, new[] { 0x22 }); add(attack, body, new[] { 0x21 }); add(attack, body, new[] { 0x20 });
                    add(damage, body, new[] { 0x15 });
                    add(death, body, new[] { 0, 3 }); add(death, body, new[] { 5 });
                    break;
                case 0x3D: add(attack, body, new[] { 1, 2 }); break;
            }
            return calls;
        }

        /// <summary>Entry of the .EFF in the enemy archive and the Est ids it starts with.</summary>
        /// <param name="held">EmWeapons type of the weapon in the hand, 0 = none.</param>
        /// <param name="onWeapon">Est ids that hang on the weapon.</param>
        public static void Of(int em, int type, byte set, int held, List<int> onBody, List<int> onWeapon, out int entry, out bool coreEyes)
        {
            entry = EntryOf(em);
            coreEyes = false;
            if (em >= 0x10 && em <= 0x20 && em != 0x18)
            {
                // em10InitRtnSet, em10WeaponSet
                if (type == 0x17) onBody.Add(0x8E);
                else if (type == 0x19) onBody.Add(0x8F);
                else coreEyes = true;
                bool hiding = set == 0x14 || set == 0x15;                       // they light it when they come out
                if (held == 7) { if (!hiding) onWeapon.Add(0x14); }             // torch
                else if (held == 8) { if (!hiding) onWeapon.Add(0x1F); }        // crossbow
                else if (held == 6) onWeapon.Add(0x49);
                else if (held == 4) onWeapon.Add(type == 0x16 ? 0x96 : 0x09);   // chainsaw, from the moment it is started
                return;
            }
            switch (em)
            {
                case 0x22: onBody.Add(2); break;
                case 0x25: if (set == 1) onBody.Add(2); break;
                case 0x2A: if (type == 1) onBody.Add(3); else if (type == 2) onBody.Add(5); break;
                case 0x2B: onBody.Add(3); break;
                case 0x2C: if (type != 1) { onBody.Add(1); onBody.Add(6); } break;
                case 0x2D: if (type != 4) { onBody.Add(4); onBody.Add(0x10); } break;
                case 0x32: onBody.Add(4); break;
                case 0x35:
                    if (type == 1) { onBody.Add(4); onBody.Add(9); }
                    else if (set != 1) { onBody.Add(3); onBody.Add(8); }
                    break;
                case 0x36:
                    if (set == 1 || set == 3 || set == 4) break;
                    if (type != 2 && type != 3) onBody.Add(8);
                    onBody.Add(9);
                    break;
                case 0x38: if (type == 0) onBody.Add(4); break;
                case 0x3A: onBody.Add(type == 2 ? 0x0A : 0); break;
                case 0x3D: onBody.Add(0); onBody.Add(3); break;
            }
        }
    }
}

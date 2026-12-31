using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenTK;
using SHARED_UHD_BIN.EXTRACT;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Player7z's BadLock: an AEV of Type 0D with "LOK1" / "LOK2" / "LOK3" at TM hangs a padlock or a set of chains on a door (ETS).
    /// Where the game puts it (bio4.exe: cEmDoor::setLock and emDoorLockMove), here in game units:
    ///     position = door * (native point of the face + TG / TH / TJ)
    ///     rotation = RJ / RK / RL, then the rotation of the door (turned half a circle for the right face)
    /// This class reads and writes those fields and loads the models; it draws nothing.
    /// </summary>
    public static class BadLock
    {
        // offsets in a UHD line
        private const int Kind = 0x5C, Target = 0x5E, ModelId = 0x60, Face = 0x62, AngleX = 0x6A, ScaleField = 0x70, OffsetX = 0x78, Marker = 0x8C;
        private const int LineLength = 156;
        private const float GameUnits = 100f;       // game units in one view unit
        private const float AngleUnits = 1000f;     // stored numbers in one radian
        private const float MaxOffset = 1000000f;   // the patch refuses more

        /// <summary>The option can only be used with the Player7z names.</summary>
        public static bool Visible { get { return Globals.RenderBadLocks && SldPreview.SaveAllExclusionUnlocked; } }

        private static readonly GizmoRotation Order = GizmoRotation.CreateXYZ();

        // ---------------------------------------------------------------- the line

        private static byte[] Line(ushort id)
        {
            byte[] line;
            return DataBase.FileAEV != null && DataBase.FileAEV.GetRe4Version == Re4Version.UHD && DataBase.FileAEV.Lines.TryGetValue(id, out line)
                && line.Length == LineLength ? line : null;
        }

        public static bool IsLock(byte[] line)
        {
            return line != null && line.Length == LineLength && line[0x35] == (byte)SpecialType.T0D_Unknown
                && line[Marker] == 'L' && line[Marker + 1] == 'O' && line[Marker + 2] == 'K' && line[Marker + 3] >= '1' && line[Marker + 3] <= '3';
        }

        public static bool IsLock(Object3D obj) { return obj != null && obj.Group == GroupType.AEV && IsLock(Line(obj.ObjLineRef)); }

        /// <summary>LOK2 and LOK3 give every section of a chain its own HP, in the fields that choose face and strength of a padlock.</summary>
        public static bool HasSectionHp(byte[] line) { return IsLock(line) && IsChain(line) && line[Marker + 3] != '1'; }

        private static bool IsChain(byte[] line) { return line[Kind] != 0 && line[Kind] != 0x81; } // 81 = old number of a padlock

        /// <summary>Game units, along the axes of the door.</summary>
        public static Vector3 GetOffset(byte[] line)
        {
            Vector3 v = Vector3.Zero;
            for (int i = 0; i < 3; i++)
            {
                float f = BitConverter.ToSingle(line, OffsetX + i * 4);
                v[i] = Math.Abs(f) <= MaxOffset ? f : 0f; // false for NaN too
            }
            return v;
        }

        public static void SetOffset(byte[] line, Vector3 value)
        {
            for (int i = 0; i < 3; i++)
            {
                if (float.IsNaN(value[i])) continue;
                BitConverter.GetBytes(Math.Max(-MaxOffset, Math.Min(MaxOffset, value[i]))).CopyTo(line, OffsetX + i * 4);
            }
        }

        /// <summary>Radians.</summary>
        public static Vector3 GetAngles(byte[] line)
        {
            return new Vector3(BitConverter.ToInt16(line, AngleX), BitConverter.ToInt16(line, AngleX + 2), BitConverter.ToInt16(line, AngleX + 4)) / AngleUnits;
        }

        public static void SetAngles(byte[] line, Vector3 value)
        {
            for (int i = 0; i < 3; i++)
            {
                if (float.IsNaN(value[i])) continue;
                double units = Math.Round(value[i] * AngleUnits);
                BitConverter.GetBytes((short)Math.Max(short.MinValue, Math.Min(short.MaxValue, units))).CopyTo(line, AngleX + i * 2);
            }
        }

        /// <summary>1 = normal size (stored as 0).</summary>
        public static float GetScale(byte[] line)
        {
            int v = BitConverter.ToUInt16(line, ScaleField);
            return v == 0 || v > 10000 ? 1f : v / 1000f;
        }

        public static void SetScale(byte[] line, float value)
        {
            if (float.IsNaN(value)) return;
            int v = (int)Math.Round(Math.Max(0.001f, Math.Min(10f, value)) * 1000f);
            BitConverter.GetBytes((ushort)(v == 1000 ? 0 : v)).CopyTo(line, ScaleField);
        }

        public static byte[] GetLine(Object3D obj) { return IsLock(obj) ? Line(obj.ObjLineRef) : null; }

        // ---------------------------------------------------------------- where it is

        public struct Placement
        {
            public Vector3 Position;    // view units
            public Matrix3 Rotation;    // row-vector, like everything in the editor
            public Matrix3 Native;      // Rotation without the own angles of the lock
            public Matrix3 Door;        // axes of TG / TH / TJ
            public Vector3 DoorScale;
            public float Scale;
            public bool Chain;
            public byte Model;
        }

        /// <summary>False when it is no lock or its door is not in the ETS that is open.</summary>
        public static bool TryPlace(ushort id, out Placement p)
        {
            p = new Placement();
            byte[] line = Line(id);
            ushort door;
            if (!IsLock(line) || !TryDoor(id, line, out door)) return false;

            var ets = DataBase.NodeETS.MethodsForGL;
            p.Door = new Matrix3(ets.GetAngle(door));
            p.DoorScale = ets.GetScale(door);
            p.Chain = IsChain(line);
            p.Model = line[ModelId];
            p.Scale = GetScale(line);
            bool right = !p.Chain && line[Face] == 0;

            Vector3 native = p.Chain ? new Vector3(-650f, 1550f, 30f) : new Vector3(-1160f, 1050f, right ? -80f : 80f);
            Vector3 local = (native + GetOffset(line)) / GameUnits;
            local = new Vector3(local.X * p.DoorScale.X, local.Y * p.DoorScale.Y, local.Z * p.DoorScale.Z);
            p.Position = ets.GetPosition(door) + p.Door.Row0 * local.X + p.Door.Row1 * local.Y + p.Door.Row2 * local.Z;

            p.Native = p.Door;
            if (right)
            {
                // the game adds half a turn to the Y angle of the door
                Vector3 a = DataBase.NodeETS.MoveMethods.GetObjRotationAngles_ToMove(door)[0];
                p.Native = Order.ToMatrix(new Vector3(a.X, a.Y + MathHelper.Pi, a.Z));
            }
            p.Rotation = Matrix3.Mult(Order.ToMatrix(GetAngles(line)), p.Native);
            return true;
        }

        internal static bool TryDoor(ushort id, byte[] line, out ushort door)
        {
            door = 0;
            if (DataBase.FileETS == null) return false;
            ushort number = BitConverter.ToUInt16(line, Target);
            List<ushort> lines;
            if (number != 0xFFFF)
            {
                if (!DataBase.FileETS.ETS_ID_List.TryGetValue(number, out lines) || lines.Count == 0) return false;
                door = lines[0];
                return true;
            }

            // FFFF, padlocks only: the door whose origin is inside the trigger zone. The game wants exactly one there; an ETS that
            // is no door cannot be told apart here, so the closest one to the middle is taken.
            if (IsChain(line) || DataBase.NodeAEV.MethodsForGL.GetZoneCategory(id) != SpecialZoneCategory.Category01) return false;
            Vector2[] zone = DataBase.NodeAEV.MethodsForGL.GetTriggerZone(id);
            Vector2 middle = (zone[0] + zone[1] + zone[2] + zone[3]) / 4f;
            float best = float.MaxValue;
            foreach (ushort candidate in DataBase.FileETS.ETS_ID_List.Values.SelectMany(x => x))
            {
                Vector3 at = DataBase.NodeETS.MethodsForGL.GetPosition(candidate);
                Vector2 origin = new Vector2(at.X, at.Z);
                float distance = (origin - middle).LengthSquared;
                if (Inside(origin, zone) && distance < best) { best = distance; door = candidate; }
            }
            return best < float.MaxValue;
        }

        private static bool Inside(Vector2 p, Vector2[] corners)
        {
            bool inside = false;
            for (int i = 0, j = 3; i < 4; j = i++)
            {
                Vector2 a = corners[i], b = corners[j];
                if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
            }
            return inside;
        }

        // ---------------------------------------------------------------- the gizmo

        /// <summary>Offsets after moving the lock by delta (view units, world axes).</summary>
        public static Vector3 Moved(Placement start, Vector3 offset, Vector3 delta)
        {
            Vector3 local = new Vector3(Vector3.Dot(delta, start.Door.Row0), Vector3.Dot(delta, start.Door.Row1), Vector3.Dot(delta, start.Door.Row2)) * GameUnits;
            for (int i = 0; i < 3; i++) if (Math.Abs(start.DoorScale[i]) > 1e-4f) local[i] /= start.DoorScale[i];
            return offset + local;
        }

        /// <summary>Angles after turning the lock around a world axis.</summary>
        public static Vector3 Turned(Placement start, Vector3 angles, Vector3 worldAxis, float angle, Vector3 near)
        {
            // the own angles come before the ones of the door, so the axis is taken back into that space
            Vector3 axis = new Vector3(Vector3.Dot(worldAxis, start.Native.Row0), Vector3.Dot(worldAxis, start.Native.Row1), Vector3.Dot(worldAxis, start.Native.Row2));
            return Order.Turned(angles, -1, axis, false, angle, near) ?? angles;
        }

        // ---------------------------------------------------------------- models

        private static readonly string DataFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "Player7zBadLock");
        private const uint OwnPackId = 0x77000000;
        private static readonly Dictionary<int, Model3D> models = new Dictionary<int, Model3D>(); // null = tried, not there

        /// <summary>
        /// Every 77000000.pack that can hold a texture of the locks, best one first. More than one because the pack of
        /// v1.1 TEST2 lost the chain texture (02): what is missing in one is taken from the next.
        /// </summary>
        internal static IEnumerable<string> Packs(uint packId, IEnumerable<string> gamePacks)
        {
            if (packId != OwnPackId)
            {
                foreach (string pack in gamePacks) yield return pack;
                yield break;
            }
            string sideLoad = FindGameFile("77000000.pack", "BIO4", "SideLoad", "Textures", "Global");
            if (sideLoad != null) yield return sideLoad;
            foreach (string pack in gamePacks) yield return pack;
            string own = Path.Combine(DataFolder, "ImagePackHD", "77000000.pack");
            if (File.Exists(own)) yield return own;
        }

        private static string FindGameFile(string name, params string[] folders)
        {
            string dir = Globals.DirectoryUHDRE4;
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;
            foreach (string folder in folders)
            {
                dir = ItmModels.FindDirectoryCaseInsensitive(dir, folder);
                if (dir == null) return null;
            }
            return ItmModels.FindFileCaseInsensitive(dir, name);
        }

        /// <summary>The files of the game first (BIO4\SideLoad\Locks, then the older BIO4\Locks), then the ones that come with the editor.</summary>
        public static string FindFile(bool chain, int id, string extension)
        {
            string folder = chain ? "Chains" : "Models", name = (chain ? "chain" : "lock") + id.ToString("X2") + extension;
            string file = FindGameFile(name, "BIO4", "SideLoad", "Locks", folder) ?? FindGameFile(name, "BIO4", "Locks", folder);
            if (file != null) return file;
            string own = Path.Combine(DataFolder, folder);
            return Directory.Exists(own) ? ItmModels.FindFileCaseInsensitive(own, name) : null;
        }

        /// <summary>Null when the file is missing or damaged; it is then drawn as a box.</summary>
        public static Model3D GetModel(bool chain, byte id)
        {
            int key = (chain ? 0x100 : 0) + id;
            Model3D model;
            if (models.TryGetValue(key, out model)) return model;
            try
            {
                string bin = FindFile(chain, id, ".bin"), tpl = FindFile(chain, id, ".tpl");
                if (bin != null)
                {
                    UhdBIN uhdBin = ReadBin(bin);
                    UhdTPL uhdTpl = null;
                    if (tpl != null)
                    {
                        using (var stream = new MemoryStream(File.ReadAllBytes(tpl))) uhdTpl = UhdTplDecoder.Decoder(stream, 0, out _, false);
                    }
                    model = new Model3D(uhdBin, "BadLock_" + key.ToString("X3"), ItmModels.ResolveMaterialTextures(uhdBin, uhdTpl));
                    if (model.meshes.Count == 0) model = null;
                }
            }
            catch (Exception) { model = null; }
            models[key] = model;
            return model;
        }

        public static UhdBIN ReadBin(string path)
        {
            using (var stream = new MemoryStream(File.ReadAllBytes(path))) return UhdBinDecoder.Decoder(stream, 0, out _, false);
        }

        /// <summary>Called together with the textures of the other game models.</summary>
        public static void ClearModels()
        {
            foreach (Model3D model in models.Values)
            {
                try { if (model != null) model.ClearGL(); }
                catch (Exception) { }
            }
            models.Clear();
        }

        /// <summary>The mesh in world space, for the picking pass: a set of chains is mostly holes, a box would cover the door.</summary>
        public static float[] WorldTriangles(Model3D model, Placement p)
        {
            var list = new List<float>();
            foreach (var mesh in model.meshes)
            {
                foreach (uint index in mesh.indices)
                {
                    int v = (int)index * 5;
                    if (v + 2 >= mesh.vertices.Length) continue;
                    Vector3 w = p.Position + (p.Rotation.Row0 * mesh.vertices[v] + p.Rotation.Row1 * mesh.vertices[v + 1] + p.Rotation.Row2 * mesh.vertices[v + 2]) * p.Scale;
                    list.Add(w.X); list.Add(w.Y); list.Add(w.Z);
                }
            }
            return list.ToArray();
        }

        public static Vector3 ToAngles(Matrix3 rotation) { return Order.ToAngles(rotation, Vector3.Zero); }
    }
}

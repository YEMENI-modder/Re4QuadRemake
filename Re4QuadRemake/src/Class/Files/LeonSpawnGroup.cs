using System;
using System.Drawing;
using System.IO;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>
    /// Leon's spawn point for the first map, stored as four floats inside [GAME PATH]\Bin32\bio4.exe.
    /// It is edited like any other object (one selectable box with a facing arrow, same look as
    /// the AEV Warp Door destination), and "Save" writes the values back into the exe.
    /// Position is in raw game units (the editor draws it at value / 100, like every other
    /// object); the angle is a float in radians, the same convention the AEV Warp Door
    /// destination angle uses.
    /// </summary>
    public class LeonSpawnGroup
    {
        public const float UnitScale = 100f;

        /// <summary>Where one bio4.exe version keeps the data (file offsets). The four floats are consecutive: angle, Z, Y, X.</summary>
        private sealed class ExeVersion
        {
            public string Name;        // also the ASCII text found at NameOffset
            public long NameOffset;
            public long OffsetAngleY;
            public long OffsetPosZ { get { return OffsetAngleY + 4; } }
            public long OffsetPosY { get { return OffsetAngleY + 8; } }
            public long OffsetPosX { get { return OffsetAngleY + 12; } }
        }

        private static readonly ExeVersion[] Versions =
        {
            new ExeVersion { Name = "1.0.6", NameOffset = 0x7212FC, OffsetAngleY = 0x72D020 },
            new ExeVersion { Name = "1.1.0", NameOffset = 0x72204C, OffsetAngleY = 0x72D748 },
        };

        /// <summary>
        /// The version whose text is at its own place while the other one's is not. Null for anything else (another
        /// version, a modified exe): never guess, a wrong offset would corrupt the game.
        /// </summary>
        private static ExeVersion DetectVersion(FileStream fs)
        {
            ExeVersion found = null;
            foreach (ExeVersion v in Versions)
            {
                if (fs.Length < v.NameOffset + v.Name.Length) continue;
                byte[] b = new byte[v.Name.Length];
                fs.Seek(v.NameOffset, SeekOrigin.Begin);
                fs.Read(b, 0, b.Length);
                if (System.Text.Encoding.ASCII.GetString(b) != v.Name) continue;
                if (found != null) return null;
                found = v;
            }
            return found != null && fs.Length >= found.OffsetPosX + 4 ? found : null;
        }

        /// <summary>the single node of this group always uses this line id</summary>
        public const ushort NodeId = 0;

        public float PosX;
        public float PosY;
        public float PosZ;
        public float AngleY; // radians

        /// <summary>full path of the bio4.exe this data was read from / will be written to</summary>
        public string ExePath { get; private set; }

        public LeonSpawnGroup()
        {
            DisplayMethods = new NodeDisplayMethods();
            DisplayMethods.GetNodeText = GetNodeText;
            DisplayMethods.GetNodeColor = GetNodeColor;

            MoveMethods = Utils.GetMoveMethodNull();
            MoveMethods.GetObjPostion_ToCamera = GetObjPostion_ToCamera;
            MoveMethods.GetObjPostion_ToMove_General = GetObjPostion_ToMove_General;
            MoveMethods.SetObjPostion_ToMove_General = SetObjPostion_ToMove_General;
            MoveMethods.GetObjRotationAngles_ToMove = GetObjRotationAngles_ToMove;
            MoveMethods.SetObjRotationAngles_ToMove = SetObjRotationAngles_ToMove;
        }

        public NodeDisplayMethods DisplayMethods { get; }
        public NodeMoveMethods MoveMethods { get; }

        public static string GetExePath(string gameDirectory)
        {
            return Path.Combine(gameDirectory, "Bin32", "bio4.exe");
        }

        #region exe read / write

        /// <summary>Reads the four floats from [gameDirectory]\Bin32\bio4.exe.</summary>
        public bool TryLoad(string gameDirectory, out string error)
        {
            error = null;
            string path = GetExePath(gameDirectory);
            if (!File.Exists(path))
            {
                error = Lang.T("bio4.exe was not found:") + "\n" + path;
                return false;
            }

            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    ExeVersion version = DetectVersion(fs);
                    if (version == null)
                    {
                        error = Lang.GetText(eLang.LeonSpawnUnknownVersion) + "\n\n" + path;
                        return false;
                    }

                    float x = ReadFloat(fs, version.OffsetPosX);
                    float y = ReadFloat(fs, version.OffsetPosY);
                    float z = ReadFloat(fs, version.OffsetPosZ);
                    float a = ReadFloat(fs, version.OffsetAngleY);

                    if (!IsUsable(x) || !IsUsable(y) || !IsUsable(z) || !IsUsable(a))
                    {
                        error = Lang.T("The values at the Leon spawn offsets are not valid numbers - this bio4.exe is probably a different version.");
                        return false;
                    }

                    PosX = x; PosY = y; PosZ = z; AngleY = a;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }

            ExePath = path;
            return true;
        }

        /// <summary>
        /// Writes the four floats back into the exe. The first time, the original is copied to
        /// bio4.exe.bak (next to it) so a bad edit can always be undone.
        /// </summary>
        public bool TrySave(out string error)
        {
            error = null;
            if (string.IsNullOrEmpty(ExePath) || !File.Exists(ExePath))
            {
                error = Lang.T("bio4.exe was not found:") + "\n" + ExePath;
                return false;
            }

            try
            {
                // detected again: the exe can be swapped for the other version between Change and Save
                ExeVersion version;
                using (FileStream check = new FileStream(ExePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    version = DetectVersion(check);
                }
                if (version == null)
                {
                    error = Lang.GetText(eLang.LeonSpawnUnknownVersion) + "\n\n" + ExePath;
                    return false;
                }

                string backup = ExePath + ".bak";
                if (!File.Exists(backup))
                {
                    File.Copy(ExePath, backup);
                }

                using (FileStream fs = new FileStream(ExePath, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
                {
                    WriteFloat(fs, version.OffsetPosX, PosX);
                    WriteFloat(fs, version.OffsetPosY, PosY);
                    WriteFloat(fs, version.OffsetPosZ, PosZ);
                    WriteFloat(fs, version.OffsetAngleY, AngleY);
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            return true;
        }

        private static bool IsUsable(float v)
        {
            return !float.IsNaN(v) && !float.IsInfinity(v);
        }

        private static float ReadFloat(FileStream fs, long offset)
        {
            byte[] b = new byte[4];
            fs.Seek(offset, SeekOrigin.Begin);
            int read = fs.Read(b, 0, 4);
            if (read != 4) throw new EndOfStreamException();
            return BitConverter.ToSingle(b, 0);
        }

        private static void WriteFloat(FileStream fs, long offset, float value)
        {
            fs.Seek(offset, SeekOrigin.Begin);
            fs.Write(BitConverter.GetBytes(value), 0, 4);
        }

        #endregion

        #region display methods

        private string GetNodeText(ushort ID)
        {
            return Lang.T("Leon Spawn (First Map)");
        }

        private Color GetNodeColor(ushort ID)
        {
            return Globals.NodeColorEntry;
        }

        #endregion

        #region move methods

        private Vector3 GetObjPostion_ToCamera(ushort ID)
        {
            Vector3 position = new Vector3(PosX / UnitScale, PosY / UnitScale, PosZ / UnitScale);
            Utils.ToCameraCheckValue(ref position);
            return position;
        }

        private Vector3[] GetObjPostion_ToMove_General(ushort ID)
        {
            Vector3[] pos = new Vector3[1];
            pos[0] = new Vector3(PosX, PosY, PosZ);
            Utils.ToMoveCheckLimits(ref pos);
            return pos;
        }

        private void SetObjPostion_ToMove_General(ushort ID, Vector3[] value)
        {
            if (value == null || value.Length < 1) return;
            Utils.ToMoveCheckLimits(ref value);
            PosX = value[0].X;
            PosY = value[0].Y;
            PosZ = value[0].Z;
        }

        private Vector3[] GetObjRotationAngles_ToMove(ushort ID)
        {
            Vector3[] angle = new Vector3[1];
            angle[0] = new Vector3(0, AngleY, 0);
            Utils.ToMoveCheckLimits(ref angle);
            return angle;
        }

        private void SetObjRotationAngles_ToMove(ushort ID, Vector3[] value)
        {
            if (value == null || value.Length < 1) return;
            AngleY = value[0].Y;
        }

        #endregion

        #region GL methods

        /// <summary>position in render units (game / 100)</summary>
        public Vector3 GetPositionGL()
        {
            return new Vector3(PosX / UnitScale, PosY / UnitScale, PosZ / UnitScale);
        }

        public Matrix4 GetRotationGL()
        {
            return Matrix4.CreateRotationY(AngleY);
        }

        public OldRotation GetAltRotationGL()
        {
            return new OldRotation(0, AngleY, 0, ObjRotationOrder.RotationY);
        }

        #endregion
    }
}

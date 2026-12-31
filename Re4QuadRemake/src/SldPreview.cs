using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using NewAgeTheRender;
using OpenTK;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using SHARED_UHD_BIN.EXTRACT;

namespace Re4QuadExtremeEditor.src
{
    /// <summary>
    /// SLD (Slide System) support inside Quad. Hidden unless the config value "Name" holds a
    /// secret key (see Unlocked). Holds the open SLD file, the BIN/TPL model it uses and draws
    /// that model in the 3D view at the SLD start position (and optionally at the target).
    /// The BIN/TPL are loaded lazily from the render loop because the GL context is only
    /// guaranteed to be current there.
    /// </summary>
    public static class SldPreview
    {
        /// <summary>Secret "Name" values that unlock the hidden SLD / AVL V8 files (case-sensitive).</summary>
        private static readonly string[] SecretNames = { "YemeniVoid", AllModdersSecretName };

        /// <summary>Master name: unlocks every modder feature (YemeniVoid, Player7zModder, and any future name added to the lists).</summary>
        private const string AllModdersSecretName = "Allnamesmodders";

        /// <summary>Secret "Name" values that unlock the "Not included with Save All" check boxes (case-sensitive). Different from the SLD / AVL V8 key on purpose.</summary>
        private static readonly string[] SaveAllExclusionSecretNames = { DefaultName, AllModdersSecretName };

        /// <summary>The name a new user starts with.</summary>
        public const string DefaultName = "Player7zModder";

        /// <summary>Choices of Options > Developer > Name: what the user sees, and the value kept in the config.</summary>
        public static readonly string[][] DeveloperNames =
        {
            new[] { "YEMENI", "YemeniVoid" },
            new[] { "Player7z", DefaultName },
            new[] { "AllModders", AllModdersSecretName },
        };

        private static bool NameMatches(string[] secrets)
        {
            string n = Globals.BackupConfigs != null ? Globals.BackupConfigs.Name : null;
            if (string.IsNullOrEmpty(n)) { return false; }
            n = n.Trim();
            foreach (string s in secrets) { if (string.Equals(n, s, StringComparison.Ordinal)) { return true; } }
            return false;
        }

        /// <summary>Hidden SLD / AVL V8 features (only the YemeniVoid key).</summary>
        public static bool Unlocked { get { return NameMatches(SecretNames); } }

        /// <summary>The per-file "Not included with Save All" check boxes in the Save menu (only the Player7zModder key).</summary>
        public static bool SaveAllExclusionUnlocked { get { return NameMatches(SaveAllExclusionSecretNames); } }

        /// <summary>True for a file type (extension) that belongs to a name that is not chosen: it is not offered anywhere.</summary>
        public static bool IsHiddenType(string type)
        {
            return type == "SLD" && !Unlocked || type == "ANM" && !SaveAllExclusionUnlocked || type == "SMD" && !Globals.EditMapModeAvailable;
        }

        public static string BinPath;
        public static string TplPath;
        public static Model3D Model;
        private static bool needLoad;
        public static string LoadError;

        /// <summary>Draw a second copy of the model at the target position/rotation (Move / Mix types).</summary>
        public static bool ShowTarget = true;

        /// <summary>Looks for NNNN.BIN and NNNN.TPL (same base name, same folder) next to NNNN.SLD.</summary>
        public static void LoadModelNextTo(string sldPath)
        {
            BinPath = null; TplPath = null;
            if (Model != null) { try { Model.ClearGL(); } catch (Exception) { } Model = null; }
            LoadError = null;
            if (string.IsNullOrEmpty(sldPath)) { return; }
            string dir = Path.GetDirectoryName(sldPath);
            string baseName = Path.GetFileNameWithoutExtension(sldPath);
            string bin = FindCaseInsensitive(dir, baseName + ".BIN");
            string tpl = FindCaseInsensitive(dir, baseName + ".TPL");
            if (bin != null)
            {
                BinPath = bin; TplPath = tpl;
                needLoad = true;   // the GL context is current in the render loop, load there
            }
        }

        public static void Unload()
        {
            BinPath = null; TplPath = null; LoadError = null; needLoad = false;
            if (Model != null) { try { Model.ClearGL(); } catch (Exception) { } Model = null; }
        }

        private static string FindCaseInsensitive(string dir, string name)
        {
            try
            {
                foreach (string f in Directory.GetFiles(dir))
                {
                    if (string.Equals(Path.GetFileName(f), name, StringComparison.OrdinalIgnoreCase)) { return f; }
                }
            }
            catch (Exception) { }
            return null;
        }

        private static void TryLoadModel()
        {
            needLoad = false;
            try
            {
                if (Model != null) { try { Model.ClearGL(); } catch (Exception) { } Model = null; }
                if (string.IsNullOrEmpty(BinPath) || !System.IO.File.Exists(BinPath)) { return; }

                UhdBIN bin;
                using (FileStream fs = new FileStream(BinPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    bin = UhdBinDecoder.Decoder(fs, 0, out _, false);
                }
                UhdTPL tpl = null;
                if (!string.IsNullOrEmpty(TplPath) && System.IO.File.Exists(TplPath))
                {
                    try
                    {
                        using (FileStream fs = new FileStream(TplPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                        {
                            tpl = UhdTplDecoder.Decoder(fs, 0, out _, false);
                        }
                    }
                    catch (Exception) { tpl = null; }
                }
                if (bin == null || bin.Materials == null || bin.Materials.Length == 0) { LoadError = "BIN: no materials"; return; }

                Dictionary<int, int> matTex = ItmModels.ResolveMaterialTextures(bin, tpl);
                Model3D m = new Model3D(bin, "SLD_" + Path.GetFileNameWithoutExtension(BinPath), matTex);
                if (m.meshes.Count == 0) { LoadError = "BIN: no meshes"; return; }
                Model = m;
            }
            catch (Exception ex)
            {
                LoadError = ex.Message;
                Model = null;
            }
        }

        private static void Draw(Vector3 pos, Matrix4 rot)
        {
            DataBase.ShaderObjs.Use();
            DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
            DataBase.ShaderObjs.SetMatrix4("mRotation", rot);
            DataBase.ShaderObjs.SetAltRotation(OldRotation.Identity);
            DataBase.ShaderObjs.SetVector3("mPosition", pos);
            Class.Re4Lit.LitObjectLighting.ClearContext();
            DataBase.ShaderObjs.Start();
            ModelGroup.RenderModelDirect(Model);
        }

        // ===== preview animations (View > SLD Options) - same state machine as the game patch (see Slide v9 test_slide.py) =====

        public static bool EditTarget;
        public static bool PlayMove;
        public static bool PlaySwing;
        private static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        private static double moveStart, swingStart;

        public static void SetPlayMove(bool on) { PlayMove = on; moveStart = clock.Elapsed.TotalSeconds; }
        public static void SetPlaySwing(bool on) { PlaySwing = on; swingStart = clock.Elapsed.TotalSeconds; }

        private static Vector3 Lerp(Vector3 a, Vector3 b, float f) { return a + (b - a) * f; }

        /// <summary>Type 01/02/03: delay, then linear start->target in 'duration' s, legs by Repeat (00 = 1 leg, N = 2N legs, FF = forever).
        /// Replays after a short pause so it can be watched again.</summary>
        private static bool AnimateMove(File_SLD_Group f, ushort id, bool fromBin, Vector3 sp, Vector3 sr, out Vector3 pos, out Vector3 rot)
        {
            pos = sp; rot = sr;
            bool relative = f.GetByte(id, 0x12) == 1;
            int what = f.GetByte(id, 0x13);
            Vector3 tp = f.GetTargetPosRaw(id);
            Vector3 tr = f.GetTargetRotDeg(id);
            Vector3 endPos = relative ? sp + tp : tp;
            Vector3 endRot = relative ? sr + tr : tr;
            if (fromBin) { endPos = tp; endRot = tr; }
            if (what == 2) { endPos = sp; }   // rotation only
            if (what == 1) { endRot = sr; }   // position only

            float dur = f.GetFloat(id, 0x44);
            float delay = Math.Max(0f, f.GetFloat(id, 0x4C));
            int rep = f.GetByte(id, 0x48);
            int total = rep == 0xFF ? -1 : (rep == 0 ? 1 : 2 * rep);

            double e = clock.Elapsed.TotalSeconds - moveStart - delay;
            if (dur > 0 && total > 0)
            {
                double cycle = delay + dur * total + 1.5;     // 1.5 s pause at the end, then start over
                double within = (clock.Elapsed.TotalSeconds - moveStart) % cycle;
                e = within - delay;
            }
            if (e < 0) { return true; }

            long legs; float fr;
            if (dur <= 0) { legs = total == -1 ? 1 : total; fr = 0; }
            else
            {
                legs = (long)(e / dur);
                fr = (float)((e - legs * dur) / dur);
                if (total != -1 && legs >= total) { legs = total; fr = 0; }
            }
            Vector3 a = sp, b = endPos, ra = sr, rb = endRot;
            if ((legs & 1) == 1) { a = endPos; b = sp; ra = endRot; rb = sr; }
            pos = Lerp(a, b, fr);
            rot = Lerp(ra, rb, fr);
            return true;
        }

        /// <summary>Type 04: angle = sin(phase) * range on the chosen axes; phase += speed*2PI per second; amplitude decays with damping.</summary>
        private static Vector3 AnimateSwing(File_SLD_Group f, ushort id, Vector3 baseRotDeg)
        {
            int mode = f.GetByte(id, 0x57);
            float speed = f.GetFloat(id, 0x58);
            float range = f.GetFloat(id, 0x5C);
            float damp = Math.Max(0f, f.GetFloat(id, 0x60));
            double t = clock.Elapsed.TotalSeconds - swingStart;
            double amp = range * Math.Exp(-damp * t);
            double a = Math.Sin(t * speed * 2.0 * Math.PI) * amp;      // degrees
            Vector3 r = baseRotDeg;
            switch (mode)
            {
                case 0: r.Z += (float)a; break;                                            // Z
                case 1: r.X += (float)a; break;                                            // X
                case 2: r.Y += (float)a; break;                                            // Y
                case 3: r.X += (float)a; r.Y += (float)a; break;                           // X + Y
                case 4: r.X += (float)a; r.Z += (float)a; break;                           // X + Z
                case 5: r.Z += (float)a; r.Y += (float)a; break;                           // Z + Y
                default: r.X += (float)a; r.Z += (float)a; r.Y += (float)a; break;         // X + Z + Y
            }
            return r;
        }

        /// <summary>Place of the object while one of the preview animations plays, false when it stands still.</summary>
        private static bool TryGetAnimatedPose(File_SLD_Group f, ushort id, out Vector3 position, out Matrix4 rotation)
        {
            position = Vector3.Zero;
            rotation = Matrix4.Identity;
            bool fromBin = f.GetByte(id, 0x11) == 1;
            Vector3 sp = f.GetStartPosRaw(id), sr = f.GetStartRotDeg(id), pos, rot;
            int t = f.GetByte(id, 0x10);
            if (PlayMove && (t == 1 || t == 2 || t == 3) && AnimateMove(f, id, fromBin, sp, sr, out pos, out rot))
            {
                position = pos / 100f;
                rotation = File_SLD_Group.RotationFromDegrees(rot);
                return true;
            }
            if (PlaySwing && t == 4)
            {
                position = fromBin ? Vector3.Zero : sp / 100f;
                rotation = File_SLD_Group.RotationFromDegrees(AnimateSwing(f, id, fromBin ? Vector3.Zero : sr));
                return true;
            }
            return false;
        }

        /// <summary>Where the box of the object is, in the picture and for picking: it moves with the animation.</summary>
        public static void GetShownPose(File_SLD_Group f, ushort id, out Vector3 position, out Matrix4 rotation)
        {
            if (Model != null && TryGetAnimatedPose(f, id, out position, out rotation)) return;
            position = f.GetPosition(id);
            rotation = f.GetAngle(id);
        }

        /// <summary>Called every frame from TheRender.Render (GL context current): the BIN/TPL model at start (and target).</summary>
        public static void RenderModel()
        {
            File_SLD_Group f = DataBase.FileSLD;
            if (f == null || !Globals.RenderFileSLD) { return; }
            if (needLoad) { TryLoadModel(); }
            if (Model == null) { return; }

            try
            {
                foreach (TreeNode node in DataBase.NodeSLD.Nodes)
                {
                    if (DataBase.HiddenNodes.ContainsKey(node.GetHashCode())) { continue; }
                    ushort id = ((Object3D)node).ObjLineRef;
                    if (!f.Lines.ContainsKey(id)) { continue; }

                    bool fromBin = f.GetByte(id, 0x11) == 1;       // POS/ROT source = BIN: the model keeps its own place
                    Vector3 sp = f.GetStartPosRaw(id);
                    Vector3 sr = f.GetStartRotDeg(id);
                    int t = f.GetByte(id, 0x10);

                    // preview animations (View > SLD Options): drawn instead of the static start / target models
                    Vector3 animPos;
                    Matrix4 animRot;
                    if (TryGetAnimatedPose(f, id, out animPos, out animRot))
                    {
                        Draw(animPos, animRot);
                        continue;
                    }

                    Draw(fromBin ? Vector3.Zero : sp / 100f, fromBin ? Matrix4.Identity : File_SLD_Group.RotationFromDegrees(sr));

                    if (ShowTarget && !fromBin && (t == 1 || t == 2 || t == 3))
                    {
                        bool relative = f.GetByte(id, 0x12) == 1;
                        int what = f.GetByte(id, 0x13);
                        Vector3 tp = f.GetTargetPosRaw(id);
                        Vector3 tr = f.GetTargetRotDeg(id);
                        Vector3 endPos = relative ? sp + tp : tp;
                        Vector3 endRot = relative ? sr + tr : tr;
                        if (what == 2) { endPos = sp; }   // rotation only
                        if (what == 1) { endRot = sr; }   // position only
                        Draw(endPos / 100f, File_SLD_Group.RotationFromDegrees(endRot));
                    }
                }
            }
            catch (Exception) { }
            finally
            {
                DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;

namespace Re4QuadExtremeEditor.src.Class.Map
{
    /// <summary>Finds what the game would not accept in the open SMD, and removes what nothing uses.</summary>
    internal static class MapCheck
    {
        // what the makers of maps found to be safe
        private const int ManyTriangles = 35000;
        // records of the SMX are found by a table with 250 places
        private const int FirstBadSmx = 250;

        /// <summary>One text for each problem, at most this many.</summary>
        public static List<string> Problems(File_SMD_Group f, int most = 60)
        {
            var list = new List<string>();
            Action<eLang, object[]> add = (text, values) => list.Add(string.Format(Lang.GetText(text), values));
            List<SmdTexture> textures = f.TextureLists.Count == 0 ? new List<SmdTexture>() : f.TextureLists[0];
            if (f.Damaged) add(eLang.MapCheck_Damaged, new object[0]);
            foreach (ushort id in f.Lines.Keys.OrderBy(k => k))
            {
                int number = f.GetModelNumber(id), smx = f.GetByte(id, File_SMD_Group.OffSmx);
                if (!f.IsShared(id) && number >= f.Models.Count) add(eLang.MapCheck_NoModel, new object[] { id, number });
                if (smx == 0xFF) add(eLang.MapCheck_SmxFF, new object[] { id });
                else if (smx >= FirstBadSmx && smx != 0xFE) add(eLang.MapCheck_SmxRange, new object[] { id, smx });
                for (int i = 0; i < 9; i++)
                {
                    float v = f.GetFloat(id, i * 4);
                    if (float.IsNaN(v) || float.IsInfinity(v)) { add(eLang.MapCheck_Number, new object[] { id }); break; }
                    if (i >= 6 && v == 0f) { add(eLang.MapCheck_Scale, new object[] { id }); break; }
                }
            }
            int shared = MapTools.SharedTextures();
            if (textures.Count + Math.Max(0, shared) > File_SMD_Group.MaxTextures) add(eLang.MapCheck_Textures, new object[] { textures.Count, Math.Max(0, shared), File_SMD_Group.MaxTextures });
            var missing = new HashSet<string>();
            foreach (uint pack in textures.Select(t => t.PackId).Distinct()) if (MapTextures.PackOf(pack) == null) add(eLang.MapErrorPackMissing, new object[] { TexturePack.FileName(pack) });
            for (int i = 0; i < f.Models.Count; i++)
            {
                SmdMesh mesh = SmdEditor.MeshOf(f.Models[i]);
                if (mesh == null) { add(eLang.MapCheck_ModelRead, new object[] { i }); continue; }
                if (mesh.TriangleCount == 0) add(eLang.MapCheck_Empty, new object[] { i });
                if (mesh.TriangleCount > ManyTriangles) add(eLang.MapCheck_Many, new object[] { i, mesh.TriangleCount, ManyTriangles });
                if (mesh.Parts.Any(p => p.Vertices.Any(v => Bad(v.Position.X) || Bad(v.Position.Y) || Bad(v.Position.Z) || Bad(v.UV.X) || Bad(v.UV.Y)))) add(eLang.MapCheck_Vertex, new object[] { i });
                foreach (int n in mesh.Parts.SelectMany(p => p.TextureSlots().Select(s => (int)p.Material[s])).Distinct())
                {
                    if (n >= textures.Count) add(eLang.MapCheck_NoTexture, new object[] { i, n, textures.Count });
                    else if (MapTextures.PackOf(textures[n].PackId) != null && MapTextures.Bytes(textures[n]) == null && missing.Add(textures[n].ToString())) add(eLang.MapCheck_NoImage, new object[] { i, textures[n] });
                }
            }
            if (list.Count > most) { int more = list.Count - most; list = list.Take(most).ToList(); add(eLang.MapCheck_More, new object[] { more }); }
            return list;
        }

        private static bool Bad(float v) { return float.IsNaN(v) || float.IsInfinity(v); }

        /// <summary>Makes equal models and textures one, and removes those that nothing uses. Nothing looks different afterwards.</summary>
        public static void Clean(File_SMD_Group f, out int models, out int textures)
        {
            MapTools.CheckWritable(f);
            models = f.Models.Count;
            textures = f.TextureLists.Count == 0 ? 0 : f.TextureLists[0].Count;

            // models: number of the first equal one that stays
            var used = new HashSet<int>(f.Lines.Keys.Where(id => !f.IsShared(id)).Select(id => (int)f.GetModelNumber(id)));
            var number = new Dictionary<int, int>();
            var kept = new List<SmdModel>();
            var known = new Dictionary<int, List<int>>(); // length -> places in kept
            for (int i = 0; i < f.Models.Count; i++)
            {
                if (!used.Contains(i)) continue;
                byte[] bin = f.Models[i].Bin;
                List<int> same;
                if (!known.TryGetValue(bin.Length, out same)) known.Add(bin.Length, same = new List<int>());
                int at = same.FindIndex(k => kept[k].Bin.SequenceEqual(bin));
                if (at < 0) { same.Add(kept.Count); at = same.Count - 1; kept.Add(f.Models[i]); }
                number.Add(i, same[at]);
            }
            foreach (ushort id in f.Lines.Keys.ToList())
            {
                int now;
                if (!f.IsShared(id) && number.TryGetValue(f.GetModelNumber(id), out now) && now != f.GetModelNumber(id)) f.Lines[id][File_SMD_Group.OffBin] = (byte)now;
            }
            f.Models.Clear();
            f.Models.AddRange(kept);
            models -= kept.Count;

            // with several lists, or a model that cannot be read, it is not known which textures are free
            if (f.TextureLists.Count == 1 && kept.All(m => SmdEditor.MeshOf(m) != null))
            {
                List<SmdTexture> old = f.TextureLists[0];
                var wanted = new SortedSet<int>(kept.SelectMany(m => SmdEditor.MeshOf(m).Parts).SelectMany(p => p.TextureSlots().Select(s => (int)p.Material[s])).Where(n => n < old.Count));
                var place = new Dictionary<int, byte>();
                var list = new List<SmdTexture>();
                foreach (int n in wanted)
                {
                    int at = list.FindIndex(t => t.ToString() == old[n].ToString() && t.Format == old[n].Format && t.Options.SequenceEqual(old[n].Options));
                    if (at < 0) { at = list.Count; list.Add(old[n]); }
                    place.Add(n, (byte)at);
                }
                if (list.Count != old.Count)
                {
                    foreach (SmdModel model in kept)
                    {
                        SmdMesh mesh = SmdEditor.MeshOf(model).Clone();
                        foreach (SmdPart part in mesh.Parts)
                        {
                            foreach (int slot in part.TextureSlots().ToList())
                            {
                                byte now;
                                if (place.TryGetValue(part.Material[slot], out now)) part.Material[slot] = now;
                            }
                        }
                        model.Bin = mesh.Encode();
                    }
                    old.Clear();
                    old.AddRange(list);
                }
                textures -= list.Count;
            }
            else textures = 0;
            f.ModelsChanged = true;
        }
    }
}

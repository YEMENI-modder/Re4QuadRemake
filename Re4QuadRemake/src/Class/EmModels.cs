using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using OpenTK;
using SHARED_UHD_BIN.EXTRACT;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Enemy models built from [GAME]\BIO4\Em\*.udas, following JADERLINK's enemy list
    /// (data\Enemies_UHD.json: enemy ID -> file with its BIN/TPL pairs). When an ID has no entry or
    /// no readable part this returns null, so the Xfile model is drawn instead.
    /// </summary>
    public static class EmModels
    {
        public sealed class Enemy
        {
            public List<Model3D> Parts = new List<Model3D>();
            public Vector3 Upper, Lower;
            public Anim.EmAnimator Animator = new Anim.EmAnimator();
            internal readonly List<Re4Eff.EnemyEffect> Effects = new List<Re4Eff.EnemyEffect>();
            private int boundsOf = -1;

            /// <summary>Upper / Lower of everything that is shown: the current frame of the animation and what the enemy holds.</summary>
            public void UpdateBounds()
            {
                if (boundsOf == Animator.PoseVersion || Parts.Count == 0) return;
                boundsOf = Animator.PoseVersion;
                for (int i = 0; i < Parts.Count; i++)
                {
                    Vector3 upper, lower;
                    Animator.GetBounds(Parts[i], out upper, out lower);
                    Upper = i == 0 ? upper : Vector3.ComponentMax(Upper, upper);
                    Lower = i == 0 ? lower : Vector3.ComponentMin(Lower, lower);
                }
            }
        }

        private static readonly string ListPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "Enemies_UHD.json");

        // enemy ID -> model file; many IDs share one file, so the models are cached per file
        private static Dictionary<ushort, string> list;
        private static string modelDirectory;
        private static readonly Dictionary<string, Enemy> cache = new Dictionary<string, Enemy>(StringComparer.OrdinalIgnoreCase);

        private static int archiveSegment; // of the enemy being loaded

        public static Enemy GetOrLoad(ushort enemyId, uint flags = 0, byte set = 0)
        {
            if (list == null) LoadList();

            // IDs 0x50-0xEF repeat enemies 0x00-0x4F (the "No Sound" segments of the list),
            // but each one reads its own archive (0x65 -> em65.udas), used by mods for extra skins
            int em = enemyId >> 8;
            int segment = 0;
            if (em >= 0x50 && em < 0xF0 && !list.ContainsKey(enemyId))
            {
                segment = em - em % 0x50;
                enemyId = (ushort)(((em % 0x50) << 8) | (enemyId & 0x00FF));
            }

            string file;
            if (!list.TryGetValue(enemyId, out file) && !list.TryGetValue((ushort)(enemyId | 0x00FF), out file)) return null;
            if (file.Length == 0) return null;

            // one copy of the model per weapon loadout: it has its own pose
            EmWeapons.Loadout loadout = Globals.ShowEnemyWeapons ? EmWeapons.For(enemyId, flags) : Globals.ShowEnemyEffects ? EffectWeaponOnly(EmWeapons.For(enemyId, flags), enemyId, set) : new EmWeapons.Loadout();
            loadout.Segment = segment;
            loadout.Em = enemyId >> 8;
            loadout.SubType = enemyId & 0x00FF;
            if (loadout.Em == 0x2B || loadout.Em == 0x3C) loadout.Key += "|type" + loadout.SubType;
            if (segment != 0) loadout.Key += "|seg" + segment;
            string key = file + loadout.Key;
            if (Globals.ShowEnemyEffects) key += "|eff" + loadout.SubType + "." + set;
            loadout.Set = set;
            int stand = EmSetStand.For(enemyId, set, flags);
            if (stand != 0)
            {
                loadout.StandEntry = stand;
                key += "|set" + stand;
            }

            Enemy enemy;
            if (cache.TryGetValue(key, out enemy))
            {
                if (enemy != null)
                {
                    enemy.Animator.Update(Globals.PlayEnemyAnimation, Globals.EnemyAnimationNumber);
                    enemy.UpdateBounds();
                }
                return enemy;
            }
            if (!ModelLoadBudget.TryStart()) return null;
            try { enemy = Load(file, loadout); }
            catch (Exception ex) { enemy = null; Log(file + ": " + ex.Message); }
            ModelLoadBudget.Done();
            if (enemy != null) enemy.UpdateBounds();
            cache[key] = enemy; // failures are cached too: this is called every frame
            return enemy;
        }

        public static void Clear()
        {
            foreach (Enemy e in cache.Values)
            {
                if (e == null) continue;
                foreach (Model3D m in e.Parts) m.ClearGL();
            }
            cache.Clear();
            list = null;
            effects.Clear();
            EmArchive.Reset();
        }

        private static void LoadList()
        {
            list = new Dictionary<ushort, string>();
            try
            {
                JToken root = JObject.Parse(File.ReadAllText(ListPath))["EnemiesList"];
                modelDirectory = Path.Combine(Path.GetDirectoryName(ListPath), (string)root["Folder"]);
                foreach (JToken item in root["List"])
                {
                    ushort id;
                    if (ushort.TryParse((string)item["HexID"], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out id))
                        list[id] = (string)item["ObjectModel"] ?? "";
                }
            }
            catch (Exception ex) { Log("Enemies_UHD.json: " + ex.Message); }
        }

        private static Enemy Load(string file, EmWeapons.Loadout loadout)
        {
            var archives = new Dictionary<string, EmArchive>(StringComparer.OrdinalIgnoreCase);
            try { return Load(file, loadout, archives); }
            finally { foreach (EmArchive archive in archives.Values) if (archive != null) archive.Close(); }
        }

        private static Enemy Load(string file, EmWeapons.Loadout loadout, Dictionary<string, EmArchive> archives)
        {
            JToken parts = JObject.Parse(File.ReadAllText(Path.Combine(modelDirectory, file)))["ObjectModel"]["UhdModelList"];

            archiveSegment = loadout.Segment;
            var enemy = new Enemy();
            enemy.Animator.SetSubType(loadout.Em, loadout.SubType);
            var tpls = new Dictionary<string, UhdTPL>(StringComparer.OrdinalIgnoreCase);
            foreach (JToken part in parts)
            {
                string binName = (string)part["UhdBinFile"];
                string tplName = (string)part["UhdTplFile"];
                ApplyVariant(loadout.Em, loadout.SubType, ref binName, ref tplName);
                if (string.Equals(binName, loadout.HideBin, StringComparison.OrdinalIgnoreCase)) continue;

                // a missing or unreadable part is skipped, the others are still drawn
                try
                {
                    UhdTPL tpl;
                    if (!tpls.TryGetValue(tplName, out tpl))
                    {
                        using (var s = new MemoryStream(Read(archives, tplName)))
                        {
                            tpls[tplName] = tpl = UhdTplDecoder.Decoder(s, 0, out _, false);
                        }
                    }
                    UhdBIN bin;
                    using (var s = new MemoryStream(Read(archives, binName)))
                    {
                        bin = UhdBinDecoder.Decoder(s, 0, out _, false);
                    }
                    Dictionary<int, int> textures = ItmModels.ResolveMaterialTextures(bin, tpl);
                    LogMissingTextures(binName, bin, tpl, textures);
                    var model = new Model3D(bin, "EM_" + file + "_" + enemy.Parts.Count, textures);
                    if (model.meshes.Count == 0) continue;
                    enemy.Parts.Add(model);
                    // the first part is the body: its archive also holds the motions
                    enemy.Animator.AddMotions(archives[binName.Split('/', '\\')[0]], loadout.StandEntry);
                    // the weapon of the knights is one of these parts: it has bones of the body (left hand) and is already in place
                    enemy.Animator.AddPart(bin, model);
                }
                catch (Exception ex) { Log(file + " " + binName + " / " + tplName + ": " + ex.Message); }
            }
            if (enemy.Parts.Count == 0) return null;

            foreach (EmWeapons.Weapon w in loadout.Skinned)
            {
                try
                {
                    UhdBIN bin;
                    Model3D model = LoadExtra(archives, w, "EM_" + file + loadout.Key + "_" + enemy.Parts.Count, out bin);
                    if (model == null) continue;
                    enemy.Parts.Add(model);
                    enemy.Animator.AddPart(bin, model);
                }
                catch (Exception ex) { Log(file + " accessory " + w.Bin + ": " + ex.Message); }
            }

            foreach (EmWeapons.Weapon w in loadout.Weapons)
            {
                try
                {
                    UhdBIN bin;
                    Model3D model = LoadExtra(archives, w, "EM_" + file + loadout.Key + "_" + enemy.Parts.Count, out bin);
                    if (model == null) continue;
                    enemy.Parts.Add(model);
                    Anim.Mat local = Anim.Mat.Rotation(new Anim.V3(w.RotX, w.RotY, w.RotZ)).At(new Anim.V3(w.X, w.Y, w.Z));
                    enemy.Animator.AddRigid(model, w.Bone, local);
                }
                catch (Exception ex) { Log(file + " weapon " + w.Bin + ": " + ex.Message); }
            }
            if (loadout.IronHelmet)
            {
                Model3D helmet = EmHelmet.Create("EM_" + file + loadout.Key + "_" + enemy.Parts.Count);
                enemy.Parts.Add(helmet);
                enemy.Animator.AddRigid(helmet, 4, Anim.Mat.Identity.At(new Anim.V3(EmHelmet.OffsetX, EmHelmet.OffsetY, EmHelmet.OffsetZ)));
            }
            if (Globals.ShowEnemyEffects) AddEffects(enemy, loadout, archives);
            return enemy;
        }

        /// <summary>Show EFF Enemy without Show Enemy Weapons: a torch belongs to its fire and a weapon to its attack, everything else stays away.</summary>
        private static EmWeapons.Loadout EffectWeaponOnly(EmWeapons.Loadout all, ushort enemyId, byte set)
        {
            var result = new EmWeapons.Loadout();
            var onWeapon = new List<int>();
            int entry;
            bool eyes;
            Re4Eff.EnemyEffects.Of(enemyId >> 8, enemyId & 0xFF, set, all.Held, new List<int>(), onWeapon, out entry, out eyes);
            bool attacks = Globals.EnemyEffectStage == Re4Eff.EnemyEffectStage.Attack
                && Re4Eff.EnemyEffects.OfAction(enemyId >> 8, enemyId & 0xFF, all.Held).Any(x => x.Stage == Re4Eff.EnemyEffectStage.Attack);
            if (all.HeldWeapon == null || (onWeapon.Count == 0 && !attacks)) return result;
            result.Held = all.Held;
            result.HeldWeapon = all.HeldWeapon;
            result.Weapons.Add(all.HeldWeapon);
            result.Key = all.Key + "|fire";
            return result;
        }

        // archive -> its .EFF, null = it has none
        private static readonly Dictionary<EmArchive, Re4Eff.EffLibrary> effects = new Dictionary<EmArchive, Re4Eff.EffLibrary>();

        private static void AddEffects(Enemy enemy, EmWeapons.Loadout loadout, Dictionary<string, EmArchive> archives)
        {
            var onBody = new List<int>();
            var onWeapon = new List<int>();
            int entry;
            bool eyes;
            Re4Eff.EnemyEffects.Of(loadout.Em, loadout.SubType, loadout.Set, loadout.Held, onBody, onWeapon, out entry, out eyes);
            if (eyes) enemy.Effects.Add(new Re4Eff.EnemyEffect { Est = 0x35 });
            List<Re4Eff.EffectCall> actions = Re4Eff.EnemyEffects.OfAction(loadout.Em, loadout.SubType, loadout.Held);
            if (onBody.Count + onWeapon.Count + actions.Count == 0) return;

            string name = "em" + loadout.Em.ToString("x2");
            Re4Eff.EffLibrary library = LibraryOf(archives, name, entry);
            // all ganados share one place in the game (GetEmEffId): the file of another one can be the one in use
            Re4Eff.EffLibrary shared = loadout.Em > 0x10 && loadout.Em <= 0x20 && (library == null || onBody.Concat(onWeapon).Concat(actions.Select(x => x.Est)).Any(e => !library.EstIds.Contains(e))) ? LibraryOf(archives, "em10", 0) : null;
            Func<int, Re4Eff.EffLibrary> of = est => library != null && library.EstIds.Contains(est) ? library : shared != null && shared.EstIds.Contains(est) ? shared : null;

            foreach (int est in onBody) if (of(est) != null) enemy.Effects.Add(new Re4Eff.EnemyEffect { Library = of(est), Est = est });
            EmWeapons.Weapon w = loadout.HeldWeapon;
            Anim.Mat place = w == null ? Anim.Mat.Identity : Anim.Mat.Rotation(new Anim.V3(w.RotX, w.RotY, w.RotZ)).At(new Anim.V3(w.X, w.Y, w.Z));
            foreach (Re4Eff.EffectCall call in actions)
            {
                if (of(call.Est) == null || (call.On == Re4Eff.EffectPlace.Weapon && w == null)) continue;
                enemy.Effects.Add(new Re4Eff.EnemyEffect
                {
                    Library = of(call.Est), Est = call.Est, Stage = call.Stage, On = call.On, Bone = Re4Eff.EnemyEffects.HitBone(loadout.Em),
                    Turn = call.Turn, Turns = actions.Where(x => x.Stage == call.Stage).Max(x => x.Turn) + 1,
                    WeaponBone = call.On == Re4Eff.EffectPlace.Weapon ? w.Bone : -1, WeaponPlace = place
                });
            }
            if (w == null) return;
            foreach (int est in onWeapon) if (of(est) != null) enemy.Effects.Add(new Re4Eff.EnemyEffect { Library = of(est), Est = est, WeaponBone = w.Bone, WeaponPlace = place });
        }

        private static Re4Eff.EffLibrary LibraryOf(Dictionary<string, EmArchive> archives, string name, int entry)
        {
            Re4Eff.EffLibrary library = null;
            try
            {
                byte[] file = Read(archives, name + "/" + name + "_" + entry.ToString("D3") + ".EFF");
                if (!effects.TryGetValue(archives[name], out library)) effects[archives[name]] = library = new Re4Eff.EffLibrary(file);
            }
            catch (Exception ex) { Log(name + " effects: " + ex.Message); }
            return library;
        }

        /// <summary>Body, armor and weapon that the game picks by subtype (em2bSetModel, em3cModelInit).</summary>
        private static void ApplyVariant(int em, int type, ref string bin, ref string tpl)
        {
            if (em == 0x2B && type >= 1 && type <= 3 && bin.EndsWith("_001.BIN", StringComparison.OrdinalIgnoreCase))
            {
                Swap(ref bin, 1 + 3 * type);
                Swap(ref tpl, 3 + 3 * type);
            }
            else if (em == 0x3C)
            {
                bool armor = type == 2 || type == 3, otherWeapon = type == 1 || type == 3;
                if (armor && bin.EndsWith("_001.BIN", StringComparison.OrdinalIgnoreCase)) { Swap(ref bin, 5); Swap(ref tpl, 6); }
                else if (armor && bin.EndsWith("_003.BIN", StringComparison.OrdinalIgnoreCase)) { Swap(ref bin, 7); Swap(ref tpl, 4); }
                else if (otherWeapon && bin.EndsWith("_008.BIN", StringComparison.OrdinalIgnoreCase)) { Swap(ref bin, 10); Swap(ref tpl, 11); }
            }
        }

        /// <summary>"em3c/em3c_001.BIN", 5 -> "em3c/em3c_005.BIN".</summary>
        private static void Swap(ref string name, int entry)
        {
            int start = name.LastIndexOf('_') + 1, end = name.LastIndexOf('.');
            if (start > 0 && end > start) name = name.Substring(0, start) + entry.ToString("D3") + name.Substring(end);
        }

        /// <summary>A part that is not in the model list: weapon or accessory. Null when it is empty.</summary>
        private static Model3D LoadExtra(Dictionary<string, EmArchive> archives, EmWeapons.Weapon w, string key, out UhdBIN bin)
        {
            UhdTPL tpl;
            using (var s = new MemoryStream(Read(archives, w.Tpl))) tpl = UhdTplDecoder.Decoder(s, 0, out _, false);
            using (var s = new MemoryStream(Read(archives, w.Bin))) bin = UhdBinDecoder.Decoder(s, 0, out _, false);

            Dictionary<int, int> textures = ItmModels.ResolveMaterialTextures(bin, tpl);
            LogMissingTextures(w.Bin, bin, tpl, textures);
            var model = new Model3D(bin, key, textures);
            return model.meshes.Count == 0 ? null : model;
        }

        /// <summary>"em10/em10_444.BIN" -> entry 444 of em10.udas.</summary>
        private static byte[] Read(Dictionary<string, EmArchive> archives, string name)
        {
            string archive = name.Split('/', '\\')[0];
            EmArchive files;
            if (!archives.TryGetValue(archive, out files))
            {
                string source = null;
                int number;
                // "em15" in segment 0x50 is em65; fall back to the original when the game has no such file
                if (archiveSegment != 0 && archive.StartsWith("em", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(archive.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out number))
                    source = EmArchive.FindSource(Globals.DirectoryUHDRE4, "em" + (number + archiveSegment).ToString("x2"));
                if (source == null) source = EmArchive.FindSource(Globals.DirectoryUHDRE4, archive);
                files = source == null ? null : EmArchive.Get(source);
                archives[archive] = files;
            }
            if (files == null) throw new FileNotFoundException("BIO4\\Em\\" + archive + ".udas not found or not readable");

            string entry = Path.GetFileNameWithoutExtension(name);
            int index = int.Parse(entry.Substring(entry.LastIndexOf('_') + 1), CultureInfo.InvariantCulture);
            return files.Read(index, Path.GetExtension(name).TrimStart('.'));
        }

        private static void LogMissingTextures(string binName, UhdBIN bin, UhdTPL tpl, Dictionary<int, int> textures)
        {
            var reported = new HashSet<int>();
            for (int im = 0; im < bin.Materials.Length; im++)
            {
                if (textures.ContainsKey(im) || bin.Materials[im] == null || bin.Materials[im].material == null) continue;
                int map = bin.Materials[im].material.diffuse_map;
                if (!reported.Add(map)) continue;
                if (tpl.TplArray == null || map >= tpl.TplArray.Length)
                {
                    Log(binName + ": texture " + map + " is not in the TPL");
                    continue;
                }
                TplInfo info = tpl.TplArray[map];
                string pack = ItmModels.ResolveImagePackHDFile(info.PackID);
                Log(binName + ": texture " + map + " = pack " + info.PackID.ToString("X8") + " image " + info.TextureID
                    + (pack == null ? ", pack file not found" : ", image not loaded from " + pack));
            }
        }

        internal static void Log(string line)
        {
            DevLog.Append(DevLog.Em, line);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// The choices of the ESL bytes 0x05, 0x06 and 0x07 for one enemy, for the property grid drop-downs.
    /// Ganados: an option is listed when the enemy really has the file (checked with EmWeapons), or when
    /// it is a known option without a model. Names of the villager options come from ESL testing.
    /// </summary>
    public static class EmEquip
    {
        private sealed class Option
        {
            public int Value; public string Name;
            public Option(int value, string name) { Value = value; Name = Lang.T(name); }
        }

        private static readonly Dictionary<int, List<KeyValuePair<byte, string>>> cache = new Dictionary<int, List<KeyValuePair<byte, string>>>();
        /// <summary>After the language changed.</summary>
        public static void Clear() { cache.Clear(); }

        /// <param name="enemyId">ESL bytes 0x01 and 0x02.</param>
        /// <param name="offset">5, 6 or 7.</param>
        public static List<KeyValuePair<byte, string>> Options(ushort enemyId, int offset)
        {
            int em = enemyId >> 8;
            if (em >= 0x50 && em < 0xF0) enemyId = (ushort)(((em % 0x50) << 8) | (enemyId & 0x00FF)); // "No Sound" copies

            int key = enemyId * 8 + offset;
            List<KeyValuePair<byte, string>> list;
            if (cache.TryGetValue(key, out list)) return list;

            // one option per group can be chosen; the list is every combination of the groups
            var groups = EmWeaponTables.Get(enemyId) != null ? Ganado(enemyId, offset) : Other(enemyId >> 8, offset);
            var values = new SortedDictionary<int, string>();
            values[0] = "";
            foreach (List<Option> group in groups)
            {
                foreach (var v in new List<KeyValuePair<int, string>>(values))
                {
                    foreach (Option o in group)
                    {
                        values[v.Key | o.Value] = v.Value.Length == 0 ? o.Name : v.Value + " + " + o.Name;
                    }
                }
            }

            list = new List<KeyValuePair<byte, string>>();
            foreach (var v in values)
            {
                string name = v.Value.Length != 0 ? v.Value : (enemyId >> 8) == 0x32 && offset == 7 ? Lang.T("U3 form 1") : Lang.T("Nothing");
                int[] row = EmWeaponTables.Get(enemyId);
                if (v.Key == 0 && offset == 7 && row != null && (row[EmWeaponTables.Forced] & 0x10000000) != 0) name = Lang.T("Default (Chainsaw)");
                list.Add(new KeyValuePair<byte, string>((byte)v.Key, v.Key.ToString("X2") + " : " + name));
            }
            cache[key] = list;
            return list;
        }

        // enemies that are not ganados: these bytes change something that is not drawn here
        private static List<List<Option>> Other(int em, int offset)
        {
            var groups = new List<List<Option>>();
            if (offset != 7) return groups;
            switch (em)
            {
                case 0x22: groups.Add(One(0x40, "Parasite (dog)")); break;
                case 0x28: groups.Add(new List<Option> { new Option(0x20, "Special start state A"), new Option(0x40, "Special start state B") }); break;
                case 0x30: groups.Add(One(0x80, "Parasite")); break;
                case 0x32:
                    // from Player7z. bio4.exe 1.0.6 has the three forms (field D9B: 0, 1, 2) but never reads this byte for em32
                    groups.Add(new List<Option> { new Option(0x40, "U3 form 3"), new Option(0x80, "U3 form 2"),
                        new Option(0xC0, "U3 form 2, changes to form 3 at HP 50%") });
                    break;
                case 0x36: // em36WeakInit
                    groups.Add(One(0x04, "Fixed parasites (else random)"));
                    for (int i = 0; i < 5; i++) groups.Add(One(0x80 >> i, "Parasite " + (i + 1)));
                    break;
            }
            return groups;
        }

        private static List<Option> One(int value, string name)
        {
            return new List<Option> { new Option(value, name) };
        }

        private static List<List<Option>> Ganado(ushort enemyId, int offset)
        {
            int[] row = EmWeaponTables.Get(enemyId);
            int subType = row[0], kind = row[1]; // 0 = villager, 1 = castle, 2 = island
            bool noWeapons = subType == 0x0A || subType == 0x0D || subType == 0x02;
            bool hoods = subType == 0x05 || (subType >= 0x07 && subType <= 0x09);
            bool hats = !noWeapons && !hoods && !(subType >= 0x0E && subType <= 0x18);

            var groups = new List<List<Option>>();
            // "name" null = unknown, the model number is shown. "always" = listed even with no model.
            Action<List<Option>, int, string, bool> add = (group, value, name, always) =>
            {
                string model = NewModel(enemyId, (uint)value << ((offset - 4) * 8));
                if (model == null && !always) return;
                if (kind != 0 && model != null) name = ModelNames(kind, model) ?? name;
                group.Add(new Option(value, name ?? Lang.T("Model") + " " + model));
            };
            Func<List<Option>> newGroup = () => { var g = new List<Option>(); groups.Add(g); return g; };

            if (offset == 5)
            {
                if (hats)
                {
                    var head = newGroup();
                    add(head, 0x01, "Brown cowboy hat", false);
                    add(head, 0x02, "Dark brown cowboy hat", false);
                }
                else foreach (int bit in new[] { 0x01, 0x02 }) add(newGroup(), bit, null, false);

                if ((enemyId >> 8) == 0x20 && subType == 0x16) add(newGroup(), 0x02, "Iron helmet", true);

                var item = newGroup();
                bool megaSalvador = (enemyId >> 8) == 0x20 && subType == 0x16;
                add(item, 0x08, megaSalvador ? "Hammer" : kind == 0 ? "Torch (breathes fire)" : null, false);
                if (kind == 0 && !noWeapons) add(item, 0x20, "Torch (hits)", true);
                add(item, 0x40, "Knife", false);
                if (!noWeapons && kind == 0) add(item, 0x60, "Knife on the back", false);
                add(item, 0x80, "Crossbow", false);
                if (hoods || !hats) add(newGroup(), 0x10, null, false);
            }
            else if (offset == 6)
            {
                if (hats)
                {
                    var head = newGroup();
                    add(head, 0x04, "Blue hat / yellow hijab", false);
                    add(head, 0x08, "Brown cap", false);
                    add(head, 0x40, "Dark hat / blue hijab", false);
                    add(head, 0x80, "Blue cap", false);
                    add(newGroup(), 0x20, "Glasses", false);
                }
                else foreach (int bit in new[] { 0x04, 0x08, 0x20, 0x40, 0x80 }) add(newGroup(), bit, null, false);

                var dynamite = newGroup();
                add(dynamite, 0x02, "Dynamite", false);
                if (dynamite.Count != 0) dynamite.Add(new Option(0x03, "Dynamite (throws)"));
                newGroup().Add(new Option(0x10, "May have a parasite"));
            }
            else
            {
                var weapon = newGroup();
                add(weapon, 0x04, null, false);
                add(weapon, 0x08, kind == 0 ? "Sickle" : kind == 1 ? "Scythe" : null, false);
                add(weapon, 0x10, "Chainsaw", false);
                add(weapon, 0x20, kind == 0 ? "Axe" : null, false);
                add(weapon, 0x40, kind == 0 ? "Bucket" : null, false);
                add(weapon, 0x80, kind == 0 ? "Pitchfork" : "Shield", false);
                if (!noWeapons) newGroup().Add(new Option(0x01, "Left hand"));
            }

            groups.RemoveAll(g => g.Count == 0);
            return groups;
        }

        /// <summary>Castle (1) and island (2) models, from Re4_UHD_Enemies_UDAS_BIN_List.txt. Null when one is unknown.</summary>
        private static string ModelNames(int kind, string models)
        {
            var names = new List<string>();
            foreach (string model in models.Split('/'))
            {
                string name;
                switch (model)
                {
                    case "392": name = "Rocket launcher"; break;
                    case "626": name = "Flail"; break;
                    case "620": name = kind == 1 ? "Torch" : "Big hammer"; break;
                    // castle
                    case "510": name = "Hood"; break;
                    case "511": name = "Full hood"; break;
                    case "521": name = "Neck jewelry A"; break;
                    case "523": name = "Neck jewelry B"; break;
                    case "525": name = "Cape"; break;
                    case "527": name = "Iron mask"; break;
                    case "529": name = "Bull head mask"; break;
                    case "531": name = "Head without hood"; break;
                    case "618": name = "Scythe"; break;
                    // island
                    case "569": name = "Mask"; break;
                    case "571": name = "Headband"; break;
                    case "573": name = "Neck piece"; break;
                    case "575": name = "Body armor"; break;
                    case "587": name = "Full head cover"; break;
                    case "606": name = "Winter hat"; break;
                    case "609": name = "Cap"; break;
                    case "614": name = "Stun rod"; break;
                    case "616": name = "Axe"; break;
                    default: return null;
                }
                names.Add(Lang.T(name));
            }
            return string.Join(" & ", names.ToArray());
        }

        /// <summary>The numbers of the models these flags add to the enemy, null when none.</summary>
        private static string NewModel(ushort enemyId, uint flags)
        {
            var before = Models(EmWeapons.For(enemyId, 0));
            var added = new List<string>();
            foreach (string bin in Models(EmWeapons.For(enemyId, flags)))
            {
                if (before.Contains(bin)) continue;
                string name = Path.GetFileNameWithoutExtension(bin);
                added.Add(name.Substring(name.IndexOf('_') + 1));
            }
            return added.Count == 0 ? null : string.Join("/", added.ToArray());
        }

        private static List<string> Models(EmWeapons.Loadout loadout)
        {
            var list = new List<string>();
            foreach (EmWeapons.Weapon w in loadout.Weapons) list.Add(w.Bin);
            foreach (EmWeapons.Weapon w in loadout.Skinned) list.Add(w.Bin);
            return list;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Re4QuadExtremeEditor.src.Class.Preset;

namespace Re4QuadExtremeEditor.src.JSON
{
    /// <summary>
    /// Loads/saves PresetEntry objects as one .json file per preset under Consts.PresetFilesDiretory
    /// (data\Preset\&lt;Name&gt;.json).
    /// </summary>
    public static class PresetFile
    {
        private static string PathForName(string name)
        {
            string safe = name ?? "";
            foreach (char invalidChar in Path.GetInvalidFileNameChars().Concat("\\/:*?\"<>|"))
            {
                safe = safe.Replace(invalidChar, '_');
            }
            safe = safe.Trim().TrimEnd('.');
            if (safe.Length == 0) safe = "Unnamed";
            return Path.Combine(Consts.PresetFilesDiretory, safe + ".json");
        }

        private static bool SamePath(string a, string b)
        {
            return a != null && b != null
                && string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>True when saving under this name would overwrite the file of a different preset.</summary>
        public static bool NameIsTaken(string name, PresetEntry self)
        {
            string path = PathForName(name);
            return File.Exists(path) && !SamePath(path, self?.FilePath);
        }

        /// <summary>name, or "name (2)", "name (3)"... when it is already used.</summary>
        public static string GetFreeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) name = "Unnamed";
            string result = name;
            for (int i = 2; NameIsTaken(result, null); i++)
            {
                result = name + " (" + i + ")";
            }
            return result;
        }

        /// <summary>Saves the preset under its current name and removes its old file when it was renamed.</summary>
        public static void Save(PresetEntry preset)
        {
            Directory.CreateDirectory(Consts.PresetFilesDiretory);

            string oldPath = preset.FilePath;
            string newPath = PathForName(preset.Name);
            WriteTo(preset, newPath);
            preset.FilePath = newPath;

            if (oldPath != null && !SamePath(oldPath, newPath) && File.Exists(oldPath))
            {
                File.Delete(oldPath);
            }
        }

        /// <summary>Writes the preset to any file (Export). Does not change where the preset itself lives.</summary>
        public static void WriteTo(PresetEntry preset, string path)
        {
            File.WriteAllText(path, JsonConvert.SerializeObject(preset, Formatting.Indented));
        }

        public static void Delete(PresetEntry preset)
        {
            if (preset.FilePath != null && File.Exists(preset.FilePath))
            {
                File.Delete(preset.FilePath);
            }
        }

        /// <summary>Reads one preset file; returns null when it is damaged or is not a preset.</summary>
        public static PresetEntry Read(string path)
        {
            try
            {
                PresetEntry preset = JsonConvert.DeserializeObject<PresetEntry>(File.ReadAllText(path));
                if (preset == null) return null;
                preset.Upgrade();
                if (preset.Objects.Count == 0) return null;
                if (string.IsNullOrWhiteSpace(preset.Name)) preset.Name = Path.GetFileNameWithoutExtension(path);
                return preset;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Loads every saved preset, skipping the unreadable files.</summary>
        public static List<PresetEntry> LoadAll()
        {
            List<PresetEntry> result = new List<PresetEntry>();
            if (!Directory.Exists(Consts.PresetFilesDiretory)) return result;

            foreach (string file in Directory.GetFiles(Consts.PresetFilesDiretory, "*.json"))
            {
                PresetEntry preset = Read(file);
                if (preset == null) continue;
                preset.FilePath = file;
                result.Add(preset);
            }
            return result;
        }
    }
}

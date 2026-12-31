using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>Looks for the Steam copy of Resident Evil 4 UHD (2014) on this computer, in every Steam library.</summary>
    public static class SteamGameFinder
    {
        private const string AppId = "254700", UsualFolder = "Resident Evil 4";

        /// <summary>The game folder (the one with BIO4 in it), null when it is not found.</summary>
        public static string Find() { return FindIn(SteamFolders()); }

        public static string FindIn(IEnumerable<string> steamFolders)
        {
            var libraries = new List<string>();
            foreach (string steam in steamFolders)
            {
                AddFolder(libraries, steam);
                foreach (string list in new[] { Path.Combine(steam, "steamapps", "libraryfolders.vdf"), Path.Combine(steam, "config", "libraryfolders.vdf") })
                {
                    // new files say "path" "D:\\SteamLibrary", old ones "1" "D:\\SteamLibrary"
                    foreach (Match m in Regex.Matches(Read(list), "\"(?:path|\\d+)\"\\s+\"([^\"]+)\"")) AddFolder(libraries, Unescape(m.Groups[1].Value));
                }
            }

            foreach (string library in libraries)
            {
                string apps = Path.Combine(library, "steamapps");
                Match folder = Regex.Match(Read(Path.Combine(apps, "appmanifest_" + AppId + ".acf")), "\"installdir\"\\s+\"([^\"]+)\"");
                foreach (string name in new[] { folder.Success ? Unescape(folder.Groups[1].Value) : null, UsualFolder })
                {
                    if (name == null) continue;
                    try
                    {
                        string game = Path.Combine(apps, "common", name);
                        if (Directory.Exists(Path.Combine(game, "BIO4"))) return game;
                    }
                    catch (ArgumentException) { } // not a legal path
                }
            }
            return null;
        }

        private static IEnumerable<string> SteamFolders()
        {
            var folders = new List<string>();
            AddFolder(folders, FromRegistry(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath"));
            AddFolder(folders, FromRegistry(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"));
            AddFolder(folders, FromRegistry(Registry.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath"));

            // a copied Steam folder, or Wine, has nothing in the registry
            DriveInfo[] drives;
            try { drives = DriveInfo.GetDrives(); } catch (Exception) { drives = new DriveInfo[0]; }
            foreach (DriveInfo drive in drives)
            {
                try { if (!drive.IsReady) continue; } catch (Exception) { continue; }
                foreach (string usual in new[] { @"Program Files (x86)\Steam", @"Program Files\Steam", "Steam", "SteamLibrary", @"Games\Steam", @"Games\SteamLibrary" })
                {
                    AddFolder(folders, Path.Combine(drive.Name, usual));
                }
            }
            return folders;
        }

        private static string FromRegistry(RegistryKey root, string key, string value)
        {
            try { using (RegistryKey k = root.OpenSubKey(key)) return k == null ? null : k.GetValue(value) as string; }
            catch (Exception) { return null; }
        }

        private static void AddFolder(List<string> list, string folder)
        {
            if (string.IsNullOrWhiteSpace(folder)) return;
            folder = folder.Replace('/', Path.DirectorySeparatorChar);
            if (Directory.Exists(folder) && !list.Contains(folder, StringComparer.OrdinalIgnoreCase)) list.Add(folder);
        }

        private static string Unescape(string text) { return text.Replace(@"\\", @"\"); }

        private static string Read(string file)
        {
            try { return File.Exists(file) ? File.ReadAllText(file) : ""; }
            catch (Exception) { return ""; }
        }
    }
}

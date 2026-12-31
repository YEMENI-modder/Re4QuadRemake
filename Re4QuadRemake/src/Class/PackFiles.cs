using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Texture packs that are not in BIO4\ImagePackHD: the DLL of Raz0r and the SideLoad of Player7z read them from their own folders.
    /// Only used for what the ImagePackHD folder does not have.
    /// </summary>
    internal static class PackFiles
    {
        private const uint RoomPacks = 0x44000000; // 4400XXXX = the pack of room rXXX

        private static string loadingRoom, foldersFor;
        private static List<string> folders;

        /// <summary>The room whose model is being read; it is not the selected room yet.</summary>
        public static void SetRoom(string roomKey) { loadingRoom = roomKey; }

        public static string Room { get { return DataBase.SelectedRoom != null ? DataBase.SelectedRoom.GetRoomInfo.RoomKey : loadingRoom; } }

        /// <summary>Every file with this pack number: the one of ImagePackHD first, then the other folders.</summary>
        public static IEnumerable<string> All(uint packId)
        {
            string main = ItmModels.ResolveImagePackHDFile(packId);
            if (main != null) yield return main;
            foreach (string file in Fallbacks(packId))
                if (!string.Equals(file, main, StringComparison.OrdinalIgnoreCase)) yield return file;
        }

        /// <summary>
        /// FILES\STAGE\rXXX\TEXTURE, BIO4\SideLoad\Textures\rXXX, FILES\STAGE\MAIN\TEXTURE, BIO4\SideLoad\Textures\Global and the folders in them.
        /// .pack, .pack.yz2, .yz2 and the .lfs of each, which is read as it is.
        /// </summary>
        public static IEnumerable<string> Fallbacks(uint packId)
        {
            string own = (packId & 0xFFFF0000) == RoomPacks ? "r" + (packId & 0xFFFF).ToString("x3") : null;
            foreach (string folder in Folders(own))
            {
                string file = Re4LfsConverter.FindPackOrLfs(folder, packId.ToString("X8"), ItmModels.FindFileCaseInsensitive);
                if (file != null) yield return file;
            }
        }

        public static void Forget() { foldersFor = null; }

        private static List<string> Folders(string ownRoom)
        {
            string game = Globals.DirectoryUHDRE4, room = Room;
            string key = game + "|" + room + "|" + ownRoom;
            if (foldersFor == key) return folders;

            var found = new List<string>();
            if (!string.IsNullOrEmpty(game) && Directory.Exists(game))
            {
                string stage = Down(game, "FILES", "STAGE"), sideLoad = Down(game, "BIO4", "SideLoad", "Textures");
                foreach (string r in new[] { ownRoom, room }.Where(r => !string.IsNullOrEmpty(r)).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    Add(found, Down(stage, r, "TEXTURE"));
                    Add(found, Down(sideLoad, r));
                }
                Add(found, Down(stage, "MAIN", "TEXTURE"));
                Add(found, Down(sideLoad, "Global"));
            }
            foldersFor = key;
            folders = found;
            return found;
        }

        private static string Down(string folder, params string[] names)
        {
            foreach (string name in names)
            {
                if (folder == null) return null;
                folder = ItmModels.FindDirectoryCaseInsensitive(folder, name);
            }
            return folder;
        }

        private static void Add(List<string> list, string folder)
        {
            if (folder == null) return;
            list.Add(folder);
            try { list.AddRange(Directory.GetDirectories(folder, "*", SearchOption.AllDirectories).OrderBy(d => d, StringComparer.OrdinalIgnoreCase)); }
            catch (Exception) { }
        }
    }
}

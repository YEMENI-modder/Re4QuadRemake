using System.Collections.Generic;
using System.Linq;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// The motions of em34.udas: Mendez (type 0), Salazar (1) and the cloaked Verdugo (2 and 3) share one file, but each has its own bones.
    /// Entries 13 to 20 are in the file of the game (7 motions). RE4 EM34 Fix adds 21 to 30 (17 motions). When each one plays is from
    /// the enemy code of the game (em34_R0_Init, cEm34::move) and of that fix.
    /// </summary>
    public static class Em34Motions
    {
        public sealed class Info
        {
            public int Entry, Body;
            public string Name, When; // English, shown with Lang.T
        }

        private const string Wait = "Waits until it notices the player: 8 m away, 20 m with a straight path, or when it is hit.";
        private const string Walk = "Walks to the player.";
        private const string Pain = "After a strong weapon, or when the damage adds up to 20% of the HP.";
        private const string Death = "HP is 0. The body stays a moment and fades out.";

        private static readonly Info[] All =
        {
            I(13, 0, "Standing", Wait), I(14, 0, "Walk", Walk),
            I(21, 0, "Attack A", "The player is closer than 2 m. Power 500."), I(22, 0, "Attack B", "The player is closer than 2 m. Power 500."),
            I(23, 0, "Damage", Pain), I(24, 0, "Death", Death),
            I(16, 1, "Standing", Wait), I(15, 1, "Walk", Walk),
            I(17, 1, "Attack", "The player is closer than 1.1 m. Power 200 with the fix, 9999 in the original game and only below 500 HP."),
            I(29, 1, "Damage", "After every hit, at most once in 4 seconds."), I(30, 1, "Death", Death),
            I(19, 2, "Standing", Wait), I(20, 2, "Walk", Walk),
            I(25, 2, "Attack A", "The long one: the player is closer than 2.5 m. Power 400."), I(26, 2, "Attack B", "The player is closer than 2 m. Power 400."),
            I(27, 2, "Damage", Pain), I(28, 2, "Death", Death),
        };

        private static Info I(int entry, int body, string name, string when) { return new Info { Entry = entry, Body = body, Name = name, When = when }; }
        private static int BodyOf(int subType) { return subType == 1 ? 1 : subType == 2 || subType == 3 ? 2 : 0; }

        /// <summary>Only the motions made for that body, for the old and the fixed file. Entries nobody knows are kept.</summary>
        public static List<int> Of(List<int> files, int subType)
        {
            if (subType < 0) return files;
            var own = All.Where(m => m.Body == BodyOf(subType)).Select(m => m.Entry).Where(files.Contains).ToList();
            own.AddRange(files.Where(f => All.All(m => m.Entry != f)));
            return own;
        }

        public static Info Find(int entry, int subType) { return All.FirstOrDefault(m => m.Entry == entry && m.Body == BodyOf(subType)); }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    // Finds the entries that the game would never use or would show wrong. The rules are the ones of the game code (1.0.6):
    // CameraControl::areaHitCheck / switchCamera / CutCall and area_hit_p3 / area_hit_pN.
    public partial class File_CAM_Group
    {
        public const byte TriggerNormal = 0x01, TriggerBattle = 0x02, TriggerEvent = 0x04, TriggerAhead = 0x20;
        // Type 6 is put in a buffer of the game (CameraMotionBuffer, 1088 bytes, then CamBSpline that nobody uses meanwhile): 60 + 168 bytes for
        // each keyframe. From the 12th on it writes over the camera that the game is working with.
        private const int AnimationKeyframeLimit = 11;
        private const int RailKeyframeLimit = 26; // the spline buffers of the game for Types 2, 3 and 4

        /// <summary>The problems of an entry, or null when there are none.</summary>
        public string Check(ushort zoneId)
        {
            CamZoneRecord z;
            if (!Zones.TryGetValue(zoneId, out z)) return null;
            CamCameraRecord c = null;
            if (z.CameraIndex >= 0) Cameras.TryGetValue((ushort)z.CameraIndex, out c);

            var found = new List<string>();
            Action<eLang, object> add = (key, value) => found.Add(string.Format(Lang.GetText(key), value));

            if (c == null) add(eLang.CamCheck_NoCamera, null);
            if ((z.Unk051 & 1) == 0) add(eLang.CamCheck_NotActive, null);

            bool walkIn = (z.Subtype & TriggerEvent) == 0;
            if (!walkIn && (z.Subtype & ~(TriggerEvent | 0x10 | 0x80)) != 0) // Once and Keep Lights also count for events
                add(eLang.CamCheck_EventAlone, null);
            if (walkIn)
            {
                if ((z.Subtype & (TriggerNormal | TriggerBattle | TriggerAhead)) == 0) add(eLang.CamCheck_NoTrigger, null);
                if ((z.Unk055[CharacterIndex] & 0x7F) == 0) add(eLang.CamCheck_NoCharacter, null);
                if (z.Points.Count < 3) add(eLang.CamCheck_Points, null);
                else if (!CornerOrderFits(z)) add(eLang.CamCheck_CornerOrder, null);
                if (!(z.Height > 0)) add(eLang.CamCheck_Height, null);
            }

            if (c != null)
            {
                if (Cameras.Values.Any(o => o != c && o.CamId == c.CamId)) add(eLang.CamCheck_SameId, c.CamId);
                if (c.CamType > 8) add(eLang.CamCheck_Type, null);
                if (c.Positions.Count == 0) add(eLang.CamCheck_NoKeyframes, null);
                if (c.CamType == 8 && c.Positions.Count != 24) add(eLang.CamCheck_ShoulderKeys, c.Positions.Count);
                if (c.CamType >= 2 && c.CamType <= 4 && c.Positions.Count > RailKeyframeLimit) add(eLang.CamCheck_RailKeys, RailKeyframeLimit);
                if (c.CamType == 6 && c.Positions.Count > AnimationKeyframeLimit) found.Add(Lang.T("More than {0} keyframes in a Type 6 camera crash the game", AnimationKeyframeLimit));
                if (c.CamType == 6 && c.Positions.Count > 1 && !SpeedsFit(c)) add(eLang.CamCheck_Speed, null);
                if (c.CamType != 8)
                {
                    int bad = c.Fov.FindIndex(f => !(f > 0f && f < 180f));
                    if (bad >= 0) add(eLang.CamCheck_Fov, bad + 1);
                    // the target of Types 1 and 3 is the player
                    bad = c.CamType == 1 || c.CamType == 3 ? -1 : Enumerable.Range(0, Math.Min(c.Positions.Count, c.Targets.Count)).Where(i => Same(c.Positions[i], c.Targets[i])).DefaultIfEmpty(-1).First();
                    if (bad >= 0) add(eLang.CamCheck_SameTarget, bad + 1);
                }
            }
            return found.Count == 0 ? null : string.Join("; ", found);
        }

        /// <summary>One line for each entry with a problem, or null.</summary>
        public string CheckAll()
        {
            List<string> lines = Zones.Keys.OrderBy(k => k).Select(k => new { Entry = k + 1, Text = Check(k) }).Where(o => o.Text != null)
                .Select(o => "#" + o.Entry + ": " + o.Text).ToList();
            if (lines.Count == 0) return null;
            const int shown = 12;
            if (lines.Count > shown) { lines = lines.Take(shown).Concat(new[] { "... +" + (lines.Count - shown) }).ToList(); }
            return string.Join("\n", lines);
        }

        private static bool Same(CamVector a, CamVector b) { return a.X == b.X && a.Y == b.Y && a.Z == b.Z; }

        private static bool SpeedsFit(CamCameraRecord c)
        {
            if (c.TimeFrames.Count != c.Positions.Count || c.TimeFrames[0] != 0) return false;
            return Enumerable.Range(1, c.TimeFrames.Count - 1).All(i => c.TimeFrames[i] > c.TimeFrames[i - 1]);
        }

        /// <summary>
        /// Zones with 3 or 4 corners only work when the corners go round in one direction: the game asks for the side of the lines
        /// that meet at corners 2 and 4. Zones with 5 and more work in both directions.
        /// </summary>
        public static bool CornerOrderFits(CamZoneRecord z)
        {
            int n = z.Points.Count;
            if (n < 3 || n >= 5) return true;
            float x = z.Points.Average(p => p.X), y = z.Points.Average(p => p.Z);
            for (int i = 1; i < 5; i += 2)
            {
                CamVector corner = z.Points[i % n], before = z.Points[(n + i % n - 1) % n], after = z.Points[(i % n + 1) % n];
                double bx = x - corner.X, bz = y - corner.Z;
                if ((before.Z - corner.Z) * bx - (before.X - corner.X) * bz > 0) return false;
                if ((after.Z - corner.Z) * bx - (after.X - corner.X) * bz < 0) return false;
            }
            return true;
        }

        private bool ReturnCornerOrderValue(ushort ID) { return !CanUseZ(Zones, ID) || CornerOrderFits(Zones[ID]); }

        /// <summary>True = turns the corners around when the game needs it; there is nothing to do for false.</summary>
        private void SetCornerOrderValue(ushort ID, bool value)
        {
            if (!value || !CanUseZ(Zones, ID) || CornerOrderFits(Zones[ID])) return;
            CamZoneRecord z = Zones[ID];
            z.Points.Reverse();
            if (!CornerOrderFits(z)) { z.Points.Reverse(); return; } // not a plain shape, the order is not the reason
            z.SelectedPoint = z.Points.Count - 1 - Math.Min(z.SelectedPoint, z.Points.Count - 1);
        }

        private string ReturnCheckValue(ushort ID) { return Check(ID); }

        private string ReturnCameraCheckValue(ushort nodeID)
        {
            int entry = EntryOfCamNode(nodeID);
            return entry < 0 ? null : Check((ushort)entry);
        }
    }
}

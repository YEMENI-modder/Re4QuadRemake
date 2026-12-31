using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.Files;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Play Type 09 / 0D Motions: what the program of the game does to the objects of a map. Three sources:
    ///  - data\SmdMotions.json: doors, shelves, lifts, traps... The game has no file for them, every room has its own code.
    ///    The table was recorded by running those functions of bio4.exe (1.0.6), one value per frame at 30 fps.
    ///  - the motion inside the SMD (MotionID, +0x26), see SmdAnimator.
    ///  - Mode 1 / 2 of the SMX record (rotation, swing).
    /// Only a preview, nothing in the file changes.
    /// </summary>
    public static class SmdMotion
    {
        private const double FramesPerSecond = 30.0;
        private const float LongestWay = 900f;
        private const double Rest = 30.0; // frames between two motions of an object

        /// <summary>Where an object is now, game units and radians. Part is the movement of its first bone, before everything else.</summary>
        public struct Place
        {
            public Vector3 Position, Angles, Scale;
            public Matrix4 Part;
        }

        /// <summary>One value of an object over the time of a motion.</summary>
        private sealed class Track
        {
            public int Channel; // 0-2 position, 3-5 angle, 6-8 scale, 9-11 / 12-14 position / angle of the first bone
            // 0 added to its own value, 1 the value itself, 2 share of the way that is left to End,
            // 3 added until it reaches End (goes on at the last speed), 4 its own value before frame End, then the value itself
            public int Kind;
            public float End;
            public float[] Frames, Values;

            /// <summary>Kind 3: the frame that reaches End. The others: the last frame.</summary>
            public double Length(float own)
            {
                int last = Frames.Length - 1;
                if (Kind != 3 || last < 1) return Frames[last];
                float way = End - own;
                if (way * Values[last] <= 0f) return 1;
                for (int i = 1; i <= last; i++)
                {
                    if (Math.Abs(Values[i]) >= Math.Abs(way)) return Frames[i];
                }
                return Math.Min(LongestWay, Frames[last] + (way - Values[last]) / Speed);
            }

            private float Speed { get { int i = Frames.Length - 1; return (Values[i] - Values[i - 1]) / (Frames[i] - Frames[i - 1]); } }

            public float At(double frame, float own)
            {
                if (Kind == 4 && frame < End) return own;
                float v = Values[Values.Length - 1];
                if (Kind == 3 && frame > Frames[Frames.Length - 1]) v += Speed * (float)(frame - Frames[Frames.Length - 1]);
                else if (frame <= Frames[0]) v = Values[0];
                else
                {
                    for (int i = 1; i < Frames.Length; i++)
                    {
                        if (frame >= Frames[i]) continue;
                        float k = (float)((frame - Frames[i - 1]) / (Frames[i] - Frames[i - 1]));
                        v = Values[i - 1] + (Values[i] - Values[i - 1]) * k;
                        break;
                    }
                }
                if (Kind == 0) return own + v;
                if (Kind == 1 || Kind == 4) return v;
                if (Kind == 2) return End + (own - End) * v;
                return Values[Values.Length - 1] >= 0f ? Math.Min(own + v, End) : Math.Max(own + v, End);
            }
        }

        private sealed class Clip
        {
            public string Name;
            public double Length;
            public List<Track> Tracks;

            public double LengthFor(Place p)
            {
                return Tracks.Where(t => t.Kind == 3).Select(t => t.Length(t.Channel < 3 ? p.Position[t.Channel] : t.Channel < 6 ? p.Angles[t.Channel - 3] : t.Channel < 9 ? p.Scale[t.Channel - 6] : 0f)).Concat(new[] { Length }).Max();
            }
        }

        private static readonly Stopwatch clock = Stopwatch.StartNew();
        private static Dictionary<int, Dictionary<int, List<Clip>>> rooms; // room -> work number (SMX ID) -> its motions

        /// <summary>Game frames since the option was turned on.</summary>
        public static double Now { get { return clock.Elapsed.TotalSeconds * FramesPerSecond; } }

        public static void Restart() { clock.Restart(); }

        public static bool HasClips(int room, int workNo)
        {
            Load();
            Dictionary<int, List<Clip>> objects;
            return rooms.TryGetValue(room, out objects) && objects.ContainsKey(workNo);
        }

        /// <summary>The motions of the room code, one after the other with a rest between them. False when the object has none.</summary>
        public static bool TryRoomCode(int room, int workNo, double frame, ref Place place)
        {
            if (!HasClips(room, workNo)) return false;
            List<Clip> clips = rooms[room][workNo];
            Place own = place;
            frame %= clips.Sum(c => c.LengthFor(own) + Rest);
            foreach (Clip clip in clips)
            {
                double length = clip.LengthFor(own) + Rest;
                if (frame >= length) { frame -= length; continue; }
                Vector3 partMove = Vector3.Zero, partAngles = Vector3.Zero;
                foreach (Track t in clip.Tracks)
                {
                    int axis = t.Channel % 3;
                    switch (t.Channel / 3)
                    {
                        case 0: place.Position[axis] = t.At(frame, place.Position[axis]); break;
                        case 1: place.Angles[axis] = t.At(frame, place.Angles[axis]); break;
                        case 2: place.Scale[axis] = t.At(frame, place.Scale[axis]); break;
                        case 3: partMove[axis] = t.At(frame, 0f); break;
                        case 4: partAngles[axis] = t.At(frame, 0f); break;
                    }
                }
                place.Part = Rotation(partAngles) * Matrix4.CreateTranslation(partMove);
                break;
            }
            return true;
        }

        /// <summary>cObjScr::moveRotate / moveSwingRot. The record is the one of the SMX file.</summary>
        public static bool TrySmx(byte[] record, double frame, ref Place place)
        {
            if (record == null || record.Length < 0x44) return false;
            Func<int, float> f = at => { float v = BitConverter.ToSingle(record, at); return float.IsNaN(v) || float.IsInfinity(v) ? 0f : v; };
            if (record[1] == 1)
            {
                Vector3 turn = Vector3.Zero;
                for (int i = 0; i < 3; i++) turn[i] = (float)(f(0x10 + 4 * i) * frame % (Math.PI * 2));
                if (f(0x10) == 0 && f(0x14) == 0 && f(0x18) == 0) return false;
                if ((record[0x1C] & 1) != 0) place.Part = Rotation(turn); // the bone turns, not the object
                else place.Angles += turn;
                return true;
            }
            if (record[1] != 2) return false;
            double time = f(0x1C) + frame;
            place.Angles.X += (float)Math.Sin(time * f(0x28) + f(0x20)) * f(0x24);
            place.Angles.Y += (float)Math.Sin(time * f(0x34) + f(0x2C)) * f(0x30);
            place.Angles.Z += (float)Math.Sin(time * f(0x18) + f(0x10)) * f(0x14);
            return true;
        }

        /// <summary>X, then Y, then Z, as the game and the rest of the editor do it.</summary>
        public static Matrix4 Rotation(Vector3 a)
        {
            return Matrix4.CreateRotationX(a.X) * Matrix4.CreateRotationY(a.Y) * Matrix4.CreateRotationZ(a.Z);
        }

        private static void Load()
        {
            if (rooms != null) return;
            rooms = new Dictionary<int, Dictionary<int, List<Clip>>>();
            try
            {
                JObject root = JObject.Parse(File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "SmdMotions.json")));
                foreach (var room in (JObject)root["Rooms"])
                {
                    var objects = rooms[Convert.ToInt32(room.Key.Substring(1), 16)] = new Dictionary<int, List<Clip>>();
                    foreach (JToken motion in room.Value)
                    {
                        foreach (var target in (JObject)motion["Objects"])
                        {
                            int id = Convert.ToInt32(target.Key, 16);
                            List<Clip> clips;
                            if (!objects.TryGetValue(id, out clips)) objects[id] = clips = new List<Clip>();
                            clips.Add(new Clip
                            {
                                Name = (string)motion["Code"],
                                Length = (double)motion["Frames"],
                                Tracks = target.Value.Select(t => new Track
                                {
                                    Channel = (int)t[0], Kind = (int)t[1], End = (float)t[2],
                                    Frames = t[3].Select(x => (float)x).ToArray(), Values = t[4].Select(x => (float)x).ToArray()
                                }).ToList()
                            });
                        }
                    }
                }
            }
            catch (Exception ex) { DevLog.Append(DevLog.Em, "SmdMotions.json: " + ex.Message); } // without the table only the motions inside the files play
        }
    }
}

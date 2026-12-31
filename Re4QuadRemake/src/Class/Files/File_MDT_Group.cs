using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>
    /// MDT file: the messages of a room, by number, in up to 8 languages. AEV, ITA, AVL and SLD name them by this number.
    /// A file that starts with 6 has 8 offsets (6 in old files) to one table for each language; any other is one table.
    /// Table: magic, count, offsets from the table, then the messages. The byte arrays of messages are never changed, only replaced.
    /// </summary>
    public class File_MDT_Group
    {
        public const int MaxMessages = 1000;

        /// <summary>English names, shown through Lang.T. The order of the file (MesData.m_language).</summary>
        public static readonly string[] LanguageNames = { "Japanese", "English", "French", "German", "Italian", "Spanish", "Chinese", "Chinese" };

        public class Language
        {
            public int Index;
            public uint Magic;
            public uint Offset;
            public byte[] Raw = new byte[0];                          // the table as it was in the file
            public byte[][] Original = new byte[0][];
            public List<byte[]> Messages;                             // null = missing or not readable, only copied

            public bool Changed { get { return Messages != null && !Messages.SequenceEqual(Original); } } // compares the arrays by reference
        }

        public List<Language> Languages { get; } = new List<Language>();
        private byte[] source;
        private bool single;

        public NodeDisplayMethods DisplayMethods { get; }
        public NodeMoveMethods MoveMethods { get; }
        public NodeChangeAmountMethods ChangeAmountMethods { get; }

        public File_MDT_Group()
        {
            DisplayMethods = new NodeDisplayMethods { GetNodeText = GetNodeText, GetNodeColor = GetNodeColor };
            MoveMethods = Utils.GetMoveMethodNull();
            ChangeAmountMethods = new NodeChangeAmountMethods { AddNewLineID = () => Add(null), RemoveLineID = Remove };
        }

        // ===== messages =====

        public IEnumerable<Language> Readable { get { return Languages.Where(l => l.Messages != null); } }

        /// <summary>The languages that can be shown and written: Japanese and Chinese use another font, the same codes are other characters there.</summary>
        public IEnumerable<Language> Western { get { return Readable.Where(l => l.Index >= 1 && l.Index <= 5); } }

        public int Count { get { return Readable.Select(l => l.Messages.Count).DefaultIfEmpty(0).Max(); } }

        /// <summary>The language of the lists: the one chosen in the MDT Editor, else English, else the first one.</summary>
        public Language Shown
        {
            get
            {
                int wanted = Globals.BackupConfigs == null ? 1 : Globals.BackupConfigs.MdtLanguage;
                return Western.FirstOrDefault(l => l.Index == wanted && l.Messages.Count > 0) ?? Western.FirstOrDefault(l => l.Index == 1 && l.Messages.Count > 0) ?? Western.FirstOrDefault();
            }
        }

        /// <summary>Null when this language has no message with the number.</summary>
        public static byte[] Get(Language language, int number)
        {
            return language != null && language.Messages != null && number >= 0 && number < language.Messages.Count ? language.Messages[number] : null;
        }

        /// <summary>Languages can have less messages than others: the missing ones before it become empty.</summary>
        public static void Set(Language language, int number, byte[] message)
        {
            while (language.Messages.Count <= number) language.Messages.Add(MdtText.Empty);
            language.Messages[number] = message;
        }

        /// <summary>A new message at the end, the same number in every language.</summary>
        /// <param name="like">Number of the message to copy, null = empty.</param>
        public ushort Add(int? like)
        {
            int number = Count;
            foreach (Language language in Readable) Set(language, number, (like == null ? null : Get(language, like.Value)) ?? MdtText.Empty);
            return (ushort)number;
        }

        /// <summary>The messages after it get a number less.</summary>
        public void Remove(ushort number)
        {
            foreach (Language language in Readable) if (number < language.Messages.Count) language.Messages.RemoveAt(number);
        }

        /// <summary>Only its text: the numbers of the others stay.</summary>
        public void Empty(ushort number)
        {
            foreach (Language language in Readable) if (number < language.Messages.Count) language.Messages[number] = MdtText.Empty;
        }

        /// <summary>For lists of messages: "Cans and jars, all...".</summary>
        public string Label(int number)
        {
            Language shown = Shown;
            byte[] message = Get(shown, number);
            if (message != null) return MdtText.Short(message, 70);
            return number < Count ? Lang.T("(not in this language)") : Lang.T("(not in the MDT)");
        }

        private string GetNodeText(ushort number) { return number.ToString("X2") + " - " + Label(number); }

        private Color GetNodeColor(ushort number) { return Globals.NodeColorMDT; }

        // ===== file =====

        /// <summary>A file for a room that has none: every language, one empty message.</summary>
        public static File_MDT_Group New()
        {
            var file = new File_MDT_Group { source = null };
            for (int i = 0; i < LanguageNames.Length; i++) file.Languages.Add(new Language { Index = i, Offset = 1, Messages = new List<byte[]> { MdtText.Empty } });
            return file;
        }

        public static File_MDT_Group Load(FileStream stream, FileInfo info)
        {
            var data = new byte[info.Length];
            int read = 0;
            while (read < data.Length)
            {
                int n = stream.Read(data, read, data.Length - read);
                if (n <= 0) break;
                read += n;
            }

            var file = new File_MDT_Group { source = data, single = data.Length < 4 || U32(data, 0) != 6 };
            if (file.single)
            {
                var only = new Language { Index = 1, Raw = data };
                if (!ReadTable(only)) throw new InvalidDataException(Lang.T("This is not an MDT file of the PC version (UHD)."));
                file.Languages.Add(only);
                return file;
            }

            if (data.Length < 0x1C) throw new InvalidDataException(Lang.T("This is not an MDT file of the PC version (UHD)."));
            var offsets = Enumerable.Range(0, 6).Select(i => U32(data, 4 + 4 * i)).ToList();
            uint first = offsets.Where(o => o != 0).DefaultIfEmpty(0u).Min();
            if (first >= 0x24 && data.Length >= 0x24) { offsets.Add(U32(data, 0x1C)); offsets.Add(U32(data, 0x20)); } // old files have no Chinese
            for (int i = 0; i < offsets.Count; i++)
            {
                uint start = offsets[i];
                var language = new Language { Index = i, Offset = start };
                file.Languages.Add(language);
                if (start == 0 || start >= data.Length) continue;
                uint end = offsets.Where(o => o > start && o < data.Length).DefaultIfEmpty((uint)data.Length).Min();
                language.Raw = data.Skip((int)start).Take((int)(end - start)).ToArray();
                ReadTable(language);
            }
            if (!file.Western.Any()) throw new InvalidDataException(Lang.T("This is not an MDT file of the PC version (UHD)."));
            return file;
        }

        private static uint U32(byte[] data, int offset) { return BitConverter.ToUInt32(data, offset); }

        /// <summary>False for a table that is cut or holds something else: it is saved as it was.</summary>
        private static bool ReadTable(Language language)
        {
            byte[] raw = language.Raw;
            if (raw.Length < 8) return false;
            uint count = U32(raw, 4);
            if (count > MaxMessages * 4 || 8 + 4L * count > raw.Length) return false;
            uint[] offsets = Enumerable.Range(0, (int)count).Select(i => U32(raw, 8 + 4 * i)).ToArray();
            if (offsets.Any(o => o < 8 + 4 * count || o >= raw.Length)) return false;

            language.Magic = U32(raw, 0);
            // two messages can share a text, and the order can be another one
            language.Original = offsets.Select(o => MdtText.Trim(raw, (int)o, (int)offsets.Where(n => n > o).DefaultIfEmpty((uint)raw.Length).Min())).ToArray();
            language.Messages = language.Original.ToList();
            return true;
        }

        private static byte[] WriteTable(Language language)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(language.Magic);
                writer.Write(language.Messages.Count);
                uint offset = 8 + 4 * (uint)language.Messages.Count;
                foreach (byte[] message in language.Messages) { writer.Write(offset); offset += (uint)message.Length; }
                foreach (byte[] message in language.Messages) writer.Write(message);
                return stream.ToArray();
            }
        }

        /// <summary>What was not changed stays byte by byte the same.</summary>
        public byte[] ToBytes()
        {
            if (source != null && !Languages.Any(l => l.Changed)) return source;
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                if (single)
                {
                    writer.Write(WriteTable(Languages[0]));
                    while (stream.Position % 0x10 != 0) writer.Write((byte)0);
                    return stream.ToArray();
                }

                writer.Write(6u);
                foreach (Language language in Languages) writer.Write(0u);
                for (int i = 0; i < Languages.Count; i++)
                {
                    Language language = Languages[i];
                    if (language.Offset == 0) continue; // not in this file
                    while (stream.Position % 4 != 0) writer.Write((byte)0);
                    uint start = (uint)stream.Position;
                    if (language.Changed || source == null) { writer.Write(WriteTable(language)); writer.Write(new byte[0x18]); } // the gap of the original files
                    else writer.Write(language.Raw.Length < 8 ? new byte[8] : language.Raw);
                    stream.Position = 4 + 4 * i;
                    writer.Write(start);
                    stream.Position = stream.Length;
                }
                return stream.ToArray();
            }
        }

        public void Save(Stream stream)
        {
            byte[] data = ToBytes();
            stream.Write(data, 0, data.Length);
        }

        // ===== the MDT Editor works on a copy =====

        public File_MDT_Group Copy()
        {
            var copy = new File_MDT_Group { source = source, single = single };
            foreach (Language l in Languages)
                copy.Languages.Add(new Language { Index = l.Index, Magic = l.Magic, Offset = l.Offset, Raw = l.Raw, Original = l.Original, Messages = l.Messages == null ? null : l.Messages.ToList() });
            return copy;
        }

        public bool SameMessages(File_MDT_Group other)
        {
            return Languages.Zip(other.Languages, (a, b) => a.Messages == null
                || a.Messages.Count == b.Messages.Count && a.Messages.Zip(b.Messages, (x, y) => x.SequenceEqual(y)).All(same => same)).All(same => same);
        }

        /// <summary>Takes the messages of an edited copy.</summary>
        public void TakeFrom(File_MDT_Group edited)
        {
            for (int i = 0; i < Languages.Count; i++)
            {
                if (Languages[i].Messages == null) continue;
                Languages[i].Messages.Clear();
                Languages[i].Messages.AddRange(edited.Languages[i].Messages);
            }
        }
    }
}

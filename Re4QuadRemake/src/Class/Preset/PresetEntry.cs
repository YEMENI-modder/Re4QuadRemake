using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;

namespace Re4QuadExtremeEditor.src.Class.Preset
{
    /// <summary>One changed byte of an old (format 1) preset. Only read, never written anymore.</summary>
    public class PresetByteChange
    {
        public int ByteOffset;
        public string FlagName;
        public string NewValue; // two-character hex, e.g. "FF"
    }

    /// <summary>Link from one RTP route point to another point of the same preset.</summary>
    public class PresetRouteLink
    {
        public int Target; // SourceIndex of the other point
        public ushort Distance;
    }

    /// <summary>One saved object of a preset: the complete raw line of an AEV / ITA / ESL / ... entry.</summary>
    public class PresetObject
    {
        /// <summary>GroupType name, e.g. "AEV".</summary>
        public string FileFormat;

        /// <summary>
        /// Layout of the line inside that format (see PresetService.VariantOf), e.g. "UHD" / "Classic", or "V1" / "V8" for AVL.
        /// Empty when the format has only one layout, or when it is unknown (old presets).
        /// </summary>
        public string Variant;

        /// <summary>What the object was called in the tree when it was saved. Only shown to the user.</summary>
        public string Label;

        /// <summary>
        /// The number other files use to point at this object (ESL slot, ETS_ID, AEV / ITA index), or -1.
        /// Used to fix the links between the objects of one preset, because they get new numbers when added.
        /// </summary>
        public int SourceIndex = -1;

        /// <summary>EFF only: number of the Effect Group (entries) or path (Table 9 points) in the file it was saved from, or -1.</summary>
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        [System.ComponentModel.DefaultValue(-1)]
        public int SourceGroup = -1;

        /// <summary>EFF Effect Entries only: 7 or 8, the table of their group.</summary>
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)]
        public byte SourceTable;

        /// <summary>RTP only: the points of the same preset this one leads to.</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<PresetRouteLink> Links;

        /// <summary>CAM only: the trigger zone and its camera (null when the trigger has none).</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public CamZoneRecord CamZone;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public CamCameraRecord Camera;

        /// <summary>The raw line as hex text ("01 00 FF ..."). Null for CAM and for objects that came from an old preset.</summary>
        public string Data;

        /// <summary>Old presets only: bytes to change on top of a blank line.</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<PresetByteChange> ByteChanges;

        public GroupType GetGroupType()
        {
            GroupType type;
            return Enum.TryParse(FileFormat, out type) && Enum.IsDefined(typeof(GroupType), type) ? type : GroupType.NULL;
        }

        public void SetBytes(byte[] line)
        {
            Data = BitConverter.ToString(line).Replace('-', ' ');
        }

        /// <summary>
        /// The bytes to write over a line that currently holds baseLine, or null when the stored data is damaged.
        /// </summary>
        public byte[] BuildLine(byte[] baseLine)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(Data))
                {
                    return Data.Split(new[] { ' ', '-', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(x => Convert.ToByte(x, 16)).ToArray();
                }

                if (ByteChanges == null || baseLine == null) return null;
                byte[] line = (byte[])baseLine.Clone();
                foreach (PresetByteChange change in ByteChanges)
                {
                    if (change.ByteOffset >= 0 && change.ByteOffset < line.Length)
                    {
                        line[change.ByteOffset] = Convert.ToByte(change.NewValue, 16);
                    }
                }
                return line;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }

    /// <summary>A saved Preset: one or more ready-made objects that can be added to any room. Stored as one .json file.</summary>
    public class PresetEntry
    {
        public const int CurrentFormatVersion = 2;

        public int FormatVersion;
        public string Name;
        public string Description;
        public string Author;
        public string CreatedDate; // "yyyy-MM-dd HH:mm:ss"
        public List<PresetObject> Objects = new List<PresetObject>();

        // Format 1 fields: one object described by byte changes. Upgrade() moves them into Objects.
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string FileFormat;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<PresetByteChange> ByteChanges;

        /// <summary>File this preset was loaded from / saved to.</summary>
        [JsonIgnore]
        public string FilePath;

        /// <summary>Converts an old preset to the current structure and removes empty objects.</summary>
        public void Upgrade()
        {
            if (Objects == null) Objects = new List<PresetObject>();
            Objects.RemoveAll(o => o == null);

            if (Objects.Count == 0 && ByteChanges != null && !string.IsNullOrEmpty(FileFormat))
            {
                Objects.Add(new PresetObject { FileFormat = FileFormat, Label = FileFormat, ByteChanges = ByteChanges });
            }
            FileFormat = null;
            ByteChanges = null;
            FormatVersion = CurrentFormatVersion;
        }

        /// <summary>The formats of the preset, in the order they were saved.</summary>
        public List<GroupType> GetGroupTypes()
        {
            return Objects.Select(o => o.GetGroupType()).Distinct().ToList();
        }

        /// <summary>The file types of the preset (all the EFF tables count as EFF).</summary>
        public List<GroupType> GetFileTypes()
        {
            return Objects.Select(o => PresetService.FileTypeOf(o.GetGroupType())).Distinct().ToList();
        }

        /// <summary>"AEV x2, DSE x1"</summary>
        public string GetSummary()
        {
            return string.Join(", ", Objects.GroupBy(o => PresetService.ShortName(o.GetGroupType()))
                .Select(g => g.Key + " x" + g.Count()));
        }
    }
}

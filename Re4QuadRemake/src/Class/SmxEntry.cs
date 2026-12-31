using System.Collections.Generic;
using OpenTK;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Byte-for-byte port of NewAge's ViewerBase/SmxEntry.cs. Represents one processed SMX
    /// record (the "used SMX ID" indexed dictionary key, not the SMD placement's SMX_ID).
    /// </summary>
    public class SmxEntry
    {
        public int SMX_ID { get; set; }
        public int OpacityHierarchy { get; set; }
        public int AlphaHierarchy { get; set; }
        public Vector4 SmxColor { get; set; }
        /// <summary>SMX +0x04 (SmxRaw.LightSwitch): the game's LitSelectMask, bit n = LIT light n may light this object.</summary>
        public uint LightSwitch { get; set; }
        /// <summary>SMX +0x08 (SMX_FLAGS). 0x10 = IgnorePointLights, 0x20 = IgnoreFlashLight (see SmxSetFlag / cLightMgr::setModel2).</summary>
        public uint Flags { get; set; }

        public SmxFaceCulling FaceCulling { get; set; }

        // Motion played by the game (View > SMX Options). Mode = SMX +0x01 (the game's type_101): 0 = none, 1 = rotate, 2 = swing.
        public byte Mode { get; set; }
        /// <summary>Texture scroll speed U/V (SMX +0x88/+0x8C), any mode.</summary>
        public float TexMoveU { get; set; }
        public float TexMoveV { get; set; }
        /// <summary>Mode 1: angle speed X/Y/Z (SMX +0x10/+0x14/+0x18), radians per frame (30 fps).</summary>
        public Vector3 RotationSpeed { get; set; }
        /// <summary>Mode 2: the 13 floats Swing0..SwingC (SMX +0x10..+0x40). Null when the mode is not 2.</summary>
        public float[] Swing { get; set; }

        public SmxEntry()
        {
            SMX_ID = -1;
            OpacityHierarchy = 0;
            AlphaHierarchy = 0;
            SmxColor = Vector4.One;
            LightSwitch = 0xFFFFFFFFu;
            FaceCulling = SmxFaceCulling.OnlyFront;
        }
    }

    public enum SmxFaceCulling
    {
        OnlyFront = 0,
        OnlyBack = 1,
        FrontAndBack = 2
    }

    public class SmxGroup
    {
        public string SmxName { get; private set; }
        public Dictionary<int, SmxEntry> SmxEntries { get; set; }

        public SmxGroup(string smxName)
        {
            SmxName = smxName;
            SmxEntries = new Dictionary<int, SmxEntry>();
        }
    }
}

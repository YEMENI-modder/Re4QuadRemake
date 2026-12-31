namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Standing motion of the enemies that depend on ESL byte 0x03 (set), from bio4.exe:
    /// the EmXX init functions and the routines they start.
    /// </summary>
    public static class EmSetStand
    {
        /// <returns>Entry number of the .fcv, or 0 to keep the normal standing motion.</returns>
        public static int For(ushort enemyId, byte set, uint flags = 0)
        {
            int em = enemyId >> 8, subType = enemyId & 0xFF;
            switch (em)
            {
                case 0x21: // Dog: caught in the bear trap / fighting El Gigante
                    if (set == 1) return 20;
                    return set == 2 ? 32 : 0;
                case 0x22: // Colmillos (infected dog), room events
                    if (set == 1) return 64;
                    if (set >= 2 && set <= 4) return 9;     // 4 = in the cage
                    return set == 5 ? 3 : 0;
                case 0x25: // Plaga: waiting outside instead of hidden
                    return set == 1 ? 21 : 0;
                case 0x29: // Bat: on the ceiling
                    return set == 1 ? 4 : 0;
                case 0x2B: // El Gigante: from event / appearing / in the cage
                    if (set == 1) return 79;
                    if (set == 2) return 85;
                    return set == 3 ? 21 : 0;
                case 0x34: // Mendez, Salazar and the Verdugos that are not used: em34_R0_Init
                    if (subType == 1) return 16;
                    return subType == 2 || subType == 3 ? 19 : 13;
                case 0x35: // Mendez: the split
                    if (set != 1 || subType == 2) return 0;
                    return subType == 1 ? 132 : 66;
                case 0x36: // Regenerador: room events
                    if (set == 1) return 132;               // on the bed
                    if (set == 3) return 147;
                    return set == 4 ? 151 : 0;
                case 0x32: // U3, the form (see EmEquip): em32_R1_Ambush
                    switch (flags >> 30)
                    {
                        case 0: return 5;
                        case 1: return 6;                   // 0x40, last form
                        default: return 58;                 // 0x80 / 0xC0, parasite
                    }
                case 0x3A: // Drone mine
                    if (subType != 2) return 0;
                    return set == 6 ? 9 : 14;               // 14 = hiding
                case 0x2C: // Verdugo
                    if (subType == 1) return 131;
                    return set == 1 || set == 2 ? 69 : 0;
                case 0x2D: // Novistador
                    if (set == 1 || set == 4) return 89;
                    if (set == 2) return 67;
                    return set == 3 ? 66 : 0;
                case 0x3C: // Knights, the subtypes 1 and 3 have their own motions
                    bool other = subType == 1 || subType == 3;
                    if (set == 1) return other ? 47 : 21;   // waits as a statue
                    if (set == 2) return other ? 67 : 65;   // ambush with QTE
                    return other ? 38 : 12;
                default:
                    return 0;
            }
        }
    }
}

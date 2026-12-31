using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Re4QuadExtremeEditor.src.Class.CustomDelegates;

namespace Re4QuadExtremeEditor.src.Class.ObjMethods
{
    public class SpecialMethodsForGL
    {
        public ReturnSpecialType GetSpecialType;
        
        public ReturnVector3 GetItemPosition;

        public ReturnMatrix4 GetItemRotation;
        public ReturnOldRotationAngles GetItemAltRotation;

        public ReturnUshort GetItemModelID;

        public ReturnVector2Array GetTriggerZone;

        public ReturnVector2Array GetCircleTriggerZone;

        public ReturnSpecialZoneCategory GetZoneCategory;

        public ReturnFloat GetItemTrigggerRadius;

        /// <summary>
        /// Returns the enemy model ID stored in the snake item's Snake_EnemyId property
        /// (Unknown_PO bytes), used by the "Change Snake Model" render override.
        /// </summary>
        public ReturnUshort GetSnakeEnemyModelID;
        public Func<ushort, uint> GetSnakeEnemyFlags; // as ESL bytes 0x04-0x07
        public Func<ushort, byte> GetSnakeEnemySet;   // as ESL byte 0x03

        /// <summary>Bit 0 of byte 0x34 (SCE_AT_DATA.be_flg).</summary>
        public Func<ushort, bool> GetIsEnabled, GetIsAtOtherObject;

        /// <summary>
        /// Unconditional item rotation (X * Y * Z), bypassing the identity guards used by
        /// GetItemRotation (ItemDisableRotationIfXorYorZequalZero, etc). Used by "Change Snake
        /// Model" so the swapped-in enemy model rotates the same way RenderEnemyESL rotates
        /// real ESL enemies, instead of freezing whenever one axis angle happens to be 0.
        /// </summary>
        public ReturnVector3 GetSnakeEnemyScale; // Show Scale Enemy
        public ReturnMatrix4 GetSnakeEnemyRotation;

    }
}

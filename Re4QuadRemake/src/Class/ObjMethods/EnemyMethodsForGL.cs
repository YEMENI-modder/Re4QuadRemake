using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Re4QuadExtremeEditor.src.Class.CustomDelegates;

namespace Re4QuadExtremeEditor.src.Class.ObjMethods
{
    public class EnemyMethodsForGL
    {
        public ReturnVector3 GetPosition;

        public ReturnMatrix4 GetRotation;

        public ReturnUshort GetEnemyModelID;

        public Func<ushort, uint> GetEnemyFlags; // ESL bytes 0x04-0x07 (equipment)
        public Func<ushort, byte> GetEnemySet; // ESL byte 0x03

        public ReturnUshort GetEnemyRoom;

        public ReturnByte GetEnableState;

        public ReturnVector3 GetPreviewScale;

        public ReturnOldRotationAngles GetOldRotation; // for OldGL;
    }
}

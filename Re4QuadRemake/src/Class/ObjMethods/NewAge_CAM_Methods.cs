using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Re4QuadExtremeEditor.src.Class.CustomDelegates;

namespace Re4QuadExtremeEditor.src.Class.ObjMethods
{
    public class NewAge_CAM_Methods : BaseMethods
    {
        public ReturnByteArray ReturnLine;
        public SetByteArray SetLine;

        public ReturnByte ReturnUnk021;
        public SetByte SetUnk021;

        public ReturnByte ReturnCamId;
        public SetByte SetCamId;

        public ReturnByte ReturnCamType;
        public SetByte SetCamType;

        public ReturnByte ReturnFlags;
        public SetByte SetFlags;

        public ReturnUint ReturnUnk025;
        public SetUint SetUnk025;

        public ReturnFloat ReturnDistance;
        public SetFloat SetDistance;

        public ReturnFloat ReturnUnk027;
        public SetFloat SetUnk027;

        public ReturnByteArray ReturnRaw12;
        public SetByteArray SetRaw12;

        public ReturnInt ReturnKeyframeCount;
        public SetInt SetKeyframeCount;

        public ReturnInt ReturnSelectedKeyframe;
        public System.Func<ushort, int, bool> SwapKeyframes;

        public ReturnFloat ReturnPosX;
        public SetFloat SetPosX;

        public ReturnFloat ReturnPosY;
        public SetFloat SetPosY;

        public ReturnFloat ReturnPosZ;
        public SetFloat SetPosZ;

        public ReturnFloat ReturnTargetX;
        public SetFloat SetTargetX;

        public ReturnFloat ReturnTargetY;
        public SetFloat SetTargetY;

        public ReturnFloat ReturnTargetZ;
        public SetFloat SetTargetZ;

        public ReturnFloat ReturnZoom;
        public SetFloat SetZoom;

        public ReturnFloat ReturnFov;
        public SetFloat SetFov;

        public System.Func<ushort, string> ReturnCheck;

        public ReturnUshort ReturnTimeFrame;
        public SetUshort SetTimeFrame;
    }
}

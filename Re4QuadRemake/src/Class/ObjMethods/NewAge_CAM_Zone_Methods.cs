using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Re4QuadExtremeEditor.src.Class.CustomDelegates;

namespace Re4QuadExtremeEditor.src.Class.ObjMethods
{
    public class NewAge_CAM_Zone_Methods : BaseMethods
    {
        public ReturnByteArray ReturnLinkLine;
        public SetByteArray SetLinkLine;

        public ReturnByteArray ReturnLine;
        public SetByteArray SetLine;

        public ReturnByte ReturnTriggerType;
        public SetByte SetTriggerType;

        public ReturnByte ReturnLinkUnk012;
        public SetByte SetLinkUnk012;

        public ReturnUshort ReturnUnk015;
        public SetUshort SetUnk015;

        public ReturnUshort ReturnUnk016;
        public SetUshort SetUnk016;

        public ReturnUshort ReturnUnk017;
        public SetUshort SetUnk017;

        public ReturnInt ReturnLinkedCamera;
        public SetInt SetLinkedCamera;

        public ReturnByte ReturnUnk051;
        public SetByte SetUnk051;

        public ReturnByte ReturnEntryNumber;
        public SetByte SetEntryNumber;

        public ReturnByte ReturnCamTypeTz;
        public SetByte SetCamTypeTz;

        public ReturnByte ReturnSubtype;
        public SetByte SetSubtype;

        public ReturnByte ReturnCharacters;
        public SetByte SetCharacters;

        public ReturnFloat ReturnDirection;
        public SetFloat SetDirection;

        public ReturnBool ReturnCornerOrder;
        public SetBool SetCornerOrder;

        public System.Func<ushort, string> ReturnCheck;

        public ReturnFloat ReturnHeight;
        public SetFloat SetHeight;

        public ReturnFloat ReturnBottom;
        public SetFloat SetBottom;

        public ReturnInt ReturnPointCount;
        public SetInt SetPointCount;

        public ReturnInt ReturnSelectedPoint;
        public SetInt SetSelectedPoint;

        public ReturnFloat ReturnPointX;
        public SetFloat SetPointX;

        public ReturnFloat ReturnPointY;
        public SetFloat SetPointY;

        public ReturnFloat ReturnPointZ;
        public SetFloat SetPointZ;
    }
}

using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.TreeNodeObj
{
    /// <summary>Tree group of the OSD (Discard Items) file. Methods come from File_OSD_Group.</summary>
    public class NewAge_OSD_NodeGroup : TreeNodeGroup, INodeChangeAmount
    {
        public NewAge_OSD_NodeGroup() : base() { }
        public NewAge_OSD_NodeGroup(string text) : base(text) { }
        public NewAge_OSD_NodeGroup(string text, TreeNode[] children) : base(text, children) { }

        public NodeChangeAmountMethods ChangeAmountMethods { get; set; }
    }
}

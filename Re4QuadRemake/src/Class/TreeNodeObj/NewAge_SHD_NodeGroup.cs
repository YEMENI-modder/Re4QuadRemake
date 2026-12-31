using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.TreeNodeObj
{
    /// <summary>Tree group of the SHD (static room objects) file. Methods come from File_SHD_Group.</summary>
    public class NewAge_SHD_NodeGroup : TreeNodeGroup, INodeChangeAmount
    {
        public NewAge_SHD_NodeGroup() : base() { }
        public NewAge_SHD_NodeGroup(string text) : base(text) { }
        public NewAge_SHD_NodeGroup(string text, TreeNode[] children) : base(text, children) { }

        public NodeChangeAmountMethods ChangeAmountMethods { get; set; }
    }
}

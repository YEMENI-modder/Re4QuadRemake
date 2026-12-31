using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.TreeNodeObj
{
    /// <summary>Tree group of the SMD (room model) lines. Methods come from File_SMD_Group.</summary>
    public class NewAge_SMD_NodeGroup : TreeNodeGroup, INodeChangeAmount
    {
        public NewAge_SMD_NodeGroup() : base() { }
        public NewAge_SMD_NodeGroup(string text) : base(text) { }
        public NewAge_SMD_NodeGroup(string text, TreeNode[] children) : base(text, children) { }

        public NodeChangeAmountMethods ChangeAmountMethods { get; set; }
    }
}

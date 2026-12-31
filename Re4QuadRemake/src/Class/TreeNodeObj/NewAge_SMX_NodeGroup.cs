using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.TreeNodeObj
{
    public class NewAge_SMX_NodeGroup : TreeNodeGroup, INodeChangeAmount
    {
        public NewAge_SMX_NodeGroup() : base() { }
        public NewAge_SMX_NodeGroup(string text) : base(text) { }
        public NewAge_SMX_NodeGroup(string text, TreeNode[] children) : base(text, children) { }

        public NodeChangeAmountMethods ChangeAmountMethods { get; set; }
        public NewAge_SMX_Methods PropertyMethods { get; set; }
    }
}

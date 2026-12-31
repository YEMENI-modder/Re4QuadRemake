using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.TreeNodeObj
{
    /// <summary>Tree group of the SLD (Slide System) file. Methods come from File_SLD_Group.</summary>
    public class NewAge_SLD_NodeGroup : TreeNodeGroup, INodeChangeAmount
    {
        public NewAge_SLD_NodeGroup() : base() { }
        public NewAge_SLD_NodeGroup(string text) : base(text) { }
        public NewAge_SLD_NodeGroup(string text, TreeNode[] children) : base(text, children) { }

        public NodeChangeAmountMethods ChangeAmountMethods { get; set; }
    }
}

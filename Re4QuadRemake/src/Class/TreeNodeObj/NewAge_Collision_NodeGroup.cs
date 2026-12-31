using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.TreeNodeObj
{
    /// <summary>Tree group of the SAT / EAT collision files (one face per node). Methods come from File_Collision_Group.</summary>
    public class NewAge_Collision_NodeGroup : TreeNodeGroup, INodeChangeAmount
    {
        public NewAge_Collision_NodeGroup() : base() { }
        public NewAge_Collision_NodeGroup(string text) : base(text) { }
        public NewAge_Collision_NodeGroup(string text, TreeNode[] children) : base(text, children) { }

        public NodeChangeAmountMethods ChangeAmountMethods { get; set; }
    }
}

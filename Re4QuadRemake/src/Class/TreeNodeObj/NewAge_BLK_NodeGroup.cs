using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.TreeNodeObj
{
    /// <summary>
    /// Tree group of one BLK table (the file has three: Connect, Area Info and Area Volume, so
    /// three instances of this class). MethodsForGL is only set on the Area Volume group: its
    /// volumes are drawn with the same zone renderer as AEV (see TheRender.RenderFileBLK).
    /// </summary>
    public class NewAge_BLK_NodeGroup : TreeNodeGroup, INodeChangeAmount
    {
        public NewAge_BLK_NodeGroup() : base() { }
        public NewAge_BLK_NodeGroup(string text) : base(text) { }
        public NewAge_BLK_NodeGroup(string text, TreeNode[] children) : base(text, children) { }

        public NodeChangeAmountMethods ChangeAmountMethods { get; set; }

        public BaseTriggerZoneMethodsForGL MethodsForGL { get; set; }
    }
}

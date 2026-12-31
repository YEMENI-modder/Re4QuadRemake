using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.TreeNodeObj
{
    /// <summary>Tree group of the MDT (messages) file. Methods come from File_MDT_Group.</summary>
    public class NewAge_MDT_NodeGroup : TreeNodeGroup, INodeChangeAmount
    {
        public NewAge_MDT_NodeGroup() : base() { }
        public NodeChangeAmountMethods ChangeAmountMethods { get; set; }
    }
}

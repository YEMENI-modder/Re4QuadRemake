using Re4QuadExtremeEditor.src.Class.Interfaces;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src.Class.TreeNodeObj
{
    /// <summary>Tree group of the ANM (SMD animations) file. Methods come from File_ANM_Group.</summary>
    public class NewAge_ANM_NodeGroup : TreeNodeGroup, INodeChangeAmount
    {
        public NewAge_ANM_NodeGroup() : base() { }
        public NodeChangeAmountMethods ChangeAmountMethods { get; set; }
    }
}

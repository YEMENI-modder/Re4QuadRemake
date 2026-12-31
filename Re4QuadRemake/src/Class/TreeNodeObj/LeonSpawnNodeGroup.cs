using System.Windows.Forms;
using Re4QuadExtremeEditor.src.Class.Files;

namespace Re4QuadExtremeEditor.src.Class.TreeNodeObj
{
    /// <summary>
    /// Tree group that holds the single "Leon Spawn" node (data lives in <see cref="LeonSpawnGroup"/>).
    /// </summary>
    public class LeonSpawnNodeGroup : TreeNodeGroup
    {
        public LeonSpawnNodeGroup() : base() { }
        public LeonSpawnNodeGroup(string text) : base(text) { }
        public LeonSpawnNodeGroup(string text, TreeNode[] children) : base(text, children) { }

        public LeonSpawnGroup Data { get; set; }
    }
}

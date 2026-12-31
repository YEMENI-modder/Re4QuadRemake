using System;
using System.Windows.Forms;
using OpenTK;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;

namespace Re4QuadExtremeEditor.src.Class.Re4Lit
{
    /// <summary>
    /// What the light attribute Aim At Enemy looks at (cEmMgr::getEmPtr + getPartsPtr): a part of the first enemy with that number.
    /// The game walks through the enemies that are alive, here it is the first one of the ESL that is shown.
    /// </summary>
    internal static class LitEnemyTarget
    {
        /// <summary>Position in game units.</summary>
        public static bool TryGet(byte em, byte part, out Vector3 position)
        {
            position = Vector3.Zero;
            var node = DataBase.NodeESL;
            if (node == null || node.MethodsForGL == null || !Globals.RenderEnemyESL) return false;
            foreach (TreeNode item in node.Nodes)
            {
                var enemy = item as Object3D;
                if (enemy == null || DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort id = enemy.ObjLineRef;
                ushort model = node.MethodsForGL.GetEnemyModelID(id);
                if (model >> 8 != em) continue;
                if (!Globals.RenderDisabledEnemy && node.MethodsForGL.GetEnableState(id) == 0) continue;
                if (!Globals.RenderDontShowOnlyDefinedRoom && node.MethodsForGL.GetEnemyRoom(id) != Globals.RenderEnemyFromDefinedRoom) continue;

                position = node.MethodsForGL.GetPosition(id) * 100f;
                EmModels.Enemy bones = Globals.LoadModelEnemyBin ? EmModels.GetOrLoad(model, node.MethodsForGL.GetEnemyFlags(id), node.MethodsForGL.GetEnemySet(id)) : null;
                if (bones != null)
                {
                    Anim.V3 p = bones.Animator.BoneMatrix(part).Translation;
                    position += Vector3.TransformVector(new Vector3(p.X, p.Y, p.Z) * node.MethodsForGL.GetPreviewScale(id), node.MethodsForGL.GetRotation(id));
                }
                return true;
            }
            return false;
        }
    }
}

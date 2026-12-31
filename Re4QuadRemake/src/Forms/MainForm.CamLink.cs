using System;
using System.Linq;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using MessageBox = Re4QuadExtremeEditor.src.MessageBox;

namespace Re4QuadExtremeEditor
{
    // The play button beside a property that names a camera of the CAM file.
    public partial class MainForm
    {
        private ToolStripMenuItem treePlayLinkedCam;

        /// <summary>The camera a property asks for. False when the property has no camera, or none is set.</summary>
        /// <param name="entry">True: the number is the CAM row itself. False: a CAM ID, the game plays the first camera with it.</param>
        private static bool TryLinkedCam(Object3D node, string property, out int number, out bool entry)
        {
            number = -1;
            entry = false;
            if (node == null) return false;
            if (node.Group == GroupType.CAM_ZONE)
            {
                entry = true;
                number = node.ObjLineRef;
                return property == "ZN_LinkedCamera";
            }
            if (node.Group == GroupType.AVL && DataBase.FileAVL != null)
            {
                object value = property == "LockCamera" || property == "UnlockCamera" ? PropertyValue(node, property) : null;
                if (!(value is byte)) return false;
                number = (byte)value;
                return number != 0xFF;
            }

            if (node.Group == GroupType.SLD)
            {
                object value = property == "PROP_Camera" ? PropertyValue(node, property) : null;
                if (!(value is byte)) return false;
                number = (byte)value;
                return number != 0xFF;
            }

            FileSpecialGroup file = node.Group == GroupType.AEV ? DataBase.FileAEV : node.Group == GroupType.ITA ? DataBase.FileITA : null;
            byte[] line;
            if (file == null || !file.Lines.TryGetValue(node.ObjLineRef, out line)) return false;
            byte type = line[0x35];
            if (property == "MessageCutSceneID" && type == 0x05)
            {
                number = line[file.GetRe4Version == Re4Version.UHD ? 0x60 : 0x64] - 1; // stored as CAM ID + 1
                return number >= 0 && number != 0xFE;
            }
            if (type == 0x10 && (property == "LadderParameter2" || property == "LadderParameter3")) // sceAtLadder: cameras that play before the climb
            {
                number = line[(file.GetRe4Version == Re4Version.UHD ? 0x6F : 0x77) + (property == "LadderParameter3" ? 1 : 0)] - 1;
                return number >= 0;
            }
            if (file.GetRe4Version != Re4Version.UHD || node.Group != GroupType.AEV) return false;
            string marker = System.Text.Encoding.ASCII.GetString(line, 0x8C, 4);
            int offset = property == "Unknown_HL" && (type == 0x09 && (marker == "CAM1" || marker == "ANM6") || type == 0x0F && marker == "ANM6") ? 0x60 :
                property == "Unknown_HR" && type == 0x07 ? 0x66 : property == "Unknown_RH" && type == 0x07 ? 0x68 : 0;
            if (offset == 0) return false;
            number = BitConverter.ToUInt16(line, offset);
            return number != 0xFFFF;
        }

        private static readonly string[] CamProperties = { "MessageCutSceneID", "Unknown_HL", "Unknown_HR", "Unknown_RH", "LockCamera", "UnlockCamera", "LadderParameter2", "LadderParameter3", "PROP_Camera" };

        private static object PropertyValue(Object3D node, string name)
        {
            var descriptor = Re4QuadExtremeEditor.src.Class.MyProperty.PropertyFactory.Create(node, null);
            return descriptor?.GetType().GetProperty(name)?.GetValue(descriptor, null);
        }

        /// <summary>The first keyframe of that camera, null when the open CAM file has no such camera.</summary>
        private static Object3D FindLinkedCam(int number, bool entry)
        {
            if (DataBase.FileCAM == null) return null;
            var rows = DataBase.NodeCAM.Nodes.OfType<Object3D>().ToArray();
            if (entry) return rows.FirstOrDefault(row => DataBase.FileCAM.EntryOfCamNode(row.ObjLineRef) == number);
            return rows.FirstOrDefault(row => CameraOf(row)?.CamId == number);
        }

        private void InitCamLink()
        {
            new Re4QuadExtremeEditor.src.Controls.PropertyGridCamButton(propertyGridObjs,
                property => { int number; bool entry; return DataBase.SelectedNodes.Count == 1 && TryLinkedCam(DataBase.LastSelectNode as Object3D, property, out number, out entry); },
                PlayLinkedCam, () => TheRender.CameraViewState.Enabled, Lang.T("Play the linked camera"));
        }

        /// <summary>Plays the camera, or shows it when it has no animation. The second click leaves it, like Esc.</summary>
        private void PlayLinkedCam(string property)
        {
            if (TheRender.CameraViewState.Enabled) { LeaveCamView(); glControl.Focus(); return; }
            int number;
            bool entry;
            if (!TryLinkedCam(DataBase.LastSelectNode as Object3D, property, out number, out entry)) return;
            Object3D row = FindLinkedCam(number, entry);
            if (row == null)
            {
                MessageBox.Show(DataBase.FileCAM == null ? Lang.T("Open the CAM file of the room first.") : Lang.T("The open CAM file has no camera {0}.", number.ToString("X2")),
                    "CAM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            CamPlayer.Start(CameraOf(row)); // false for a camera without an animation: it is only shown
            TheRender.CameraViewState.Enabled = true;
            TheRender.CameraViewState.NodeId = row.ObjLineRef;
            glControl.Focus();
            glControl.Invalidate();
        }

        /// <summary>Right click on an entry in the tree: the same for its first camera.</summary>
        private void UpdateLinkedCamMenu(Object3D node)
        {
            if (treePlayLinkedCam == null)
            {
                treePlayLinkedCam = new ToolStripMenuItem("", null, (s, e) => PlayLinkedCam((string)treePlayLinkedCam.Tag));
                treeMenu.Items.Add(treePlayLinkedCam);
            }
            int number;
            bool entry;
            string property = treeViewObjs.SelectedNodes.Count == 1 ? CamProperties.FirstOrDefault(p => TryLinkedCam(node, p, out number, out entry)) : null;
            treePlayLinkedCam.Text = Lang.T("Play the linked camera");
            treePlayLinkedCam.Tag = property;
            treePlayLinkedCam.Visible = property != null;
        }
    }
}

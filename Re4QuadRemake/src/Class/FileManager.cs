using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.SMX;
using SimpleEndianBinaryIO;
using EFF_SPLIT;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Classe respontavel por toda a manipulação de carregar e salvar arquivos
    /// </summary>
    public static class FileManager
    {
        #region loadFile
        public static void LoadFileESL(FileStream file, FileInfo fileInfo) 
        {
            LoadFileESL(file, fileInfo, false);
        }

        internal static void LoadFileESL(FileStream file, FileInfo fileInfo, bool numbered)
        {
            if (numbered && (fileInfo.Length < 32 || fileInfo.Length > 8192 || fileInfo.Length % 32 != 0))
                throw new InvalidDataException(Lang.T("A numbered ESL must contain 1 to 256 complete 32-byte rows."));

            var esl = new FileEnemyEslGroup();
            int count = numbered ? (int)(fileInfo.Length / 32) : 256;
            for (ushort i = 0; i < count; i++)
            {
                byte[] row = new byte[32];
                file.Read(row, 0, row.Length);
                esl.Lines.Add(i, row);
            }

            if (fileInfo.Length > 8192)
            {
                esl.EndFile = new byte[fileInfo.Length - 8192];
                file.Read(esl.EndFile, 0, (int)fileInfo.Length - 8192);
            }
            ShowESL(esl);
        }

        /// <summary>Puts an ESL in the tree. Rooms of one chapter use the same file, so two open maps can show one ESL.</summary>
        internal static void ShowESL(FileEnemyEslGroup esl)
        {
            int count = esl.Lines.Count;
            DataBase.FileESL = null;
            DataBase.FileESL = esl;

            // carregou novo arquivo
            // atualiza node
            DataBase.NodeESL.Nodes.Clear();
            DataBase.NodeESL.MethodsForGL = DataBase.FileESL.MethodsForGL;
            DataBase.NodeESL.PropertyMethods = DataBase.FileESL.Methods;
            DataBase.NodeESL.DisplayMethods = DataBase.FileESL.DisplayMethods;
            DataBase.NodeESL.MoveMethods = DataBase.FileESL.MoveMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < count; iN++)
            {
                Object3D o = new Object3D();
                o.Name = iN.ToString();
                o.Text = "";
                o.Group = GroupType.ESL;
                o.ObjLineRef = iN;
                nodes.Add(o);
            }
            DataBase.NodeESL.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeESL.Expand();
        }

        public static void LoadFileETS_Classic(FileStream file, FileInfo fileInfo) 
        {
            FileEtcModelEtsGroup ets = new FileEtcModelEtsGroup(Re4Version.Classic);
            int offset = 0;
            byte[] header = new byte[16];
            offset = file.Read(header, 0, 16);
            ushort Amount = BitConverter.ToUInt16(header, 0);
            ets.StartFile = header;

            if (Amount > 10000)
            {
                Amount = 10000;
                byte[] b = BitConverter.GetBytes(Amount);
                ets.StartFile[0x00] = b[0];
                ets.StartFile[0x01] = b[1];
            }

            ushort i = 0;
            for (; i < Amount; i++)
            {
                byte[] res = new byte[64];
                offset = file.Read(res, 0, 64);
                ets.Lines.Add(i, res);

                if (offset > fileInfo.Length)
                {
                    break;
                }
            }

            if (i < Amount)
            {
                for (; i < Amount; i++)
                {
                    ets.Lines.Add(i, new byte[64]);
                }
            }

            if (fileInfo.Length > 16 + (Amount * 64))
            {
                ets.EndFile = new byte[fileInfo.Length -(16 + (Amount * 64))];
                file.Read(ets.EndFile, 0, (int)fileInfo.Length - (16 + (Amount * 64)));
            }

            ets.IdForNewLine = i;
            ets.CreateNewETS_ID_List();

            DataBase.FileETS = null;
            DataBase.FileETS = ets;

            DataBase.NodeETS.Nodes.Clear();
            DataBase.NodeETS.MethodsForGL = DataBase.FileETS.MethodsForGL;
            DataBase.NodeETS.PropertyMethods = DataBase.FileETS.Methods;
            DataBase.NodeETS.DisplayMethods = DataBase.FileETS.DisplayMethods;
            DataBase.NodeETS.MoveMethods = DataBase.FileETS.MoveMethods;
            DataBase.NodeETS.ChangeAmountMethods = DataBase.FileETS.ChangeAmountMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < Amount; iN++)
            {
                Object3D o = new Object3D();
                o.Name = iN.ToString();
                o.Text = "";
                o.Group = GroupType.ETS;
                o.ObjLineRef = iN;
                nodes.Add(o);
            }
            DataBase.NodeETS.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeETS.Expand();
            GC.Collect();
        }

        public static void LoadFileETS_UHD(FileStream file, FileInfo fileInfo)
        {
            FileEtcModelEtsGroup ets = new FileEtcModelEtsGroup(Re4Version.UHD);
            int offset = 0;
            byte[] header = new byte[16];
            offset = file.Read(header, 0, 16);
            ushort Amount = BitConverter.ToUInt16(header, 0);
            ets.StartFile = header;

            if (Amount > 10000)
            {
                Amount = 10000;
                byte[] b = BitConverter.GetBytes(Amount);
                ets.StartFile[0x00] = b[0];
                ets.StartFile[0x01] = b[1];
            }

            ushort i = 0;
            for (; i < Amount; i++)
            {
                byte[] res = new byte[40];
                offset = file.Read(res, 0, 40);
                ets.Lines.Add(i, res);

                if (offset > fileInfo.Length)
                {
                    break;
                }
            }

            if (i < Amount)
            {
                for (; i < Amount; i++)
                {
                    ets.Lines.Add(i, new byte[40]);
                }
            }

            if (fileInfo.Length > 16 + (Amount * 40))
            {
                ets.EndFile = new byte[fileInfo.Length - (16 + (Amount * 40))];
                file.Read(ets.EndFile, 0, (int)fileInfo.Length - (16 + (Amount * 40)));
            }

            ets.IdForNewLine = i;
            ets.CreateNewETS_ID_List();

            DataBase.FileETS = null;
            DataBase.FileETS = ets;

            DataBase.NodeETS.Nodes.Clear();
            DataBase.NodeETS.MethodsForGL = DataBase.FileETS.MethodsForGL;
            DataBase.NodeETS.PropertyMethods = DataBase.FileETS.Methods;
            DataBase.NodeETS.DisplayMethods = DataBase.FileETS.DisplayMethods;
            DataBase.NodeETS.MoveMethods = DataBase.FileETS.MoveMethods;
            DataBase.NodeETS.ChangeAmountMethods = DataBase.FileETS.ChangeAmountMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < Amount; iN++)
            {
                Object3D o = new Object3D();
                o.Name = iN.ToString();
                o.Text = "";
                o.Group = GroupType.ETS;
                o.ObjLineRef = iN;
                nodes.Add(o);
            }
            DataBase.NodeETS.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeETS.Expand();
            GC.Collect();
        }

        public static void LoadFileITA_Classic(FileStream file, FileInfo fileInfo)
        {
            FileSpecialGroup ita = new FileSpecialGroup(Re4Version.Classic, SpecialFileFormat.ITA);
            int offset = 0;
            byte[] header = new byte[16];
            offset = file.Read(header, 0, 16);
            ushort Amount = BitConverter.ToUInt16(header, 6);
            ita.StartFile = header;

            if (Amount > 10000)
            {
                Amount = 10000;
                byte[] b = BitConverter.GetBytes(Amount);
                ita.StartFile[0x00] = b[0];
                ita.StartFile[0x01] = b[1];
            }

            ushort i = 0;
            for (; i < Amount; i++)
            {
                byte[] res = new byte[176];
                offset = file.Read(res, 0, 176);
                ita.Lines.Add(i, res);

                if (offset > fileInfo.Length)
                {
                    break;
                }
            }

            if (i < Amount)
            {
                for (; i < Amount; i++)
                {
                    ita.Lines.Add(i, new byte[176]);
                }
            }

            if (fileInfo.Length > 16 + (Amount * 176))
            {
                ita.EndFile = new byte[fileInfo.Length - (16 + (Amount * 176))];
                file.Read(ita.EndFile, 0, (int)fileInfo.Length - (16 + (Amount * 176)));
            }

            ita.IdForNewLine = i;
            ita.SetStartIdexContent();

            DataBase.FileITA = null;
            DataBase.FileITA = ita;
            DataBase.Extras.SetStartRefInteractionTypeContent();

            DataBase.Extras.ClearITAs();
            DataBase.NodeITA.Nodes.Clear();
            DataBase.NodeITA.MethodsForGL = DataBase.FileITA.MethodsForGL;
            DataBase.NodeITA.ExtrasMethodsForGL = DataBase.FileITA.ExtrasMethodsForGL;
            DataBase.NodeITA.PropertyMethods = DataBase.FileITA.Methods;
            DataBase.NodeITA.DisplayMethods = DataBase.FileITA.DisplayMethods;
            DataBase.NodeITA.MoveMethods = DataBase.FileITA.MoveMethods;
            DataBase.NodeITA.ChangeAmountMethods = DataBase.FileITA.ChangeAmountMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < Amount; iN++)
            {
                Object3D o = new Object3D();
                o.Name = iN.ToString();
                o.Text = "";
                o.Group = GroupType.ITA;
                o.ObjLineRef = iN;
                nodes.Add(o);
            }
            DataBase.NodeITA.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeITA.Expand();
            DataBase.Extras.AddITAs();
            DataBase.NodeEXTRAS.Expand();
            GC.Collect();
        }

        public static void LoadFileITA_UHD(FileStream file, FileInfo fileInfo)
        {
            FileSpecialGroup ita = new FileSpecialGroup(Re4Version.UHD, SpecialFileFormat.ITA);
            int offset = 0;
            byte[] header = new byte[16];
            offset = file.Read(header, 0, 16);
            ushort Amount = BitConverter.ToUInt16(header, 6);
            ita.StartFile = header;

            if (Amount > 10000)
            {
                Amount = 10000;
                byte[] b = BitConverter.GetBytes(Amount);
                ita.StartFile[0x00] = b[0];
                ita.StartFile[0x01] = b[1];
            }

            ushort i = 0;
            for (; i < Amount; i++)
            {
                byte[] res = new byte[156];
                offset = file.Read(res, 0, 156);
                ita.Lines.Add(i, res);

                if (offset > fileInfo.Length)
                {
                    break;
                }
            }

            if (i < Amount)
            {
                for (; i < Amount; i++)
                {
                    ita.Lines.Add(i, new byte[156]);
                }
            }

            if (fileInfo.Length > 16 + (Amount * 156))
            {
                ita.EndFile = new byte[fileInfo.Length - (16 + (Amount * 156))];
                file.Read(ita.EndFile, 0, (int)fileInfo.Length - (16 + (Amount * 156)));
            }

            ita.IdForNewLine = i;
            ita.SetStartIdexContent();

            DataBase.FileITA = null;
            DataBase.FileITA = ita;
            DataBase.Extras.SetStartRefInteractionTypeContent();

            DataBase.Extras.ClearITAs();
            DataBase.NodeITA.Nodes.Clear();
            DataBase.NodeITA.MethodsForGL = DataBase.FileITA.MethodsForGL;
            DataBase.NodeITA.ExtrasMethodsForGL = DataBase.FileITA.ExtrasMethodsForGL;
            DataBase.NodeITA.PropertyMethods = DataBase.FileITA.Methods;
            DataBase.NodeITA.DisplayMethods = DataBase.FileITA.DisplayMethods;
            DataBase.NodeITA.MoveMethods = DataBase.FileITA.MoveMethods;
            DataBase.NodeITA.ChangeAmountMethods = DataBase.FileITA.ChangeAmountMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < Amount; iN++)
            {
                Object3D o = new Object3D();
                o.Name = iN.ToString();
                o.Text = "";
                o.Group = GroupType.ITA;
                o.ObjLineRef = iN;
                nodes.Add(o);
            }
            DataBase.NodeITA.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeITA.Expand();
            DataBase.Extras.AddITAs();
            DataBase.NodeEXTRAS.Expand();
            GC.Collect();
        }

        public static void LoadFileAEV_Classic(FileStream file, FileInfo fileInfo)
        {
            FileSpecialGroup aev = new FileSpecialGroup(Re4Version.Classic, SpecialFileFormat.AEV);
            int offset = 0;
            byte[] header = new byte[16];
            offset = file.Read(header, 0, 16);
            ushort Amount = BitConverter.ToUInt16(header, 6);
            aev.StartFile = header;

            if (Amount > 10000)
            {
                Amount = 10000;
                byte[] b = BitConverter.GetBytes(Amount);
                aev.StartFile[0x00] = b[0];
                aev.StartFile[0x01] = b[1];
            }

            ushort i = 0;
            for (; i < Amount; i++)
            {
                byte[] res = new byte[160];
                offset = file.Read(res, 0, 160);
                aev.Lines.Add(i, res);

                if (offset > fileInfo.Length)
                {
                    break;
                }
            }

            if (i < Amount)
            {
                for (; i < Amount; i++)
                {
                    aev.Lines.Add(i, new byte[160]);
                }
            }

            if (fileInfo.Length > 16 + (Amount * 160))
            {
                aev.EndFile = new byte[fileInfo.Length - (16 + (Amount * 160))];
                file.Read(aev.EndFile, 0, (int)fileInfo.Length - (16 + (Amount * 160)));
            }

            aev.IdForNewLine = i;
            aev.SetStartIdexContent();

            DataBase.FileAEV = null;
            DataBase.FileAEV = aev;
            DataBase.Extras.SetStartRefInteractionTypeContent();

            DataBase.Extras.ClearAll();
            DataBase.NodeAEV.Nodes.Clear();
            DataBase.NodeAEV.MethodsForGL = DataBase.FileAEV.MethodsForGL;
            DataBase.NodeAEV.ExtrasMethodsForGL = DataBase.FileAEV.ExtrasMethodsForGL;
            DataBase.NodeAEV.PropertyMethods = DataBase.FileAEV.Methods;
            DataBase.NodeAEV.DisplayMethods = DataBase.FileAEV.DisplayMethods;
            DataBase.NodeAEV.MoveMethods = DataBase.FileAEV.MoveMethods;
            DataBase.NodeAEV.ChangeAmountMethods = DataBase.FileAEV.ChangeAmountMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < Amount; iN++)
            {
                Object3D o = new Object3D();
                o.Name = iN.ToString();
                o.Text = "";
                o.Group = GroupType.AEV;
                o.ObjLineRef = iN;
                nodes.Add(o);
            }
            DataBase.NodeAEV.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeAEV.Expand();
            DataBase.Extras.AddAll();
            DataBase.NodeEXTRAS.Expand();
            GC.Collect();
        }

        public static void LoadFileAEV_UHD(FileStream file, FileInfo fileInfo)
        {
            FileSpecialGroup aev = new FileSpecialGroup(Re4Version.UHD, SpecialFileFormat.AEV);
            int offset = 0;
            byte[] header = new byte[16];
            offset = file.Read(header, 0, 16);
            ushort Amount = BitConverter.ToUInt16(header, 6);
            aev.StartFile = header;

            if (Amount > 10000)
            {
                Amount = 10000;
                byte[] b = BitConverter.GetBytes(Amount);
                aev.StartFile[0x00] = b[0];
                aev.StartFile[0x01] = b[1];
            }

            ushort i = 0;
            for (; i < Amount; i++)
            {
                byte[] res = new byte[156];
                offset = file.Read(res, 0, 156);
                aev.Lines.Add(i, res);

                if (offset > fileInfo.Length)
                {
                    break;
                }
            }

            if (i < Amount)
            {
                for (; i < Amount; i++)
                {
                    aev.Lines.Add(i, new byte[156]);
                }
            }

            if (fileInfo.Length > 16 + (Amount * 156))
            {
                aev.EndFile = new byte[fileInfo.Length - (16 + (Amount * 156))];
                file.Read(aev.EndFile, 0, (int)fileInfo.Length - (16 + (Amount * 156)));
            }

            aev.IdForNewLine = i;
            aev.SetStartIdexContent();

            DataBase.FileAEV = null;
            DataBase.FileAEV = aev;
            DataBase.Extras.SetStartRefInteractionTypeContent();

            DataBase.Extras.ClearAll();
            DataBase.NodeAEV.Nodes.Clear();
            DataBase.NodeAEV.MethodsForGL = DataBase.FileAEV.MethodsForGL;
            DataBase.NodeAEV.ExtrasMethodsForGL = DataBase.FileAEV.ExtrasMethodsForGL;
            DataBase.NodeAEV.PropertyMethods = DataBase.FileAEV.Methods;
            DataBase.NodeAEV.DisplayMethods = DataBase.FileAEV.DisplayMethods;
            DataBase.NodeAEV.MoveMethods = DataBase.FileAEV.MoveMethods;
            DataBase.NodeAEV.ChangeAmountMethods = DataBase.FileAEV.ChangeAmountMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < Amount; iN++)
            {
                Object3D o = new Object3D();
                o.Name = iN.ToString();
                o.Text = "";
                o.Group = GroupType.AEV;
                o.ObjLineRef = iN;
                nodes.Add(o);
            }
            DataBase.NodeAEV.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeAEV.Expand();
            DataBase.Extras.AddAll();
            DataBase.NodeEXTRAS.Expand();
            GC.Collect();
        }

        #endregion

        #region newFile

        public static void NewFileESL()
        {
            NewFileESL(null);
        }

        internal static void NewFileESL(ushort? numberedRoom)
        {
            var esl = new FileEnemyEslGroup();
            int count = numberedRoom.HasValue ? 1 : 256;
            for (ushort i = 0; i < count; i++) esl.Lines.Add(i, new byte[32]);
            if (numberedRoom.HasValue)
            {
                esl.Lines[0][1] = 0x10;
                esl.Methods.SetRoomID(0, numberedRoom.Value);
            }

            DataBase.FileESL = null;
            DataBase.FileESL = esl;

            // carregou novo arquivo
            // atualiza node
            DataBase.NodeESL.Nodes.Clear();
            DataBase.NodeESL.MethodsForGL = DataBase.FileESL.MethodsForGL;
            DataBase.NodeESL.PropertyMethods = DataBase.FileESL.Methods;
            DataBase.NodeESL.DisplayMethods = DataBase.FileESL.DisplayMethods;
            DataBase.NodeESL.MoveMethods = DataBase.FileESL.MoveMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < count; iN++)
            {
                Object3D o = new Object3D();
                o.Name = iN.ToString();
                o.Text = "";
                o.Group = GroupType.ESL;
                o.ObjLineRef = iN;
                nodes.Add(o);
            }
            DataBase.NodeESL.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeESL.Expand();
            GC.Collect();
        }

        public static void NewFileETS(Re4Version version) 
        {
            FileEtcModelEtsGroup ets = new FileEtcModelEtsGroup(version);
            byte[] header = new byte[16];
            ets.StartFile = header;

            ets.IdForNewLine = 0;

            DataBase.FileETS = null;
            DataBase.FileETS = ets;

            DataBase.NodeETS.Nodes.Clear();
            DataBase.NodeETS.MethodsForGL = DataBase.FileETS.MethodsForGL;
            DataBase.NodeETS.PropertyMethods = DataBase.FileETS.Methods;
            DataBase.NodeETS.DisplayMethods = DataBase.FileETS.DisplayMethods;
            DataBase.NodeETS.MoveMethods = DataBase.FileETS.MoveMethods;
            DataBase.NodeETS.ChangeAmountMethods = DataBase.FileETS.ChangeAmountMethods;
            GC.Collect();
        }

        public static void NewFileITA(Re4Version version)
        {
            FileSpecialGroup ita = new FileSpecialGroup(version, SpecialFileFormat.ITA);
            byte[] header = new byte[16];
            header[0] = 0x49;
            header[1] = 0x54;
            header[2] = 0x41;
            header[3] = 0x00;
            header[4] = 0x05;
            header[5] = 0x01;
            ita.StartFile = header;
            ita.IdForNewLine = 0;

            DataBase.FileITA = null;
            DataBase.FileITA = ita;
            DataBase.Extras.SetStartRefInteractionTypeContent();

            DataBase.Extras.ClearITAs();
            DataBase.NodeITA.Nodes.Clear();
            DataBase.NodeITA.MethodsForGL = DataBase.FileITA.MethodsForGL;
            DataBase.NodeITA.ExtrasMethodsForGL = DataBase.FileITA.ExtrasMethodsForGL;
            DataBase.NodeITA.PropertyMethods = DataBase.FileITA.Methods;
            DataBase.NodeITA.DisplayMethods = DataBase.FileITA.DisplayMethods;
            DataBase.NodeITA.MoveMethods = DataBase.FileITA.MoveMethods;
            DataBase.NodeITA.ChangeAmountMethods = DataBase.FileITA.ChangeAmountMethods;
            DataBase.Extras.AddITAs();
            GC.Collect();
        }

        public static void NewFileAEV(Re4Version version)
        {
            FileSpecialGroup aev = new FileSpecialGroup(version, SpecialFileFormat.AEV);
            byte[] header = new byte[16];
            header[0] = 0x41;
            header[1] = 0x45;
            header[2] = 0x56;
            header[3] = 0x00;
            header[4] = 0x04;
            header[5] = 0x01;
            aev.StartFile = header;
            aev.IdForNewLine = 0;

            DataBase.FileAEV = null;
            DataBase.FileAEV = aev;
            DataBase.Extras.SetStartRefInteractionTypeContent();

            DataBase.Extras.ClearAll();
            DataBase.NodeAEV.Nodes.Clear();
            DataBase.NodeAEV.MethodsForGL = DataBase.FileAEV.MethodsForGL;
            DataBase.NodeAEV.ExtrasMethodsForGL = DataBase.FileAEV.ExtrasMethodsForGL;
            DataBase.NodeAEV.PropertyMethods = DataBase.FileAEV.Methods;
            DataBase.NodeAEV.DisplayMethods = DataBase.FileAEV.DisplayMethods;
            DataBase.NodeAEV.MoveMethods = DataBase.FileAEV.MoveMethods;
            DataBase.NodeAEV.ChangeAmountMethods = DataBase.FileAEV.ChangeAmountMethods;
            DataBase.Extras.AddAll();
            GC.Collect();
        }

        #endregion

        #region Clear

        public static void ClearESL()
        {
            DataBase.NodeESL.Nodes.Clear();
            DataBase.NodeESL.MethodsForGL = null;
            DataBase.NodeESL.PropertyMethods = null;
            DataBase.NodeESL.DisplayMethods = null;
            DataBase.NodeESL.MoveMethods = null;
            DataBase.FileESL = null;
            GC.Collect();
        }

        public static void ClearETS()
        {
            DataBase.NodeETS.Nodes.Clear();
            DataBase.NodeETS.MethodsForGL = null;
            DataBase.NodeETS.PropertyMethods = null;
            DataBase.NodeETS.DisplayMethods = null;
            DataBase.NodeETS.MoveMethods = null;
            DataBase.NodeETS.ChangeAmountMethods = null;
            DataBase.FileETS = null;
            GC.Collect();
        }

        public static void ClearITA()
        {      
            DataBase.Extras.ClearITAs();
            DataBase.NodeITA.Nodes.Clear();
            DataBase.NodeITA.MethodsForGL = null;
            DataBase.NodeITA.ExtrasMethodsForGL = null;
            DataBase.NodeITA.PropertyMethods = null;
            DataBase.NodeITA.DisplayMethods = null;
            DataBase.NodeITA.MoveMethods = null;
            DataBase.NodeITA.ChangeAmountMethods = null;
            DataBase.FileITA = null;
            DataBase.Extras.SetStartRefInteractionTypeContent();
            GC.Collect();
        }

        public static void ClearAEV()
        {
            DataBase.Extras.ClearAll();
            DataBase.NodeAEV.Nodes.Clear();
            DataBase.NodeAEV.MethodsForGL = null;
            DataBase.NodeAEV.ExtrasMethodsForGL = null;
            DataBase.NodeAEV.PropertyMethods = null;
            DataBase.NodeAEV.DisplayMethods = null;
            DataBase.NodeAEV.MoveMethods = null;
            DataBase.NodeAEV.ChangeAmountMethods = null;
            DataBase.FileAEV = null;
            DataBase.Extras.AddAll();
            DataBase.Extras.SetStartRefInteractionTypeContent();
            GC.Collect();
        }

        public static void ClearDSE()
        {
            DataBase.NodeDSE.Nodes.Clear();
            DataBase.NodeDSE.ChangeAmountMethods = null;
            DataBase.NodeDSE.PropertyMethods = null;
            DataBase.NodeDSE.MoveMethods = null;
            DataBase.FileDSE = null;
            GC.Collect();
        }

        public static void ClearFSE()
        {
            DataBase.NodeFSE.Nodes.Clear();
            DataBase.NodeFSE.ChangeAmountMethods = null;
            DataBase.NodeFSE.PropertyMethods = null;
            DataBase.NodeFSE.MoveMethods = null;
            DataBase.FileFSE = null;
            GC.Collect();
        }

        public static void ClearSAR()
        {
            DataBase.NodeSAR.Nodes.Clear();
            DataBase.NodeSAR.ChangeAmountMethods = null;
            DataBase.NodeSAR.PropertyMethods = null;
            DataBase.NodeSAR.MoveMethods = null;
            DataBase.FileSAR = null;
            GC.Collect();
        }

        public static void ClearEAR()
        {
            DataBase.NodeEAR.Nodes.Clear();
            DataBase.NodeEAR.ChangeAmountMethods = null;
            DataBase.NodeEAR.PropertyMethods = null;
            DataBase.NodeEAR.MoveMethods = null;
            DataBase.FileEAR = null;
            GC.Collect();
        }

        public static void ClearOSD()
        {
            if (DataBase.NodeOSD == null) return;
            DataBase.NodeOSD.Nodes.Clear();
            DataBase.NodeOSD.ChangeAmountMethods = null;
            DataBase.NodeOSD.MoveMethods = null;
            DataBase.FileOSD = null;
        }

        public static void ClearANM()
        {
            if (DataBase.NodeANM == null) return;
            DataBase.NodeANM.Nodes.Clear();
            DataBase.NodeANM.ChangeAmountMethods = null;
            DataBase.NodeANM.MoveMethods = null;
            DataBase.FileANM = null;
        }

        public static void ClearSMD()
        {
            SmdEditor.Unload();
            if (DataBase.NodeSMD == null) return;
            DataBase.NodeSMD.Nodes.Clear();
            DataBase.NodeSMD.ChangeAmountMethods = null;
            DataBase.NodeSMD.MoveMethods = null;
            DataBase.FileSMD = null;
        }

        public static void ClearSLD()
        {
            if (DataBase.NodeSLD == null) return;
            DataBase.NodeSLD.Nodes.Clear();
            DataBase.NodeSLD.ChangeAmountMethods = null;
            DataBase.NodeSLD.MoveMethods = null;
            DataBase.FileSLD = null;
            SldPreview.Unload();
        }

        public static void ClearSHD()
        {
            DataBase.NodeSHD.Nodes.Clear();
            DataBase.NodeSHD.ChangeAmountMethods = null;
            DataBase.NodeSHD.MoveMethods = null;
            DataBase.FileSHD = null;
            GC.Collect();
        }

        public static void ClearSAT() { ClearCollision(DataBase.NodeSAT); DataBase.FileSAT = null; }
        public static void ClearEAT() { ClearCollision(DataBase.NodeEAT); DataBase.FileEAT = null; }

        private static void ClearCollision(NewAge_Collision_NodeGroup node)
        {
            node.Nodes.Clear();
            node.ChangeAmountMethods = null;
            node.MoveMethods = null;
            GC.Collect();
        }

        public static void ClearBLK()
        {
            foreach (NewAge_BLK_NodeGroup g in new NewAge_BLK_NodeGroup[] { DataBase.NodeBLKConnect, DataBase.NodeBLKArea, DataBase.NodeBLKVolume })
            {
                g.Nodes.Clear();
                g.ChangeAmountMethods = null;
                g.MoveMethods = null;
                g.MethodsForGL = null;
            }
            DataBase.FileBLK = null;
            GC.Collect();
        }

        public static void ClearEMI()
        {
            DataBase.NodeEMI.Nodes.Clear();
            DataBase.NodeEMI.ChangeAmountMethods = null;
            DataBase.NodeEMI.PropertyMethods = null;
            DataBase.NodeEMI.MoveMethods = null;
            DataBase.FileEMI = null;
            GC.Collect();
        }

        public static void ClearAVL()
        {
            DataBase.NodeAVL.Nodes.Clear();
            DataBase.NodeAVL.PropertyMethods = null;
            DataBase.NodeAVL.DisplayMethods = null;
            DataBase.NodeAVL.MoveMethods = null;
            DataBase.NodeAVL.ChangeAmountMethods = null;
            DataBase.FileAVL = null;
            GC.Collect();
        }

        public static void ClearSMX()
        {
            DataBase.NodeSMX.Nodes.Clear();
            DataBase.NodeSMX.PropertyMethods = null;
            DataBase.NodeSMX.DisplayMethods = null;
            DataBase.NodeSMX.MoveMethods = null;
            DataBase.NodeSMX.ChangeAmountMethods = null;
            DataBase.FileSMX = null;
            ApplySmxToRoom(); // back to the .SMX the room was opened with
        }

        /// <summary>
        /// Pushes the SMX records to the opened room (culling, LightSwitch, material colour, lighting bake).
        /// Uses the SMX file of the Tree when one is loaded, otherwise the .SMX the room was opened with.
        /// Draw order (OpacityHierarchy) is only read when the room is opened.
        /// </summary>
        public static void ApplySmxToRoom()
        {
            Room room = DataBase.SelectedRoom;
            if (room == null) { return; }
            try
            {
                List<byte[]> lines;
                if (Globals.HideSmx)
                {
                    lines = new List<byte[]>();
                }
                else if (DataBase.FileSMX != null)
                {
                    lines = DataBase.FileSMX.GetLines();
                    // SMX records hidden with H / Hide Selected stop acting on the room (Show In Game preview), like Hide SMX does for all
                    if (DataBase.HiddenNodes.Count > 0)
                    {
                        List<byte[]> visible = new List<byte[]>(lines.Count);
                        foreach (System.Windows.Forms.TreeNode n in DataBase.NodeSMX.Nodes)
                        {
                            Re4QuadExtremeEditor.src.Class.TreeNodeObj.Object3D o = n as Re4QuadExtremeEditor.src.Class.TreeNodeObj.Object3D;
                            if (o != null && o.ObjLineRef < lines.Count && !DataBase.HiddenNodes.ContainsKey(n.GetHashCode())) visible.Add(lines[o.ObjLineRef]);
                        }
                        lines = visible;
                    }
                }
                else if (!string.IsNullOrEmpty(room.LoadedSmxPath) && File.Exists(room.LoadedSmxPath))
                {
                    byte[] header; List<SmxEditableEntry> list;
                    SmxFileIO.Read(room.LoadedSmxPath, out header, out list);
                    lines = SmxFileIO.ToLines(list);
                }
                else
                {
                    lines = new List<byte[]>();
                }
                room.ApplySmxEntries(RoomSmdLoader.BuildSmxEntries(lines));
            }
            catch (Exception)
            {
                // the room keeps what it had; a broken SMX must never crash the editor
            }
        }

        public static void ClearRTP()
        {
            DataBase.NodeRTP.Nodes.Clear();
            DataBase.NodeRTP.MethodsForGL = null;
            DataBase.NodeRTP.PropertyMethods = null;
            DataBase.NodeRTP.DisplayMethods = null;
            DataBase.NodeRTP.MoveMethods = null;
            DataBase.NodeRTP.ChangeAmountMethods = null;
            DataBase.FileRTP = null;
            GC.Collect();
        }

        public static void ClearESE()
        {
            DataBase.NodeESE.Nodes.Clear();
            DataBase.NodeESE.ChangeAmountMethods = null;
            DataBase.NodeESE.PropertyMethods = null;
            DataBase.NodeESE.MoveMethods = null;
            DataBase.FileESE = null;
            GC.Collect();
        }

        public static void ClearLIT()
        {
            DataBase.NodeLIT_Groups.Nodes.Clear();
            DataBase.NodeLIT_Groups.MoveMethods = null;
            DataBase.NodeLIT_Entrys.Nodes.Clear();
            DataBase.NodeLIT_Entrys.MoveMethods = null;
            DataBase.FileLIT = null;
            GC.Collect();
        }

        public static void ClearEFF()
        {
            DataBase.NodeEFF_Table0.Nodes.Clear();
            DataBase.NodeEFF_Table0.MoveMethods = null;
            DataBase.NodeEFF_Table1.Nodes.Clear();
            DataBase.NodeEFF_Table1.MoveMethods = null;
            DataBase.NodeEFF_Table2.Nodes.Clear();
            DataBase.NodeEFF_Table2.MoveMethods = null;
            DataBase.NodeEFF_Table3.Nodes.Clear();
            DataBase.NodeEFF_Table3.MoveMethods = null;
            DataBase.NodeEFF_Table4.Nodes.Clear();
            DataBase.NodeEFF_Table4.MoveMethods = null;
            DataBase.NodeEFF_Table6.Nodes.Clear();
            DataBase.NodeEFF_Table6.MoveMethods = null;
            DataBase.NodeEFF_Table7_Effect_0.Nodes.Clear();
            DataBase.NodeEFF_Table8_Effect_1.Nodes.Clear();
            DataBase.NodeEFF_EffectEntry.Nodes.Clear();
            DataBase.NodeEFF_EffectEntry.MoveMethods = null;
            DataBase.NodeEFF_Table9.Nodes.Clear();
            DataBase.FileEFF = null;
            GC.Collect();
        }


        #endregion

        #region save as

        public static void SaveFileESL(FileStream stream) 
        {
            if (DataBase.FileESL != null && DataBase.FileESL.Lines != null)
            {
                ushort[] Order = DataBase.FileESL.Lines.Keys.ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = DataBase.FileESL.Lines[Order[i]];
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileESL.EndFile != null && DataBase.FileESL.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileESL.EndFile, 0, DataBase.FileESL.EndFile.Length);
                }
            }
        }

        public static void SaveFileETS(FileStream stream)
        {
            if (DataBase.FileETS != null && DataBase.FileETS.Lines != null)
            {
                byte[] lenght = BitConverter.GetBytes(DataBase.FileETS.Lines.Count);
                DataBase.FileETS.StartFile[0] = lenght[0];
                DataBase.FileETS.StartFile[1] = lenght[1];

                stream.Write(DataBase.FileETS.StartFile, 0, DataBase.FileETS.StartFile.Length);

                var nodes = DataBase.NodeETS.Nodes.Cast<Object3D>();
                ushort[] Order = (from obj in nodes select obj.ObjLineRef).ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = DataBase.FileETS.Lines[Order[i]];
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileETS.EndFile != null && DataBase.FileETS.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileETS.EndFile, 0, DataBase.FileETS.EndFile.Length);
                }
            }
        }

        public static void SaveFileITA(FileStream stream)
        {
            if (DataBase.FileITA != null && DataBase.FileITA.Lines != null)
            {
                byte[] lenght = BitConverter.GetBytes(DataBase.FileITA.Lines.Count);
                DataBase.FileITA.StartFile[6] = lenght[0];
                DataBase.FileITA.StartFile[7] = lenght[1];

                stream.Write(DataBase.FileITA.StartFile, 0, DataBase.FileITA.StartFile.Length);

                var nodes = DataBase.NodeITA.Nodes.Cast<Object3D>();
                ushort[] Order = (from obj in nodes select obj.ObjLineRef).ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = DataBase.FileITA.Lines[Order[i]];
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileITA.EndFile != null && DataBase.FileITA.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileITA.EndFile, 0, DataBase.FileITA.EndFile.Length);
                }
            }
        }

        public static void SaveFileAEV(FileStream stream)
        {
            if (DataBase.FileAEV != null && DataBase.FileAEV.Lines != null)
            {
                byte[] lenght = BitConverter.GetBytes(DataBase.FileAEV.Lines.Count);
                DataBase.FileAEV.StartFile[6] = lenght[0];
                DataBase.FileAEV.StartFile[7] = lenght[1];

                stream.Write(DataBase.FileAEV.StartFile, 0, DataBase.FileAEV.StartFile.Length);

                var nodes = DataBase.NodeAEV.Nodes.Cast<Object3D>();
                ushort[] Order = (from obj in nodes select obj.ObjLineRef).ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = DataBase.FileAEV.Lines[Order[i]];
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileAEV.EndFile != null && DataBase.FileAEV.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileAEV.EndFile, 0, DataBase.FileAEV.EndFile.Length);
                }
            }
        }

        #endregion

        #region saveConvert

        public static void SaveConvertFileETS(FileStream stream) 
        {
            if (DataBase.FileETS != null && DataBase.FileETS.Lines != null)
            {
                byte[] lenght = BitConverter.GetBytes(DataBase.FileETS.Lines.Count);
                DataBase.FileETS.StartFile[0] = lenght[0];
                DataBase.FileETS.StartFile[1] = lenght[1];

                stream.Write(DataBase.FileETS.StartFile, 0, DataBase.FileETS.StartFile.Length);

                var nodes = DataBase.NodeETS.Nodes.Cast<Object3D>();
                ushort[] Order = (from obj in nodes select obj.ObjLineRef).ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = ConvertLineETS(DataBase.FileETS.Lines[Order[i]], DataBase.FileETS.GetRe4Version);
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileETS.EndFile != null && DataBase.FileETS.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileETS.EndFile, 0, DataBase.FileETS.EndFile.Length);
                }
            }
        }

        private static byte[] ConvertLineETS(byte[] line, Re4Version from) 
        {
            if (from == Re4Version.Classic) // convert to UHD
            {
                byte[] res = new byte[40]; // UHD lenght;
                //ETCMODEL_ID
                res[0x00] = line[0x30];
                res[0x01] = line[0x31];
                //ETS_ID
                res[0x02] = line[0x32];
                res[0x03] = line[0x33];
                //U_TTS
                line.Take(12).ToArray().CopyTo(res, 0x4);
                //angle
                line.Skip(0X10).Take(12).ToArray().CopyTo(res, 0x10);
                //position
                line.Skip(0x20).Take(12).ToArray().CopyTo(res, 0x1C);

                return res;
            }
            else if (from == Re4Version.UHD) // Convert To Classic
            {
                byte[] res = new byte[64]; //classic lenght
                //ETCMODEL_ID
                res[0x30] = line[0x00];
                res[0x31] = line[0x01];
                //ETS_ID
                res[0x32] = line[0x02];
                res[0x33] = line[0x03];
                //U_TTS
                line.Skip(0x4).Take(12).ToArray().CopyTo(res, 0);
                //angle
                line.Skip(0X10).Take(12).ToArray().CopyTo(res, 0x10);
                //position
                line.Skip(0x1C).Take(12).ToArray().CopyTo(res, 0x20);

                return res;
            }
            // from == null
            return line;
        }



        public static void SaveConvertFileITA(FileStream stream)
        {
            if (DataBase.FileITA != null && DataBase.FileITA.Lines != null)
            {
                byte[] lenght = BitConverter.GetBytes(DataBase.FileITA.Lines.Count);
                DataBase.FileITA.StartFile[6] = lenght[0];
                DataBase.FileITA.StartFile[7] = lenght[1];

                stream.Write(DataBase.FileITA.StartFile, 0, DataBase.FileITA.StartFile.Length);

                var nodes = DataBase.NodeITA.Nodes.Cast<Object3D>();
                ushort[] Order = (from obj in nodes select obj.ObjLineRef).ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = ConvertLineSpecial(DataBase.FileITA.Lines[Order[i]], DataBase.FileITA.GetRe4Version, DataBase.FileITA.GetSpecialFileFormat);
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileITA.EndFile != null && DataBase.FileITA.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileITA.EndFile, 0, DataBase.FileITA.EndFile.Length);
                }
            }
        }

        public static void SaveConvertFileAEV(FileStream stream)
        {
            if (DataBase.FileAEV != null && DataBase.FileAEV.Lines != null)
            {
                byte[] lenght = BitConverter.GetBytes(DataBase.FileAEV.Lines.Count);
                DataBase.FileAEV.StartFile[6] = lenght[0];
                DataBase.FileAEV.StartFile[7] = lenght[1];

                stream.Write(DataBase.FileAEV.StartFile, 0, DataBase.FileAEV.StartFile.Length);

                var nodes = DataBase.NodeAEV.Nodes.Cast<Object3D>();
                ushort[] Order = (from obj in nodes select obj.ObjLineRef).ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = ConvertLineSpecial(DataBase.FileAEV.Lines[Order[i]], DataBase.FileAEV.GetRe4Version, DataBase.FileAEV.GetSpecialFileFormat);
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileAEV.EndFile != null && DataBase.FileAEV.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileAEV.EndFile, 0, DataBase.FileAEV.EndFile.Length);
                }
            }
        }

        private static byte[] ConvertLineSpecial(byte[] line, Re4Version from, SpecialFileFormat fileFormat) 
        {
            byte[] res = new byte[0];

            Re4Version to = Re4Version.Null;

            if (from == Re4Version.Classic) // to UHD
            {
                to = Re4Version.UHD;
                res = new byte[156];
              
            }
            else if (from == Re4Version.UHD) // to classic
            {
                to = Re4Version.Classic;
                if (fileFormat == SpecialFileFormat.AEV)
                {
                    res = new byte[160];
                }
                else if (fileFormat == SpecialFileFormat.ITA)
                {
                    res = new byte[176];
                }
            }

            //start line fixo
            line.Take(0x5C).ToArray().CopyTo(res, 0);

            //
            byte specialType = line[0x35];

            switch (specialType)
            {
                case 0x03: //T03_Items
                    if (to == Re4Version.Classic)
                    {
                        line.Skip(0x5C).Take(28).ToArray().CopyTo(res, 0x60);
                        res[0x7C] = 0x3F;
                        res[0x7D] = 0x80;
                        //res[0x7E] = 0x00;
                        //res[0x7F] = 0x00;
                        line.Skip(0x78).Take(28).ToArray().CopyTo(res, 0x84);
                        if (fileFormat == SpecialFileFormat.ITA)
                        {
                            line.Skip(0x94).Take(8).ToArray().CopyTo(res, 0xA0);
                        }
                        if (BitConverter.ToUInt32(res, 0x6C) == 0x0)
                        {
                            res[0x6C] = 0x3F;
                            res[0x6D] = 0x80;
                            res[0x6E] = 0x00;
                            res[0x6F] = 0x00;
                        }
                    }
                    else if (to == Re4Version.UHD)
                    {
                        line.Skip(0x60).Take(28).ToArray().CopyTo(res, 0x5C);
                        line.Skip(0x84).Take(28).ToArray().CopyTo(res, 0x78);
                        if (fileFormat == SpecialFileFormat.ITA)
                        {
                            line.Skip(0xA0).Take(8).ToArray().CopyTo(res, 0x94);
                        }
                        if (BitConverter.ToUInt32(res, 0x68) == 0x803F)
                        {
                            res[0x68] = 0x00;
                            res[0x69] = 0x00;
                            res[0x6A] = 0x00;
                            res[0x6B] = 0x00;

                        }
                    }
                        break;
                case 0x13: //T13_LocalTeleportation 
                case 0x10: //T10_FixedLadderClimbUp
                    if (to == Re4Version.Classic)
                    {
                        line.Skip(0x5C).Take(12).ToArray().CopyTo(res, 0x60);
                        res[0x6C] = 0x3F;
                        res[0x6D] = 0x80;
                        //res[0x6E] = 0x00;
                        //res[0x6F] = 0x00;
                        line.Skip(0x68).Take(48).ToArray().CopyTo(res, 0x70);
                    }
                    else if (to == Re4Version.UHD)
                    {
                        line.Skip(0x60).Take(12).ToArray().CopyTo(res, 0x5C);
                        line.Skip(0x70).Take(48).ToArray().CopyTo(res, 0x68);
                    }
                    break;
                case 0x12: //T12_AshleyHideCommand
                    if (to == Re4Version.Classic)
                    {
                        line.Skip(0x80).Take(12).ToArray().CopyTo(res,0x60);
                        res[0x6C] = 0x3F;
                        res[0x6D] = 0x80;
                        //res[0x6E] = 0x00;
                        //res[0x6F] = 0x00;
                        line.Skip(0x5C).Take(36).ToArray().CopyTo(res, 0x70);
                        line.Skip(0x8C).Take(12).ToArray().CopyTo(res, 0x94);
                    }
                    else if (to == Re4Version.UHD)
                    {
                        line.Skip(0x70).Take(36).ToArray().CopyTo(res, 0x5C);
                        line.Skip(0x60).Take(12).ToArray().CopyTo(res, 0x80);
                        line.Skip(0x94).Take(12).ToArray().CopyTo(res, 0x8C);
                    }
                    break;
                case 0x15: //T15_AdaGrappleGun
                    if (to == Re4Version.Classic)
                    {
                        line.Skip(0x5C).Take(12).ToArray().CopyTo(res,0x60);
                        res[0x6C] = 0x3F;
                        res[0x6D] = 0x80;
                        //res[0x6E] = 0x00;
                        //res[0x6F] = 0x00;
                        line.Skip(0x68).Take(12).ToArray().CopyTo(res, 0x70);
                        res[0x7C] = 0x3F;
                        res[0x7D] = 0x80;
                        //res[0x7E] = 0x00;
                        //res[0x7F] = 0x00;
                        line.Skip(0x74).Take(12).ToArray().CopyTo(res, 0x80);
                        res[0x8C] = 0x3F;
                        res[0x8D] = 0x80;
                        //res[0x8E] = 0x00;
                        //res[0x8F] = 0x00;
                        line.Skip(0x80).Take(16).ToArray().CopyTo(res, 0x90);
                    }
                    else if (to == Re4Version.UHD)
                    {
                        line.Skip(0x60).Take(12).ToArray().CopyTo(res, 0x5C);
                        line.Skip(0x70).Take(12).ToArray().CopyTo(res, 0x68);
                        line.Skip(0x80).Take(12).ToArray().CopyTo(res, 0x74);
                        line.Skip(0x90).Take(16).ToArray().CopyTo(res, 0x80);
                    }
                    break;
                //case 0x00: //T00_GeneralPurpose 
                //case 0x01: //T01_WarpDoor
                //case 0x02: //T02_CutSceneEvents
                //case 0x04: //T04_GroupedEnemyTrigger
                //case 0x05: //T05_Message
                //case 0x06: //T06_MulitTriggerZone
                //case 0x07: //T07_Unused
                //case 0x08: //T08_TypeWriter
                //case 0x09: //T09_Unused
                //case 0x0A: //T0A_DamagesThePlayer
                //case 0x0B: //T0B_FalseCollision
                //case 0x0C: //T0C_Unused
                //case 0x0D: //T0D_Unknown
                //case 0x0E: //T0E_Crouch
                //case 0x0F: //T0F_Unused
                //case 0x11: //T11_ItemDependentEvents
                //case 0x14: //T14_UsedForElevators
                default:
                    if (to == Re4Version.Classic)
                    {
                        line.Skip(0x5C).Take(64).ToArray().CopyTo(res, 0x60);
                    }
                    else if (to == Re4Version.UHD)
                    {
                        line.Skip(0x60).Take(64).ToArray().CopyTo(res, 0x5C);
                    }
                    break;
            }


            if (res.Length != 0)
            {
                return res;
            }
            return line;
        }

#endregion

        #region NewAge File Methods

        public static void LoadFileDSE(FileStream file, FileInfo fileInfo) 
        {
            File_DSE_Group dse = new File_DSE_Group();
            byte[] header = new byte[4];
            int offset = file.Read(header, 0, 4);
            ushort Amount = BitConverter.ToUInt16(header, 0x00);

            if (Amount > Consts.AmountLimitDSE)
            {
                Amount = Consts.AmountLimitDSE;
            }

            ushort i = 0;
            for (; i < Amount; i++)
            {
                byte[] res = new byte[12];
                offset = file.Read(res, 0, 12);
                dse.Lines.Add(i, res);

                if (offset > fileInfo.Length)
                {
                    break;
                }
            }

            if (i < Amount)
            {
                for (; i < Amount; i++)
                {
                    dse.Lines.Add(i, new byte[12]);
                }
            }

            if (fileInfo.Length > 4 + (Amount * 12))
            {
                dse.EndFile = new byte[fileInfo.Length - (4 + (Amount * 12))];
                file.Read(dse.EndFile, 0, (int)fileInfo.Length - (4 + (Amount * 12)));
            }

            dse.IdForNewLine = i;

            DataBase.FileDSE = null;
            DataBase.FileDSE = dse;

            DataBase.NodeDSE.Nodes.Clear();
            DataBase.NodeDSE.PropertyMethods = DataBase.FileDSE.Methods;
            DataBase.NodeDSE.DisplayMethods = DataBase.FileDSE.DisplayMethods;
            DataBase.NodeDSE.MoveMethods = DataBase.FileDSE.MoveMethods;
            DataBase.NodeDSE.ChangeAmountMethods = DataBase.FileDSE.ChangeAmountMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < Amount; iN++)
            {
                Object3D o = Object3D.CreateNewInstance(GroupType.DSE, iN);
                nodes.Add(o);
            }
            DataBase.NodeDSE.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeDSE.Expand();
            GC.Collect();
        }

        public static void LoadFileFSE(FileStream file, FileInfo fileInfo)
        {
            File_FSE_Group fse = new File_FSE_Group();
           
            byte[] header = new byte[16];
            int offset = file.Read(header, 0, 16);
            ushort Amount = BitConverter.ToUInt16(header, 0x06);
            fse.StartFile = header;

            if (Amount > Consts.AmountLimitFSE)
            {
                Amount = Consts.AmountLimitFSE;
                byte[] b = BitConverter.GetBytes(Amount);
                fse.StartFile[0x06] = b[0];
                fse.StartFile[0x07] = b[1];
            }

            ushort i = 0;
            for (; i < Amount; i++)
            {
                byte[] res = new byte[132];
                offset = file.Read(res, 0, 132);
                fse.Lines.Add(i, res);

                if (offset > fileInfo.Length)
                {
                    break;
                }
            }

            if (i < Amount)
            {
                for (; i < Amount; i++)
                {
                    fse.Lines.Add(i, new byte[132]);
                }
            }

            if (fileInfo.Length > 16 + (Amount * 132))
            {
                fse.EndFile = new byte[fileInfo.Length - (16 + (Amount * 132))];
                file.Read(fse.EndFile, 0, (int)fileInfo.Length - (16 + (Amount * 132)));
            }

            fse.IdForNewLine = i;
            fse.SetStartIdexContent();

            DataBase.FileFSE = null;
            DataBase.FileFSE = fse;

            DataBase.NodeFSE.Nodes.Clear();
            DataBase.NodeFSE.MethodsForGL = DataBase.FileFSE.MethodsForGL;
            DataBase.NodeFSE.PropertyMethods = DataBase.FileFSE.Methods;
            DataBase.NodeFSE.DisplayMethods = DataBase.FileFSE.DisplayMethods;
            DataBase.NodeFSE.MoveMethods = DataBase.FileFSE.MoveMethods;
            DataBase.NodeFSE.ChangeAmountMethods = DataBase.FileFSE.ChangeAmountMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < Amount; iN++)
            {
                Object3D o = Object3D.CreateNewInstance(GroupType.FSE, iN);
                nodes.Add(o);
            }
            DataBase.NodeFSE.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeFSE.Expand();
            GC.Collect();
        }

        public static void LoadFileSAR(FileStream file, FileInfo fileInfo)
        {
            File_ESAR_Group sar = new File_ESAR_Group(EsarFileFormat.SAR);

            byte[] header = new byte[16];
            int ofsart = file.Read(header, 0, 16);
            ushort Amount = (ushort)BitConverter.ToUInt32(header, 0x00);
            sar.StartFile = header;

            if (Amount > Consts.AmountLimitSAR)
            {
                Amount = Consts.AmountLimitSAR;
                byte[] b = BitConverter.GetBytes(Amount);
                sar.StartFile[0x00] = b[0];
                sar.StartFile[0x01] = b[1];
                sar.StartFile[0x02] = 0x00;
                sar.StartFile[0x03] = 0x00;
            }

            ushort i = 0;
            for (; i < Amount; i++)
            {
                byte[] res = new byte[216];
                ofsart = file.Read(res, 0, 216);
                sar.Lines.Add(i, res);

                if (ofsart > fileInfo.Length)
                {
                    break;
                }
            }

            if (i < Amount)
            {
                for (; i < Amount; i++)
                {
                    sar.Lines.Add(i, new byte[216]);
                }
            }

            if (fileInfo.Length > 16 + (Amount * 216))
            {
                sar.EndFile = new byte[fileInfo.Length - (16 + (Amount * 216))];
                file.Read(sar.EndFile, 0, (int)fileInfo.Length - (16 + (Amount * 216)));
            }

            sar.IdForNewLine = i;
            sar.SetStartIdexContent();

            DataBase.FileSAR = null;
            DataBase.FileSAR = sar;

            DataBase.NodeSAR.Nodes.Clear();
            DataBase.NodeSAR.MethodsForGL = DataBase.FileSAR.MethodsForGL;
            DataBase.NodeSAR.PropertyMethods = DataBase.FileSAR.Methods;
            DataBase.NodeSAR.DisplayMethods = DataBase.FileSAR.DisplayMethods;
            DataBase.NodeSAR.MoveMethods = DataBase.FileSAR.MoveMethods;
            DataBase.NodeSAR.ChangeAmountMethods = DataBase.FileSAR.ChangeAmountMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < Amount; iN++)
            {
                Object3D o = Object3D.CreateNewInstance(GroupType.SAR, iN);
                nodes.Add(o);
            }
            DataBase.NodeSAR.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeSAR.Expand();
            GC.Collect();
        }

        public static void LoadFileEAR(FileStream file, FileInfo fileInfo) 
        {
            File_ESAR_Group ear = new File_ESAR_Group(EsarFileFormat.EAR);

            byte[] header = new byte[16];
            int ofeart = file.Read(header, 0, 16);
            ushort Amount = (ushort)BitConverter.ToUInt32(header, 0x00);
            ear.StartFile = header;

            if (Amount > Consts.AmountLimitEAR)
            {
                Amount = Consts.AmountLimitEAR;
                byte[] b = BitConverter.GetBytes(Amount);
                ear.StartFile[0x00] = b[0];
                ear.StartFile[0x01] = b[1];
                ear.StartFile[0x02] = 0x00;
                ear.StartFile[0x03] = 0x00;
            }

            ushort i = 0;
            for (; i < Amount; i++)
            {
                byte[] res = new byte[152];
                ofeart = file.Read(res, 0, 152);
                ear.Lines.Add(i, res);

                if (ofeart > fileInfo.Length)
                {
                    break;
                }
            }

            if (i < Amount)
            {
                for (; i < Amount; i++)
                {
                    ear.Lines.Add(i, new byte[152]);
                }
            }

            if (fileInfo.Length > 16 + (Amount * 152))
            {
                ear.EndFile = new byte[fileInfo.Length - (16 + (Amount * 152))];
                file.Read(ear.EndFile, 0, (int)fileInfo.Length - (16 + (Amount * 152)));
            }

            ear.IdForNewLine = i;
            ear.SetStartIdexContent();

            DataBase.FileEAR = null;
            DataBase.FileEAR = ear;

            DataBase.NodeEAR.Nodes.Clear();
            DataBase.NodeEAR.MethodsForGL = DataBase.FileEAR.MethodsForGL;
            DataBase.NodeEAR.PropertyMethods = DataBase.FileEAR.Methods;
            DataBase.NodeEAR.DisplayMethods = DataBase.FileEAR.DisplayMethods;
            DataBase.NodeEAR.MoveMethods = DataBase.FileEAR.MoveMethods;
            DataBase.NodeEAR.ChangeAmountMethods = DataBase.FileEAR.ChangeAmountMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < Amount; iN++)
            {
                Object3D o = Object3D.CreateNewInstance(GroupType.EAR, iN);
                nodes.Add(o);
            }
            DataBase.NodeEAR.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeEAR.Expand();
            GC.Collect();
        }

        public static void LoadFileSMD(FileStream file, FileInfo fileInfo)
        {
            File_SMD_Group smd = File_SMD_Group.Load(file, fileInfo);
            if (smd == null)
            {
                MessageBox.Show(Lang.GetText(eLang.NewFormatInvalidSMD));
                return;
            }
            SetFileSMD(smd);
        }

        /// <summary>A new map without models. Its textures come from this pack (44000303 = room r303).</summary>
        public static void NewFileSMD(uint packId) { SetFileSMD(File_SMD_Group.NewFile(packId)); }

        private static void SetFileSMD(File_SMD_Group smd)
        {
            SmdEditor.Unload();
            DataBase.FileSMD = smd;
            DataBase.NodeSMD.DisplayMethods = smd.DisplayMethods;
            DataBase.NodeSMD.MoveMethods = smd.MoveMethods;
            DataBase.NodeSMD.ChangeAmountMethods = smd.ChangeAmountMethods;

            DataBase.NodeSMD.Nodes.Clear();
            List<System.Windows.Forms.TreeNode> nodes = new List<System.Windows.Forms.TreeNode>();
            foreach (ushort id in smd.Lines.Keys.OrderBy(x => x)) nodes.Add(Object3D.CreateNewInstance(GroupType.SMD, id));
            DataBase.NodeSMD.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeSMD.Expand();
        }

        public static void SaveFileSMD(FileStream stream)
        {
            if (DataBase.FileSMD == null) return;
            DataBase.FileSMD.Save(stream, DataBase.NodeSMD.Nodes.Cast<Object3D>().Select(o => o.ObjLineRef).ToList());
        }

        public static void LoadFileSLD(FileStream file, FileInfo fileInfo)
        {
            File_SLD_Group sld = File_SLD_Group.Load(file, fileInfo);
            DataBase.FileSLD = sld;
            DataBase.NodeSLD.DisplayMethods = sld.DisplayMethods;
            DataBase.NodeSLD.MoveMethods = sld.MoveMethods;
            DataBase.NodeSLD.ChangeAmountMethods = sld.ChangeAmountMethods;

            DataBase.NodeSLD.Nodes.Clear();
            List<Object3D> nodes = new List<Object3D>();
            foreach (ushort id in sld.Lines.Keys.OrderBy(x => x)) nodes.Add(Object3D.CreateNewInstance(GroupType.SLD, id));
            DataBase.NodeSLD.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeSLD.Expand();

            // NNNN.SLD + NNNN.BIN + NNNN.TPL: the model next to the SLD is loaded automatically
            SldPreview.LoadModelNextTo(fileInfo.FullName);
            GC.Collect();
        }

        public static void LoadFileOSD(FileStream file, FileInfo fileInfo)
        {
            File_OSD_Group osd = File_OSD_Group.Load(file, fileInfo);
            DataBase.FileOSD = osd;
            DataBase.NodeOSD.DisplayMethods = osd.DisplayMethods;
            DataBase.NodeOSD.MoveMethods = osd.MoveMethods;
            DataBase.NodeOSD.ChangeAmountMethods = osd.ChangeAmountMethods;

            DataBase.NodeOSD.Nodes.Clear();
            List<Object3D> nodes = new List<Object3D>();
            foreach (ushort id in osd.Lines.Keys.OrderBy(x => x)) nodes.Add(Object3D.CreateNewInstance(GroupType.OSD, id));
            DataBase.NodeOSD.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeOSD.Expand();
            GC.Collect();
        }

        public static void LoadFileMDT(FileStream file, FileInfo fileInfo) { SetFileMDT(File_MDT_Group.Load(file, fileInfo)); }

        public static void NewFileMDT() { SetFileMDT(File_MDT_Group.New()); }

        private static void SetFileMDT(File_MDT_Group mdt)
        {
            DataBase.FileMDT = mdt;
            DataBase.NodeMDT.DisplayMethods = mdt.DisplayMethods;
            DataBase.NodeMDT.MoveMethods = mdt.MoveMethods;
            DataBase.NodeMDT.ChangeAmountMethods = mdt.ChangeAmountMethods;
            RebuildNodesMDT();
        }

        /// <summary>One row for each message. Rows that are still right stay the same, so the selection does too.</summary>
        public static void RebuildNodesMDT()
        {
            if (DataBase.FileMDT == null) return;
            var rows = DataBase.NodeMDT.Nodes;
            while (rows.Count > DataBase.FileMDT.Count) rows.RemoveAt(rows.Count - 1);
            if (rows.Cast<Object3D>().Where((row, i) => row.ObjLineRef != i).Any()) rows.Clear();
            rows.AddRange(Enumerable.Range(rows.Count, DataBase.FileMDT.Count - rows.Count).Select(i => (System.Windows.Forms.TreeNode)Object3D.CreateNewInstance(GroupType.MDT, (ushort)i)).ToArray());
        }

        public static void SaveFileMDT(FileStream stream) { DataBase.FileMDT?.Save(stream); }

        public static void ClearMDT()
        {
            DataBase.NodeMDT.Nodes.Clear();
            DataBase.NodeMDT.ChangeAmountMethods = null;
            DataBase.NodeMDT.MoveMethods = null;
            DataBase.FileMDT = null;
        }

        public static void LoadFileANM(FileStream file, FileInfo fileInfo)
        {
            File_ANM_Group anm = File_ANM_Group.Load(file, fileInfo);
            if (anm == null) throw new InvalidDataException(Lang.GetText(eLang.AnmNotSupported));
            SetFileANM(anm);
        }

        public static void NewFileANM() { SetFileANM(new File_ANM_Group()); }

        private static void SetFileANM(File_ANM_Group anm)
        {
            DataBase.FileANM = anm;
            DataBase.NodeANM.DisplayMethods = anm.DisplayMethods;
            DataBase.NodeANM.MoveMethods = anm.MoveMethods;
            DataBase.NodeANM.ChangeAmountMethods = anm.ChangeAmountMethods;
            DataBase.NodeANM.Nodes.Clear();
            DataBase.NodeANM.Nodes.AddRange(anm.Lines.Keys.OrderBy(x => x).Select(id => (System.Windows.Forms.TreeNode)Object3D.CreateNewInstance(GroupType.ANM, id)).ToArray());
            DataBase.NodeANM.Expand();
        }

        public static void SaveFileANM(FileStream stream)
        {
            if (DataBase.FileANM == null) return;
            DataBase.FileANM.Save(stream, DataBase.NodeANM.Nodes.Cast<Object3D>().Select(o => o.ObjLineRef).ToList());
        }

        public static void SaveFileOSD(FileStream stream)
        {
            if (DataBase.FileOSD == null) return;
            DataBase.FileOSD.Save(stream, DataBase.NodeOSD.Nodes.Cast<Object3D>().Select(o => o.ObjLineRef).ToList());
        }

        public static void SaveFileSLD(FileStream stream)
        {
            if (DataBase.FileSLD == null) return;
            DataBase.FileSLD.Save(stream, DataBase.NodeSLD.Nodes.Cast<Object3D>().Select(o => o.ObjLineRef).ToList());
        }

        public static void LoadFileSHD_UHD(FileStream file, FileInfo fileInfo)
        {
            File_SHD_Group shd = File_SHD_Group.Load(file, fileInfo);
            DataBase.FileSHD = shd;
            DataBase.NodeSHD.DisplayMethods = shd.DisplayMethods;
            DataBase.NodeSHD.MoveMethods = shd.MoveMethods;
            DataBase.NodeSHD.ChangeAmountMethods = shd.ChangeAmountMethods;

            DataBase.NodeSHD.Nodes.Clear();
            List<Object3D> nodes = new List<Object3D>();
            foreach (ushort id in shd.Lines.Keys.OrderBy(x => x)) nodes.Add(Object3D.CreateNewInstance(GroupType.SHD, id));
            DataBase.NodeSHD.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeSHD.Expand();
            GC.Collect();
        }

        public static void LoadFileSAT(FileStream file, FileInfo fileInfo) { LoadCollision(file, fileInfo, false); }
        public static void LoadFileEAT(FileStream file, FileInfo fileInfo) { LoadCollision(file, fileInfo, true); }

        private static void LoadCollision(FileStream file, FileInfo fileInfo, bool isEat)
        {
            SetCollision(File_Collision_Group.Load(file, fileInfo, isEat), isEat);
        }

        /// <summary>An empty SAT or EAT.</summary>
        public static void NewFileCollision(bool isEat) { SetCollision(new File_Collision_Group(isEat), isEat); }

        private static void SetCollision(File_Collision_Group col, bool isEat)
        {
            NewAge_Collision_NodeGroup node = isEat ? DataBase.NodeEAT : DataBase.NodeSAT;
            if (isEat) DataBase.FileEAT = col; else DataBase.FileSAT = col;
            node.DisplayMethods = col.DisplayMethods;
            node.MoveMethods = col.MoveMethods;
            node.ChangeAmountMethods = col.ChangeAmountMethods;

            node.Nodes.Clear();
            List<Object3D> nodes = new List<Object3D>();
            GroupType type = isEat ? GroupType.EAT : GroupType.SAT;
            foreach (ushort id in col.Lines.Keys.OrderBy(x => x)) nodes.Add(Object3D.CreateNewInstance(type, id));
            node.Nodes.AddRange(nodes.ToArray());
            node.Expand();
            GC.Collect();
        }

        public static void LoadFileBLK_UHD(FileStream file, FileInfo fileInfo)
        {
            File_BLK_Group blk = File_BLK_Group.Load(file, fileInfo);
            DataBase.FileBLK = blk;

            DataBase.NodeBLKConnect.DisplayMethods = blk.ConnectDisplay;
            DataBase.NodeBLKConnect.MoveMethods = blk.ConnectMove;
            DataBase.NodeBLKConnect.ChangeAmountMethods = blk.ConnectAmount;
            DataBase.NodeBLKArea.DisplayMethods = blk.AreaDisplay;
            DataBase.NodeBLKArea.MoveMethods = blk.AreaMove;
            DataBase.NodeBLKArea.ChangeAmountMethods = blk.AreaAmount;
            DataBase.NodeBLKVolume.DisplayMethods = blk.VolumeDisplay;
            DataBase.NodeBLKVolume.MoveMethods = blk.VolumeMove;
            DataBase.NodeBLKVolume.ChangeAmountMethods = blk.VolumeAmount;
            DataBase.NodeBLKVolume.MethodsForGL = blk.VolumeGL;

            FillBlkNodes(DataBase.NodeBLKConnect, GroupType.BLK_CONNECT, blk.Connect.Keys);
            FillBlkNodes(DataBase.NodeBLKArea, GroupType.BLK_AREA, blk.AreaInfo.Keys);
            FillBlkNodes(DataBase.NodeBLKVolume, GroupType.BLK_VOLUME, blk.Volume.Keys);
            GC.Collect();
        }

        private static void FillBlkNodes(NewAge_BLK_NodeGroup group, GroupType type, IEnumerable<ushort> ids)
        {
            group.Nodes.Clear();
            List<Object3D> nodes = new List<Object3D>();
            foreach (ushort id in ids.OrderBy(x => x)) nodes.Add(Object3D.CreateNewInstance(type, id));
            group.Nodes.AddRange(nodes.ToArray());
            group.Expand();
        }

        public static void LoadFileEMI_UHD(FileStream file, FileInfo fileInfo)
        {
            File_EMI_Group emi = new File_EMI_Group(Re4Version.UHD);

            byte[] header = new byte[8];
            int offset = file.Read(header, 0, 8);
            ushort Amount = (ushort)BitConverter.ToUInt32(header, 0x00);
            emi.StartFile = header;

            if (Amount > Consts.AmountLimitEMI)
            {
                Amount = Consts.AmountLimitEMI;
                byte[] b = BitConverter.GetBytes(Amount);
                emi.StartFile[0x00] = b[0];
                emi.StartFile[0x01] = b[1];
                emi.StartFile[0x02] = 0x00;
                emi.StartFile[0x03] = 0x00;
            }

            ushort i = 0;
            for (; i < Amount; i++)
            {
                byte[] res = new byte[64];
                offset = file.Read(res, 0, 64);
                emi.Lines.Add(i, res);

                if (offset > fileInfo.Length)
                {
                    break;
                }
            }

            if (i < Amount)
            {
                for (; i < Amount; i++)
                {
                    emi.Lines.Add(i, new byte[64]);
                }
            }

            // UHD header = 8 bytes (the old code used 16, the 2007 PS2 size, which dropped the last
            // 8 bytes of any trailing data after the entries).
            if (fileInfo.Length > 8 + (Amount * 64))
            {
                emi.EndFile = new byte[fileInfo.Length - (8 + (Amount * 64))];
                file.Read(emi.EndFile, 0, (int)fileInfo.Length - (8 + (Amount * 64)));
            }

            emi.IdForNewLine = i;

            DataBase.FileEMI = null;
            DataBase.FileEMI = emi;

            DataBase.NodeEMI.Nodes.Clear();
            DataBase.NodeEMI.MethodsForGL = DataBase.FileEMI.MethodsForGL;
            DataBase.NodeEMI.PropertyMethods = DataBase.FileEMI.Methods;
            DataBase.NodeEMI.DisplayMethods = DataBase.FileEMI.DisplayMethods;
            DataBase.NodeEMI.MoveMethods = DataBase.FileEMI.MoveMethods;
            DataBase.NodeEMI.ChangeAmountMethods = DataBase.FileEMI.ChangeAmountMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < Amount; iN++)
            {
                Object3D o = Object3D.CreateNewInstance(GroupType.EMI, iN);
                nodes.Add(o);
            }
            DataBase.NodeEMI.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeEMI.Expand();
            GC.Collect();
        }

        public static void LoadFileAVL(FileStream file, FileInfo fileInfo)
        {
            byte[] all = new byte[file.Length];
            file.Read(all, 0, (int)file.Length);

            File_AVL_Group avl = new File_AVL_Group();
            avl.Load(all);

            DataBase.FileAVL = null;
            DataBase.FileAVL = avl;

            DataBase.NodeAVL.Nodes.Clear();
            DataBase.NodeAVL.PropertyMethods = DataBase.FileAVL.Methods;
            DataBase.NodeAVL.DisplayMethods = DataBase.FileAVL.DisplayMethods;
            DataBase.NodeAVL.MoveMethods = DataBase.FileAVL.MoveMethods;
            DataBase.NodeAVL.ChangeAmountMethods = DataBase.FileAVL.ChangeAmountMethods;

            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < avl.Locks.Count; iN++)
            {
                Object3D o = Object3D.CreateNewInstance(GroupType.AVL, iN);
                nodes.Add(o);
            }
            DataBase.NodeAVL.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeAVL.Expand();
            GC.Collect();
        }

        public static void LoadFileSMX(FileStream file, FileInfo fileInfo)
        {
            byte[] all = new byte[file.Length];
            file.Read(all, 0, (int)file.Length);

            File_SMX_Group smx = new File_SMX_Group();
            smx.Load(all);

            DataBase.FileSMX = null;
            DataBase.FileSMX = smx;

            DataBase.NodeSMX.Nodes.Clear();
            DataBase.NodeSMX.PropertyMethods = DataBase.FileSMX.Methods;
            DataBase.NodeSMX.DisplayMethods = DataBase.FileSMX.DisplayMethods;
            DataBase.NodeSMX.MoveMethods = DataBase.FileSMX.MoveMethods;
            DataBase.NodeSMX.ChangeAmountMethods = DataBase.FileSMX.ChangeAmountMethods;

            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < smx.Entries.Count; iN++)
            {
                nodes.Add(Object3D.CreateNewInstance(GroupType.SMX, iN));
            }
            DataBase.NodeSMX.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeSMX.Expand();
            ApplySmxToRoom();
            GC.Collect();
        }

        public static void LoadFileCAM(FileStream file, FileInfo fileInfo)
        {
            byte[] all = new byte[file.Length];
            file.Read(all, 0, (int)file.Length);

            File_CAM_Group cam = new File_CAM_Group();
            cam.Load(all);

            DataBase.FileCAM = null;
            DataBase.FileCAM = cam;

            DataBase.NodeCAM.Nodes.Clear();
            DataBase.NodeCAM.PropertyMethods = DataBase.FileCAM.Methods;
            DataBase.NodeCAM.DisplayMethods = DataBase.FileCAM.DisplayMethods;
            DataBase.NodeCAM.MoveMethods = DataBase.FileCAM.MoveMethods;
            DataBase.NodeCAM.ChangeAmountMethods = DataBase.FileCAM.ChangeAmountMethods;
            DataBase.NodeCAM.MethodsForGL = DataBase.FileCAM.MethodsForGL;

            DataBase.NodeCAM_Zone.Nodes.Clear();
            DataBase.NodeCAM_Zone.PropertyMethods = DataBase.FileCAM.ZoneMethods;
            DataBase.NodeCAM_Zone.DisplayMethods = DataBase.FileCAM.ZoneDisplayMethods;
            DataBase.NodeCAM_Zone.MoveMethods = DataBase.FileCAM.ZoneMoveMethods;
            DataBase.NodeCAM_Zone.ChangeAmountMethods = DataBase.FileCAM.ZoneChangeAmountMethods;
            DataBase.NodeCAM_Zone.MethodsForGL = DataBase.FileCAM.ZoneMethodsForGL;

            cam.RebuildCamNodeList();
            cam.SyncTreeNodesToCamNodeList();

            List<Object3D> nodesZone = new List<Object3D>();
            for (ushort iN = 0; iN < cam.Zones.Count; iN++)
            {
                Object3D o = Object3D.CreateNewInstance(GroupType.CAM_ZONE, iN);
                nodesZone.Add(o);
            }
            DataBase.NodeCAM_Zone.Nodes.AddRange(nodesZone.ToArray());
            DataBase.NodeCAM_Zone.Expand();
            GC.Collect();
        }

        public static void ClearCAM()
        {
            DataBase.NodeCAM.Nodes.Clear();
            DataBase.NodeCAM.PropertyMethods = null;
            DataBase.NodeCAM.DisplayMethods = null;
            DataBase.NodeCAM.MoveMethods = null;
            DataBase.NodeCAM.ChangeAmountMethods = null;
            DataBase.NodeCAM.MethodsForGL = null;
            DataBase.NodeCAM_Zone.Nodes.Clear();
            DataBase.NodeCAM_Zone.PropertyMethods = null;
            DataBase.NodeCAM_Zone.DisplayMethods = null;
            DataBase.NodeCAM_Zone.MoveMethods = null;
            DataBase.NodeCAM_Zone.ChangeAmountMethods = null;
            DataBase.NodeCAM_Zone.MethodsForGL = null;
            DataBase.FileCAM = null;
            GC.Collect();
        }

        public static void LoadFileRTP(FileStream file, FileInfo fileInfo)
        {
            byte[] all = new byte[file.Length];
            file.Read(all, 0, (int)file.Length);

            File_RTP_Group rtp = new File_RTP_Group();
            rtp.Load(all);

            DataBase.FileRTP = null;
            DataBase.FileRTP = rtp;

            DataBase.NodeRTP.Nodes.Clear();
            DataBase.NodeRTP.PropertyMethods = DataBase.FileRTP.Methods;
            DataBase.NodeRTP.DisplayMethods = DataBase.FileRTP.DisplayMethods;
            DataBase.NodeRTP.MoveMethods = DataBase.FileRTP.MoveMethods;
            DataBase.NodeRTP.ChangeAmountMethods = DataBase.FileRTP.ChangeAmountMethods;
            DataBase.NodeRTP.MethodsForGL = DataBase.FileRTP.MethodsForGL;

            rtp.SyncTreeNodesToKeys();
            GC.Collect();
        }

        public static void LoadFileESE_UHD(FileStream file, FileInfo fileInfo) 
        {
            File_ESE_Group ese = new File_ESE_Group(Re4Version.UHD);

            byte[] header = new byte[16];
            int offset = file.Read(header, 0, 16);
            ushort Amount = BitConverter.ToUInt16(header, 0x06);
            ese.StartFile = header;

            if (Amount > Consts.AmountLimitESE)
            {
                Amount = Consts.AmountLimitESE;
                byte[] b = BitConverter.GetBytes(Amount);
                ese.StartFile[0x06] = b[0];
                ese.StartFile[0x07] = b[1];
            }

            ushort i = 0;
            for (; i < Amount; i++)
            {
                byte[] res = new byte[44];
                offset = file.Read(res, 0, 44);
                ese.Lines.Add(i, res);

                if (offset > fileInfo.Length)
                {
                    break;
                }
            }

            if (i < Amount)
            {
                for (; i < Amount; i++)
                {
                    ese.Lines.Add(i, new byte[44]);
                }
            }

            if (fileInfo.Length > 16 + (Amount * 44))
            {
                ese.EndFile = new byte[fileInfo.Length - (16 + (Amount * 44))];
                file.Read(ese.EndFile, 0, (int)fileInfo.Length - (16 + (Amount * 44)));
            }

            ese.IdForNewLine = i;
            ese.SetStartIdexContent();

            DataBase.FileESE = null;
            DataBase.FileESE = ese;

            DataBase.NodeESE.Nodes.Clear();
            DataBase.NodeESE.MethodsForGL = DataBase.FileESE.MethodsForGL;
            DataBase.NodeESE.PropertyMethods = DataBase.FileESE.Methods;
            DataBase.NodeESE.DisplayMethods = DataBase.FileESE.DisplayMethods;
            DataBase.NodeESE.MoveMethods = DataBase.FileESE.MoveMethods;
            DataBase.NodeESE.ChangeAmountMethods = DataBase.FileESE.ChangeAmountMethods;
            List<Object3D> nodes = new List<Object3D>();
            for (ushort iN = 0; iN < Amount; iN++)
            {
                Object3D o = Object3D.CreateNewInstance(GroupType.ESE, iN);
                nodes.Add(o);
            }
            DataBase.NodeESE.Nodes.AddRange(nodes.ToArray());
            DataBase.NodeESE.Expand();
            GC.Collect();
        }

        public static void LoadFileEFFBLOB(FileStream file, Endianness endianness)
        {
                CrashLog.Write("Parse EFF " + file.Name + " (" + file.Length + " bytes)");
                var br = new EndianBinaryReader(file, endianness);

                var tables = EFF_SPLIT.Extract.ExtractFile(br, endianness);


                File_EFFBLOB_Group eff = new File_EFFBLOB_Group(endianness);

                // .EFF: Table 5 (Effect TPL) and Table 10 (Effect Models) are kept as they are, to be written back on save
                try
                {
                    br.BaseStream.Position = 4 + 5 * 4;
                    uint offset5 = br.ReadUInt32();
                    br.BaseStream.Position = 4 + 10 * 4;
                    uint offset10 = br.ReadUInt32();
                    var tplFiles = EFF_SPLIT.UhdExtract.ExtractTable05_TPL(br, offset5, false, endianness);
                    var modelFiles = EFF_SPLIT.UhdExtract.ExtractTable10_MODEL(br, offset10, false, endianness);
                    eff.Table5Tpl = tplFiles.Select(x => x.Arr).ToArray();
                    eff.Table10Bin = modelFiles.Select(x => x.BIN.Arr).ToArray();
                    eff.Table10Tpl = modelFiles.Select(x => x.TPL.Arr).ToArray();
                }
                catch (Exception ex)
                {
                    CrashLog.Write("Read EFF embedded textures/models " + file.Name, ex);
                    eff.Table5Tpl = new byte[0][];
                    eff.Table10Bin = new byte[0][];
                    eff.Table10Tpl = new byte[0][];
                }

                // table 0
                ushort it0 = 0;
                for (int i = 0; i < tables.Table00.Entries.Length && i < Consts.AmountLimitEFF_Table0; i++)
                {
                    eff._Table0.TableLines.Add(it0, (tables.Table00.Entries[i].Value, (ushort)i));
                    it0++;
                }
                eff._Table0.IdForNewLine = it0;

                // table 1
                ushort it1 = 0;
                for (int i = 0; i < tables.Table01.Entries.Length && i < Consts.AmountLimitEFF_Table1; i++)
                {
                    eff._Table1.TableLines.Add(it1, (tables.Table01.Entries[i].Value, (ushort)i));
                    it1++;
                }
                eff._Table1.IdForNewLine = it1;

                // table 2
                ushort it2 = 0;
                for (int i = 0; i < tables.Table02.Entries.Length && i < Consts.AmountLimitEFF_Table2; i++)
                {
                    eff._Table2.TableLines.Add(it2, (tables.Table02.Entries[i].Value, (ushort)i));
                    it2++;
                }
                eff._Table2.IdForNewLine = it2;

                // table 3
                ushort it3 = 0;
                for (int i = 0; i < tables.Table03.Entries.Length && i < Consts.AmountLimitEFF_Table3; i++)
                {
                    eff._Table3.TableLines.Add(it3, (tables.Table03.Entries[i].Value, (ushort)i));
                    it3++;
                }
                eff._Table3.IdForNewLine = it3;

                // table 4
                ushort it4 = 0;
                for (int i = 0; i < tables.Table04.Entries.Length && i < Consts.AmountLimitEFF_Table4; i++)
                {
                    eff._Table4.TableLines.Add(it4, (tables.Table04.Entries[i].Value, (ushort)i));
                    it4++;
                }
                eff._Table4.IdForNewLine = it4;

                // table 6
                ushort it6 = 0;
                for (int i = 0; i < tables.Table06.Entries.Length && i < Consts.AmountLimitEFF_Table6; i++)
                {
                    eff._Table6.TableLines.Add(it6, (tables.Table06.Entries[i].Value, (ushort)i));
                    it6++;
                }
                eff._Table6.IdForNewLine = it6;

                //Effect entry e Effect Groups, table 7 e table 8
                ushort iEffectEntry = 0;
                ushort it7 = 0;
                ushort it8 = 0;

                for (int i = 0; i < tables.Table07_Effect_0_Type.Groups.Length && i < Consts.AmountLimitEFF_Table7and8; i++)
                {
                    eff._Table7_Effect0_Group.Table_Effect_Group.Add(it7, (tables.Table07_Effect_0_Type.Groups[i].Header.Skip(2).ToArray(), (ushort)i));
                    it7++;

                    for (int j = 0; j < tables.Table07_Effect_0_Type.Groups[i].Entries.Length; j++)
                    {
                        if (iEffectEntry > Consts.AmountLimitEFF_EffectEntry)
                        {
                            break;
                        }

                        eff._TableEffectEntry.EffectEntry.Add(iEffectEntry, (tables.Table07_Effect_0_Type.Groups[i].Entries[j].Value, (ushort)j, (ushort)i, EffectEntryTableID.Table7));
                        iEffectEntry++;
                    }
                }

                for (int i = 0; i < tables.Table08_Effect_1_Type.Groups.Length && i < Consts.AmountLimitEFF_Table7and8; i++)
                {
                    eff._Table8_Effect1_Group.Table_Effect_Group.Add(it8, (tables.Table08_Effect_1_Type.Groups[i].Header.Skip(2).ToArray(), (ushort)i));
                    it8++;

                    for (int j = 0; j < tables.Table08_Effect_1_Type.Groups[i].Entries.Length; j++)
                    {
                        if (iEffectEntry > Consts.AmountLimitEFF_EffectEntry)
                        {
                            break;
                        }

                        eff._TableEffectEntry.EffectEntry.Add(iEffectEntry, (tables.Table08_Effect_1_Type.Groups[i].Entries[j].Value, (ushort)j, (ushort)i, EffectEntryTableID.Table8));
                        iEffectEntry++;
                    }
                }

                eff._Table7_Effect0_Group.IdForNewLine = it7;
                eff._Table8_Effect1_Group.IdForNewLine = it8;
                eff._TableEffectEntry.IdForNewLine = iEffectEntry;

                //table 9
                ushort it9 = 0;
                for (int i = 0; i < tables.Table09.Entries.Length && i < Consts.AmountLimitEFF_Table9_Group; i++)
                {
                    for (int j = 0; j < tables.Table09.Entries[i].Entries.Length; j++)
                    {
                        if (it9 > Consts.AmountLimitEFF_Table9_entry)
                        {
                            break;
                        }

                        eff._Table9.Table9Lines.Add(it9, (tables.Table09.Entries[i].Entries[j].Value, (ushort)j, (ushort)i));
                        it9++;
                    }
                }
                eff._Table9.IdForNewLine = it9;

                // etapa 2

                DataBase.FileEFF = null;
                DataBase.FileEFF = eff;

            DataBase.FileEFF._Table9.ChangeAmountCallbackMethods = DataBase.NodeEFF_Table9.ChangeAmountCallbackMethods;
            DataBase.FileEFF._TableEffectEntry.ChangeAmountCallbackMethods = DataBase.NodeEFF_EffectEntry.ChangeAmountCallbackMethods;

            {
                DataBase.NodeEFF_Table0.Nodes.Clear();
                DataBase.NodeEFF_Table0.PropertyMethods = DataBase.FileEFF._Table0.Methods0;
                DataBase.NodeEFF_Table0.DisplayMethods = DataBase.FileEFF._Table0.DisplayMethods;
                DataBase.NodeEFF_Table0.ChangeAmountMethods = DataBase.FileEFF._Table0.ChangeAmountMethods;
                DataBase.NodeEFF_Table0.MoveMethods = Utils.GetMoveMethodNull();
                List<Object3D> nodes = new List<Object3D>();
                for (ushort iN = 0; iN < it0; iN++)
                {
                    Object3D o = Object3D.CreateNewInstance(GroupType.EFF_Table0, iN);
                    nodes.Add(o);
                }
                DataBase.NodeEFF_Table0.Nodes.AddRange(nodes.ToArray());
                DataBase.NodeEFF_Table0.Expand();
            }

            {
                DataBase.NodeEFF_Table1.Nodes.Clear();
                DataBase.NodeEFF_Table1.PropertyMethods = DataBase.FileEFF._Table1.Methods1;
                DataBase.NodeEFF_Table1.DisplayMethods = DataBase.FileEFF._Table1.DisplayMethods;
                DataBase.NodeEFF_Table1.ChangeAmountMethods = DataBase.FileEFF._Table1.ChangeAmountMethods;
                DataBase.NodeEFF_Table1.MoveMethods = Utils.GetMoveMethodNull();
                List<Object3D> nodes = new List<Object3D>();
                for (ushort iN = 0; iN < it1; iN++)
                {
                    Object3D o = Object3D.CreateNewInstance(GroupType.EFF_Table1, iN);
                    nodes.Add(o);
                }
                DataBase.NodeEFF_Table1.Nodes.AddRange(nodes.ToArray());
                DataBase.NodeEFF_Table1.Expand();
            }

            {
                DataBase.NodeEFF_Table2.Nodes.Clear();
                DataBase.NodeEFF_Table2.PropertyMethods = DataBase.FileEFF._Table2.Methods2;
                DataBase.NodeEFF_Table2.DisplayMethods = DataBase.FileEFF._Table2.DisplayMethods;
                DataBase.NodeEFF_Table2.ChangeAmountMethods = DataBase.FileEFF._Table2.ChangeAmountMethods;
                DataBase.NodeEFF_Table2.MoveMethods = Utils.GetMoveMethodNull();
                List<Object3D> nodes = new List<Object3D>();
                for (ushort iN = 0; iN < it2; iN++)
                {
                    Object3D o = Object3D.CreateNewInstance(GroupType.EFF_Table2, iN);
                    nodes.Add(o);
                }
                DataBase.NodeEFF_Table2.Nodes.AddRange(nodes.ToArray());
                DataBase.NodeEFF_Table2.Expand();
            }

            {
                DataBase.NodeEFF_Table3.Nodes.Clear();
                DataBase.NodeEFF_Table3.PropertyMethods = DataBase.FileEFF._Table3.Methods3;
                DataBase.NodeEFF_Table3.DisplayMethods = DataBase.FileEFF._Table3.DisplayMethods;
                DataBase.NodeEFF_Table3.ChangeAmountMethods = DataBase.FileEFF._Table3.ChangeAmountMethods;
                DataBase.NodeEFF_Table3.MoveMethods = Utils.GetMoveMethodNull();
                List<Object3D> nodes = new List<Object3D>();
                for (ushort iN = 0; iN < it3; iN++)
                {
                    Object3D o = Object3D.CreateNewInstance(GroupType.EFF_Table3, iN);
                    nodes.Add(o);
                }
                DataBase.NodeEFF_Table3.Nodes.AddRange(nodes.ToArray());
                DataBase.NodeEFF_Table3.Expand();
            }

            {
                DataBase.NodeEFF_Table4.Nodes.Clear();
                DataBase.NodeEFF_Table4.PropertyMethods = DataBase.FileEFF._Table4.Methods4;
                DataBase.NodeEFF_Table4.DisplayMethods = DataBase.FileEFF._Table4.DisplayMethods;
                DataBase.NodeEFF_Table4.ChangeAmountMethods = DataBase.FileEFF._Table4.ChangeAmountMethods;
                DataBase.NodeEFF_Table4.MoveMethods = Utils.GetMoveMethodNull();
                List<Object3D> nodes = new List<Object3D>();
                for (ushort iN = 0; iN < it4; iN++)
                {
                    Object3D o = Object3D.CreateNewInstance(GroupType.EFF_Table4, iN);
                    nodes.Add(o);
                }
                DataBase.NodeEFF_Table4.Nodes.AddRange(nodes.ToArray());
                DataBase.NodeEFF_Table4.Expand();
            }

            {
                DataBase.NodeEFF_Table6.Nodes.Clear();
                DataBase.NodeEFF_Table6.PropertyMethods = DataBase.FileEFF._Table6.Methods6;
                DataBase.NodeEFF_Table6.DisplayMethods = DataBase.FileEFF._Table6.DisplayMethods;
                DataBase.NodeEFF_Table6.ChangeAmountMethods = DataBase.FileEFF._Table6.ChangeAmountMethods;
                DataBase.NodeEFF_Table6.MoveMethods = Utils.GetMoveMethodNull();
                List<Object3D> nodes = new List<Object3D>();
                for (ushort iN = 0; iN < it6; iN++)
                {
                    Object3D o = Object3D.CreateNewInstance(GroupType.EFF_Table6, iN);
                    nodes.Add(o);
                }
                DataBase.NodeEFF_Table6.Nodes.AddRange(nodes.ToArray());
                DataBase.NodeEFF_Table6.Expand();
            }

            {
                DataBase.NodeEFF_Table7_Effect_0.Nodes.Clear();
                DataBase.NodeEFF_Table7_Effect_0.PropertyMethods = DataBase.FileEFF._Table7_Effect0_Group.Methods;
                DataBase.NodeEFF_Table7_Effect_0.MethodsForGL = DataBase.FileEFF._Table7_Effect0_Group.MethodsForGL;
                DataBase.NodeEFF_Table7_Effect_0.DisplayMethods = DataBase.FileEFF._Table7_Effect0_Group.DisplayMethods;
                DataBase.NodeEFF_Table7_Effect_0.ChangeAmountMethods = DataBase.FileEFF._Table7_Effect0_Group.ChangeAmountMethods;
                DataBase.NodeEFF_Table7_Effect_0.MoveMethods = DataBase.FileEFF._Table7_Effect0_Group.MoveMethods;
                List<Object3D> nodes = new List<Object3D>();
                for (ushort iN = 0; iN < it7; iN++)
                {
                    Object3D o = Object3D.CreateNewInstance(GroupType.EFF_Table7_Effect_0, iN);
                    nodes.Add(o);
                }
                DataBase.NodeEFF_Table7_Effect_0.Nodes.AddRange(nodes.ToArray());
                DataBase.NodeEFF_Table7_Effect_0.Expand();
            }

            {
                DataBase.NodeEFF_Table8_Effect_1.Nodes.Clear();
                DataBase.NodeEFF_Table8_Effect_1.PropertyMethods = DataBase.FileEFF._Table8_Effect1_Group.Methods;
                DataBase.NodeEFF_Table8_Effect_1.MethodsForGL = DataBase.FileEFF._Table8_Effect1_Group.MethodsForGL;
                DataBase.NodeEFF_Table8_Effect_1.DisplayMethods = DataBase.FileEFF._Table8_Effect1_Group.DisplayMethods;
                DataBase.NodeEFF_Table8_Effect_1.ChangeAmountMethods = DataBase.FileEFF._Table8_Effect1_Group.ChangeAmountMethods;
                DataBase.NodeEFF_Table8_Effect_1.MoveMethods = DataBase.FileEFF._Table8_Effect1_Group.MoveMethods;
                List<Object3D> nodes = new List<Object3D>();
                for (ushort iN = 0; iN < it8; iN++)
                {
                    Object3D o = Object3D.CreateNewInstance(GroupType.EFF_Table8_Effect_1, iN);
                    nodes.Add(o);
                }
                DataBase.NodeEFF_Table8_Effect_1.Nodes.AddRange(nodes.ToArray());
                DataBase.NodeEFF_Table8_Effect_1.Expand();
            }

            {
                DataBase.NodeEFF_EffectEntry.Nodes.Clear();
                DataBase.NodeEFF_EffectEntry.PropertyMethods = DataBase.FileEFF._TableEffectEntry.Methods;
                DataBase.NodeEFF_EffectEntry.MethodsForGL = DataBase.FileEFF._TableEffectEntry.MethodsForGL;
                DataBase.NodeEFF_EffectEntry.DisplayMethods = DataBase.FileEFF._TableEffectEntry.DisplayMethods;
                DataBase.NodeEFF_EffectEntry.ChangeAmountMethods = DataBase.FileEFF._TableEffectEntry.ChangeAmountMethods;
                DataBase.NodeEFF_EffectEntry.MoveMethods = DataBase.FileEFF._TableEffectEntry.MoveMethods;
                List<Object3D> nodes = new List<Object3D>();
                for (ushort iN = 0; iN < iEffectEntry; iN++)
                {
                    Object3D o = Object3D.CreateNewInstance(GroupType.EFF_EffectEntry, iN);
                    nodes.Add(o);
                }
                DataBase.NodeEFF_EffectEntry.Nodes.AddRange(nodes.ToArray());
                DataBase.NodeEFF_EffectEntry.Expand();
            }

            {
                DataBase.NodeEFF_Table9.Nodes.Clear();
                DataBase.NodeEFF_Table9.PropertyMethods = DataBase.FileEFF._Table9.Methods;
                DataBase.NodeEFF_Table9.MethodsForGL = DataBase.FileEFF._Table9.MethodsForGL;
                DataBase.NodeEFF_Table9.DisplayMethods = DataBase.FileEFF._Table9.DisplayMethods;
                DataBase.NodeEFF_Table9.ChangeAmountMethods = DataBase.FileEFF._Table9.ChangeAmountMethods;
                DataBase.NodeEFF_Table9.MoveMethods = DataBase.FileEFF._Table9.MoveMethods;
                List<Object3D> nodes = new List<Object3D>();
                for (ushort iN = 0; iN < it9; iN++)
                {
                    Object3D o = Object3D.CreateNewInstance(GroupType.EFF_Table9, iN);
                    nodes.Add(o);
                }
                DataBase.NodeEFF_Table9.Nodes.AddRange(nodes.ToArray());
                DataBase.NodeEFF_Table9.Expand();
            }

            GC.Collect();
        }

        public static void LoadFileLIT_UHD(FileStream file, FileInfo fileInfo)
        {
            LoadFileLIT_ALL(file, Re4Version.UHD, 260, 300);
        }

        public static void LoadFileLIT_2007_PS2(FileStream file, FileInfo fileInfo)
        {
            LoadFileLIT_ALL(file, Re4Version.V2007PS2, 100, 112);
        }

        public static void LoadFileLIT_ALL(FileStream file, Re4Version version, int GroupLenght, int EntryLength) 
        {
            File_LIT_Group lit = new File_LIT_Group(version);

            byte[] groupsAmount = new byte[2];
            byte[] header = new byte[2];
            int offset = file.Read(groupsAmount, 0, 2);
            offset = file.Read(header, 0, 2);
            ushort Amount = BitConverter.ToUInt16(groupsAmount, 0x00);
            lit.HeaderFile = header;

            if (Amount > Consts.AmountLimitLIT_Groups)
            {
                Amount = Consts.AmountLimitLIT_Groups;
            }

            uint[] groupOffsets = new uint[Amount];

            {//offset list

                ushort i = 0;
                for (; i < Amount; i++)
                {
                    byte[] res = new byte[4];
                    offset = file.Read(res, 0, 4);
                    groupOffsets[i] = BitConverter.ToUInt32(res, 0);

                    if (offset > file.Length)
                    {
                        break;
                    }
                }

                if (i < Amount)
                {
                    for (; i < Amount; i++)
                    {
                        groupOffsets[i] = 0;
                    }
                }
            }

            //Groups/entrys
            ushort internalID_Groups = 0;
            ushort internalID_Entrys = 0;

            {
                ushort i = 0;
                for (; i < Amount; i++)
                {
                    if (groupOffsets[i] != 0)
                    {
                        file.Position = groupOffsets[i];

                        byte[] Group = new byte[GroupLenght];
                        offset = file.Read(Group, 0, GroupLenght);
                        lit.LightGroups.Lines.Add(internalID_Groups, Group);
                        lit.LightGroups.InternalID_GroupOrderID.Add(internalID_Groups, i);
                        internalID_Groups++;

                        if (offset > file.Length)
                        {
                            Group[4] = 0;
                            Group[5] = 0;
                            Group[6] = 0;
                            Group[7] = 0;
                            break;
                        }

                        ushort LigthtEntryCount = (ushort)BitConverter.ToUInt32(Group, 4);

                        //esse campo na edição fica sempre zero
                        Group[4] = 0;
                        Group[5] = 0;
                        Group[6] = 0;
                        Group[7] = 0;

                        ushort j = 0;
                        for (; j < LigthtEntryCount; j++)
                        {
                            if (internalID_Entrys > Consts.AmountLimitLIT_Entrys)
                            {
                                break;
                            }

                            byte[] Entry = new byte[EntryLength];
                            offset = file.Read(Entry, 0, EntryLength);
                            lit.LightEntrys.Lines.Add(internalID_Entrys, Entry);
                            lit.LightEntrys.GroupConnection.Add(internalID_Entrys, (j, i));
                            internalID_Entrys++;

                            if (offset > file.Length)
                            {
                                break;
                            }
                        }

                        if (j < LigthtEntryCount)
                        {
                            for (; j < LigthtEntryCount; j++)
                            {
                                if (internalID_Entrys > Consts.AmountLimitLIT_Entrys)
                                {
                                    break;
                                }

                                lit.LightEntrys.Lines.Add(internalID_Entrys, new byte[EntryLength]);
                                lit.LightEntrys.GroupConnection.Add(internalID_Entrys, (j, i));
                                internalID_Entrys++;
                            }
                        }


                    }
                }

                lit.LightGroups.IdForNewLine = internalID_Groups;
                lit.LightEntrys.IdForNewLine = internalID_Entrys;
            }

            DataBase.FileLIT = null;
            DataBase.FileLIT = lit;

            DataBase.FileLIT.LightEntrys.ChangeAmountCallbackMethods = DataBase.NodeLIT_Entrys.ChangeAmountCallbackMethods;

            {
                DataBase.NodeLIT_Groups.Nodes.Clear();
                DataBase.NodeLIT_Groups.MethodsForGL = DataBase.FileLIT.LightGroups.MethodsForGL;
                DataBase.NodeLIT_Groups.PropertyMethods = DataBase.FileLIT.LightGroups.Methods;
                DataBase.NodeLIT_Groups.DisplayMethods = DataBase.FileLIT.LightGroups.DisplayMethods;
                DataBase.NodeLIT_Groups.MoveMethods = DataBase.FileLIT.LightGroups.MoveMethods;
                DataBase.NodeLIT_Groups.ChangeAmountMethods = DataBase.FileLIT.LightGroups.ChangeAmountMethods;
                List<Object3D> nodes = new List<Object3D>();
                for (ushort iN = 0; iN < internalID_Groups; iN++)
                {
                    Object3D o = Object3D.CreateNewInstance(GroupType.LIT_GROUPS, iN);
                    nodes.Add(o);
                }
                DataBase.NodeLIT_Groups.Nodes.AddRange(nodes.ToArray());
                DataBase.NodeLIT_Groups.Expand();
            }

            {
                DataBase.NodeLIT_Entrys.Nodes.Clear();
                DataBase.NodeLIT_Entrys.MethodsForGL = DataBase.FileLIT.LightEntrys.MethodsForGL;
                DataBase.NodeLIT_Entrys.PropertyMethods = DataBase.FileLIT.LightEntrys.Methods;
                DataBase.NodeLIT_Entrys.DisplayMethods = DataBase.FileLIT.LightEntrys.DisplayMethods;
                DataBase.NodeLIT_Entrys.MoveMethods = DataBase.FileLIT.LightEntrys.MoveMethods;
                DataBase.NodeLIT_Entrys.ChangeAmountMethods = DataBase.FileLIT.LightEntrys.ChangeAmountMethods;
                List<Object3D> nodes = new List<Object3D>();
                for (ushort iN = 0; iN < internalID_Entrys; iN++)
                {
                    Object3D o = Object3D.CreateNewInstance(GroupType.LIT_ENTRYS, iN);
                    nodes.Add(o);
                }
                DataBase.NodeLIT_Entrys.Nodes.AddRange(nodes.ToArray());
                DataBase.NodeLIT_Entrys.Expand();
            }

            GC.Collect();
        }

        public static void NewFileDSE() 
        {
            File_DSE_Group dse = new File_DSE_Group();
            dse.IdForNewLine = 0;

            DataBase.FileDSE = null;
            DataBase.FileDSE = dse;

            DataBase.NodeDSE.Nodes.Clear();
            DataBase.NodeDSE.PropertyMethods = DataBase.FileDSE.Methods;
            DataBase.NodeDSE.DisplayMethods = DataBase.FileDSE.DisplayMethods;
            DataBase.NodeDSE.MoveMethods = DataBase.FileDSE.MoveMethods;
            DataBase.NodeDSE.ChangeAmountMethods = DataBase.FileDSE.ChangeAmountMethods;
            GC.Collect();
        }

        public static void NewFileFSE()
        {
            File_FSE_Group fse = new File_FSE_Group();

            byte[] header = new byte[16];
            header[0] = 0x46;
            header[1] = 0x53;
            header[2] = 0x45;
            header[3] = 0x00;
            header[4] = 0x03;
            header[5] = 0x01;
            fse.StartFile = header;
            fse.IdForNewLine = 0;
            fse.SetStartIdexContent();

            DataBase.FileFSE = null;
            DataBase.FileFSE = fse;

            DataBase.NodeFSE.Nodes.Clear();
            DataBase.NodeFSE.MethodsForGL = DataBase.FileFSE.MethodsForGL;
            DataBase.NodeFSE.PropertyMethods = DataBase.FileFSE.Methods;
            DataBase.NodeFSE.DisplayMethods = DataBase.FileFSE.DisplayMethods;
            DataBase.NodeFSE.MoveMethods = DataBase.FileFSE.MoveMethods;
            DataBase.NodeFSE.ChangeAmountMethods = DataBase.FileFSE.ChangeAmountMethods;
            GC.Collect();
        }

        public static void NewFileSAR()
        {
            File_ESAR_Group sar = new File_ESAR_Group(EsarFileFormat.SAR);

            byte[] header = new byte[16];
            sar.StartFile = header;

            sar.IdForNewLine = 0;
            sar.SetStartIdexContent();

            DataBase.FileSAR = null;
            DataBase.FileSAR = sar;

            DataBase.NodeSAR.Nodes.Clear();
            DataBase.NodeSAR.MethodsForGL = DataBase.FileSAR.MethodsForGL;
            DataBase.NodeSAR.PropertyMethods = DataBase.FileSAR.Methods;
            DataBase.NodeSAR.DisplayMethods = DataBase.FileSAR.DisplayMethods;
            DataBase.NodeSAR.MoveMethods = DataBase.FileSAR.MoveMethods;
            DataBase.NodeSAR.ChangeAmountMethods = DataBase.FileSAR.ChangeAmountMethods;
            GC.Collect();
        }

        public static void NewFileEAR() 
        {
            File_ESAR_Group ear = new File_ESAR_Group(EsarFileFormat.EAR);

            byte[] header = new byte[16];
            ear.StartFile = header;

            ear.IdForNewLine = 0;
            ear.SetStartIdexContent();

            DataBase.FileEAR = null;
            DataBase.FileEAR = ear;

            DataBase.NodeEAR.Nodes.Clear();
            DataBase.NodeEAR.MethodsForGL = DataBase.FileEAR.MethodsForGL;
            DataBase.NodeEAR.PropertyMethods = DataBase.FileEAR.Methods;
            DataBase.NodeEAR.DisplayMethods = DataBase.FileEAR.DisplayMethods;
            DataBase.NodeEAR.MoveMethods = DataBase.FileEAR.MoveMethods;
            DataBase.NodeEAR.ChangeAmountMethods = DataBase.FileEAR.ChangeAmountMethods;
            GC.Collect();
        }

        public static void NewFileEMI(Re4Version version)
        {
            File_EMI_Group emi = new File_EMI_Group(version);

            byte[] header = new byte[16];
            if (version == Re4Version.UHD)
            {
                header = new byte[8];
            }
            emi.StartFile = header;
            emi.IdForNewLine = 0;

            DataBase.FileEMI = null;
            DataBase.FileEMI = emi;

            DataBase.NodeEMI.Nodes.Clear();
            DataBase.NodeEMI.MethodsForGL = DataBase.FileEMI.MethodsForGL;
            DataBase.NodeEMI.PropertyMethods = DataBase.FileEMI.Methods;
            DataBase.NodeEMI.DisplayMethods = DataBase.FileEMI.DisplayMethods;
            DataBase.NodeEMI.MoveMethods = DataBase.FileEMI.MoveMethods;
            DataBase.NodeEMI.ChangeAmountMethods = DataBase.FileEMI.ChangeAmountMethods;
            GC.Collect();
        }

        public static void NewFileAVL()
        {
            File_AVL_Group avl = new File_AVL_Group();

            DataBase.FileAVL = null;
            DataBase.FileAVL = avl;

            DataBase.NodeAVL.Nodes.Clear();
            DataBase.NodeAVL.PropertyMethods = DataBase.FileAVL.Methods;
            DataBase.NodeAVL.DisplayMethods = DataBase.FileAVL.DisplayMethods;
            DataBase.NodeAVL.MoveMethods = DataBase.FileAVL.MoveMethods;
            DataBase.NodeAVL.ChangeAmountMethods = DataBase.FileAVL.ChangeAmountMethods;
            GC.Collect();
        }

        public static void NewFileSMX()
        {
            File_SMX_Group smx = new File_SMX_Group();

            DataBase.FileSMX = null;
            DataBase.FileSMX = smx;

            DataBase.NodeSMX.Nodes.Clear();
            DataBase.NodeSMX.PropertyMethods = DataBase.FileSMX.Methods;
            DataBase.NodeSMX.DisplayMethods = DataBase.FileSMX.DisplayMethods;
            DataBase.NodeSMX.MoveMethods = DataBase.FileSMX.MoveMethods;
            DataBase.NodeSMX.ChangeAmountMethods = DataBase.FileSMX.ChangeAmountMethods;
            ApplySmxToRoom();
        }

        public static void NewFileRTP()
        {
            File_RTP_Group rtp = new File_RTP_Group();

            DataBase.FileRTP = null;
            DataBase.FileRTP = rtp;

            DataBase.NodeRTP.Nodes.Clear();
            DataBase.NodeRTP.PropertyMethods = DataBase.FileRTP.Methods;
            DataBase.NodeRTP.DisplayMethods = DataBase.FileRTP.DisplayMethods;
            DataBase.NodeRTP.MoveMethods = DataBase.FileRTP.MoveMethods;
            DataBase.NodeRTP.ChangeAmountMethods = DataBase.FileRTP.ChangeAmountMethods;
            DataBase.NodeRTP.MethodsForGL = DataBase.FileRTP.MethodsForGL;
            GC.Collect();
        }

        public static void NewFileESE(Re4Version version)
        {
            File_ESE_Group ese = new File_ESE_Group(version);
            byte[] header = new byte[16];
            header[0] = 0x45;
            header[1] = 0x53;
            header[2] = 0x45;
            header[3] = 0x00;
            header[4] = 0x00;
            header[5] = 0x01;
            ese.StartFile = header;
            ese.IdForNewLine = 0;
            ese.SetStartIdexContent();

            DataBase.FileESE = null;
            DataBase.FileESE = ese;

            DataBase.NodeESE.Nodes.Clear();
            DataBase.NodeESE.MethodsForGL = DataBase.FileESE.MethodsForGL;
            DataBase.NodeESE.PropertyMethods = DataBase.FileESE.Methods;
            DataBase.NodeESE.DisplayMethods = DataBase.FileESE.DisplayMethods;
            DataBase.NodeESE.MoveMethods = DataBase.FileESE.MoveMethods;
            DataBase.NodeESE.ChangeAmountMethods = DataBase.FileESE.ChangeAmountMethods;
            GC.Collect();
        }

        public static void NewFileEFFBLOB(Endianness endianness)
        {
            File_EFFBLOB_Group eff = new File_EFFBLOB_Group(endianness);
            DataBase.FileEFF = null;
            DataBase.FileEFF = eff;

            DataBase.FileEFF._Table9.ChangeAmountCallbackMethods = DataBase.NodeEFF_Table9.ChangeAmountCallbackMethods;
            DataBase.FileEFF._TableEffectEntry.ChangeAmountCallbackMethods = DataBase.NodeEFF_EffectEntry.ChangeAmountCallbackMethods;

            DataBase.NodeEFF_Table0.Nodes.Clear();
            DataBase.NodeEFF_Table0.PropertyMethods = DataBase.FileEFF._Table0.Methods0;
            DataBase.NodeEFF_Table0.DisplayMethods = DataBase.FileEFF._Table0.DisplayMethods;
            DataBase.NodeEFF_Table0.ChangeAmountMethods = DataBase.FileEFF._Table0.ChangeAmountMethods;
            DataBase.NodeEFF_Table0.MoveMethods = Utils.GetMoveMethodNull();

            DataBase.NodeEFF_Table1.Nodes.Clear();
            DataBase.NodeEFF_Table1.PropertyMethods = DataBase.FileEFF._Table1.Methods1;
            DataBase.NodeEFF_Table1.DisplayMethods = DataBase.FileEFF._Table1.DisplayMethods;
            DataBase.NodeEFF_Table1.ChangeAmountMethods = DataBase.FileEFF._Table1.ChangeAmountMethods;
            DataBase.NodeEFF_Table1.MoveMethods = Utils.GetMoveMethodNull();

            DataBase.NodeEFF_Table2.Nodes.Clear();
            DataBase.NodeEFF_Table2.PropertyMethods = DataBase.FileEFF._Table2.Methods2;
            DataBase.NodeEFF_Table2.DisplayMethods = DataBase.FileEFF._Table2.DisplayMethods;
            DataBase.NodeEFF_Table2.ChangeAmountMethods = DataBase.FileEFF._Table2.ChangeAmountMethods;
            DataBase.NodeEFF_Table2.MoveMethods = Utils.GetMoveMethodNull();

            DataBase.NodeEFF_Table3.Nodes.Clear();
            DataBase.NodeEFF_Table3.PropertyMethods = DataBase.FileEFF._Table3.Methods3;
            DataBase.NodeEFF_Table3.DisplayMethods = DataBase.FileEFF._Table3.DisplayMethods;
            DataBase.NodeEFF_Table3.ChangeAmountMethods = DataBase.FileEFF._Table3.ChangeAmountMethods;
            DataBase.NodeEFF_Table3.MoveMethods = Utils.GetMoveMethodNull();

            DataBase.NodeEFF_Table4.Nodes.Clear();
            DataBase.NodeEFF_Table4.PropertyMethods = DataBase.FileEFF._Table4.Methods4;
            DataBase.NodeEFF_Table4.DisplayMethods = DataBase.FileEFF._Table4.DisplayMethods;
            DataBase.NodeEFF_Table4.ChangeAmountMethods = DataBase.FileEFF._Table4.ChangeAmountMethods;
            DataBase.NodeEFF_Table4.MoveMethods = Utils.GetMoveMethodNull();

            DataBase.NodeEFF_Table6.Nodes.Clear();
            DataBase.NodeEFF_Table6.PropertyMethods = DataBase.FileEFF._Table6.Methods6;
            DataBase.NodeEFF_Table6.DisplayMethods = DataBase.FileEFF._Table6.DisplayMethods;
            DataBase.NodeEFF_Table6.ChangeAmountMethods = DataBase.FileEFF._Table6.ChangeAmountMethods;
            DataBase.NodeEFF_Table6.MoveMethods = Utils.GetMoveMethodNull();

            DataBase.NodeEFF_Table7_Effect_0.Nodes.Clear();
            DataBase.NodeEFF_Table7_Effect_0.PropertyMethods = DataBase.FileEFF._Table7_Effect0_Group.Methods;
            DataBase.NodeEFF_Table7_Effect_0.MethodsForGL = DataBase.FileEFF._Table7_Effect0_Group.MethodsForGL;
            DataBase.NodeEFF_Table7_Effect_0.DisplayMethods = DataBase.FileEFF._Table7_Effect0_Group.DisplayMethods;
            DataBase.NodeEFF_Table7_Effect_0.ChangeAmountMethods = DataBase.FileEFF._Table7_Effect0_Group.ChangeAmountMethods;
            DataBase.NodeEFF_Table7_Effect_0.MoveMethods = DataBase.FileEFF._Table7_Effect0_Group.MoveMethods;

            DataBase.NodeEFF_Table8_Effect_1.Nodes.Clear();
            DataBase.NodeEFF_Table8_Effect_1.PropertyMethods = DataBase.FileEFF._Table8_Effect1_Group.Methods;
            DataBase.NodeEFF_Table8_Effect_1.MethodsForGL = DataBase.FileEFF._Table8_Effect1_Group.MethodsForGL;
            DataBase.NodeEFF_Table8_Effect_1.DisplayMethods = DataBase.FileEFF._Table8_Effect1_Group.DisplayMethods;
            DataBase.NodeEFF_Table8_Effect_1.ChangeAmountMethods = DataBase.FileEFF._Table8_Effect1_Group.ChangeAmountMethods;
            DataBase.NodeEFF_Table8_Effect_1.MoveMethods = DataBase.FileEFF._Table8_Effect1_Group.MoveMethods;

            DataBase.NodeEFF_EffectEntry.Nodes.Clear();
            DataBase.NodeEFF_EffectEntry.PropertyMethods = DataBase.FileEFF._TableEffectEntry.Methods;
            DataBase.NodeEFF_EffectEntry.MethodsForGL = DataBase.FileEFF._TableEffectEntry.MethodsForGL;
            DataBase.NodeEFF_EffectEntry.DisplayMethods = DataBase.FileEFF._TableEffectEntry.DisplayMethods;
            DataBase.NodeEFF_EffectEntry.ChangeAmountMethods = DataBase.FileEFF._TableEffectEntry.ChangeAmountMethods;
            DataBase.NodeEFF_EffectEntry.MoveMethods = DataBase.FileEFF._TableEffectEntry.MoveMethods;

            DataBase.NodeEFF_Table9.Nodes.Clear();
            DataBase.NodeEFF_Table9.PropertyMethods = DataBase.FileEFF._Table9.Methods;
            DataBase.NodeEFF_Table9.MethodsForGL = DataBase.FileEFF._Table9.MethodsForGL;
            DataBase.NodeEFF_Table9.DisplayMethods = DataBase.FileEFF._Table9.DisplayMethods;
            DataBase.NodeEFF_Table9.ChangeAmountMethods = DataBase.FileEFF._Table9.ChangeAmountMethods;
            DataBase.NodeEFF_Table9.MoveMethods = DataBase.FileEFF._Table9.MoveMethods;

            GC.Collect();
        }

        public static void NewFileLIT(Re4Version version)
        {
            File_LIT_Group lit = new File_LIT_Group(version);
            lit.HeaderFile = new byte[2];
            lit.LightGroups.IdForNewLine = 0;
            lit.LightEntrys.IdForNewLine = 0;
            DataBase.FileLIT = null;
            DataBase.FileLIT = lit;

            DataBase.FileLIT.LightEntrys.ChangeAmountCallbackMethods = DataBase.NodeLIT_Entrys.ChangeAmountCallbackMethods;

            DataBase.NodeLIT_Groups.Nodes.Clear();
            DataBase.NodeLIT_Groups.MethodsForGL = DataBase.FileLIT.LightGroups.MethodsForGL;
            DataBase.NodeLIT_Groups.PropertyMethods = DataBase.FileLIT.LightGroups.Methods;
            DataBase.NodeLIT_Groups.DisplayMethods = DataBase.FileLIT.LightGroups.DisplayMethods;
            DataBase.NodeLIT_Groups.MoveMethods = DataBase.FileLIT.LightGroups.MoveMethods;
            DataBase.NodeLIT_Groups.ChangeAmountMethods = DataBase.FileLIT.LightGroups.ChangeAmountMethods;
            DataBase.NodeLIT_Groups.Expand();

            DataBase.NodeLIT_Entrys.Nodes.Clear();
            DataBase.NodeLIT_Entrys.MethodsForGL = DataBase.FileLIT.LightEntrys.MethodsForGL;
            DataBase.NodeLIT_Entrys.PropertyMethods = DataBase.FileLIT.LightEntrys.Methods;
            DataBase.NodeLIT_Entrys.DisplayMethods = DataBase.FileLIT.LightEntrys.DisplayMethods;
            DataBase.NodeLIT_Entrys.MoveMethods = DataBase.FileLIT.LightEntrys.MoveMethods;
            DataBase.NodeLIT_Entrys.ChangeAmountMethods = DataBase.FileLIT.LightEntrys.ChangeAmountMethods;
            DataBase.NodeLIT_Entrys.Expand();

            GC.Collect();

        }

        public static void SaveFileDSE(FileStream stream)
        {
            if (DataBase.FileDSE != null && DataBase.FileDSE.Lines != null)
            {
                byte[] lenght = BitConverter.GetBytes((uint)DataBase.FileDSE.Lines.Count);
               
                stream.Write(lenght, 0, lenght.Length);

                var nodes = DataBase.NodeDSE.Nodes.Cast<Object3D>();
                ushort[] Order = (from obj in nodes select obj.ObjLineRef).ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = DataBase.FileDSE.Lines[Order[i]];
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileDSE.EndFile != null && DataBase.FileDSE.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileDSE.EndFile, 0, DataBase.FileDSE.EndFile.Length);
                }
            }
        }

        public static void SaveFileFSE(FileStream stream)
        {
            if (DataBase.FileFSE != null && DataBase.FileFSE.Lines != null)
            {
                byte[] lenght = BitConverter.GetBytes(DataBase.FileFSE.Lines.Count);
                DataBase.FileFSE.StartFile[0x06] = lenght[0];
                DataBase.FileFSE.StartFile[0x07] = lenght[1];

                stream.Write(DataBase.FileFSE.StartFile, 0, DataBase.FileFSE.StartFile.Length);

                var nodes = DataBase.NodeFSE.Nodes.Cast<Object3D>();
                ushort[] Order = (from obj in nodes select obj.ObjLineRef).ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = DataBase.FileFSE.Lines[Order[i]];
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileFSE.EndFile != null && DataBase.FileFSE.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileFSE.EndFile, 0, DataBase.FileFSE.EndFile.Length);
                }
            }
        }

        public static void SaveFileSAR(FileStream stream)
        {
            if (DataBase.FileSAR != null && DataBase.FileSAR.Lines != null)
            {
                byte[] lenght = BitConverter.GetBytes(DataBase.FileSAR.Lines.Count);
                DataBase.FileSAR.StartFile[0x00] = lenght[0];
                DataBase.FileSAR.StartFile[0x01] = lenght[1];
                DataBase.FileSAR.StartFile[0x02] = 0x00;
                DataBase.FileSAR.StartFile[0x03] = 0x00;

                stream.Write(DataBase.FileSAR.StartFile, 0, DataBase.FileSAR.StartFile.Length);

                var nodes = DataBase.NodeSAR.Nodes.Cast<Object3D>();
                ushort[] Order = (from obj in nodes select obj.ObjLineRef).ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = DataBase.FileSAR.Lines[Order[i]];
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileSAR.EndFile != null && DataBase.FileSAR.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileSAR.EndFile, 0, DataBase.FileSAR.EndFile.Length);
                }
            }
        }

        public static void SaveFileEAR(FileStream stream)
        {
            if (DataBase.FileEAR != null && DataBase.FileEAR.Lines != null)
            {
                byte[] lenght = BitConverter.GetBytes(DataBase.FileEAR.Lines.Count);
                DataBase.FileEAR.StartFile[0x00] = lenght[0];
                DataBase.FileEAR.StartFile[0x01] = lenght[1];
                DataBase.FileEAR.StartFile[0x02] = 0x00;
                DataBase.FileEAR.StartFile[0x03] = 0x00;

                stream.Write(DataBase.FileEAR.StartFile, 0, DataBase.FileEAR.StartFile.Length);

                var nodes = DataBase.NodeEAR.Nodes.Cast<Object3D>();
                ushort[] Order = (from obj in nodes select obj.ObjLineRef).ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = DataBase.FileEAR.Lines[Order[i]];
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileEAR.EndFile != null && DataBase.FileEAR.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileEAR.EndFile, 0, DataBase.FileEAR.EndFile.Length);
                }
            }
        }

        public static void SaveFileSHD(FileStream stream)
        {
            if (DataBase.FileSHD == null) return;
            DataBase.FileSHD.Save(stream, DataBase.NodeSHD.Nodes.Cast<Object3D>().Select(o => o.ObjLineRef).ToList());
        }

        public static void SaveFileSAT(FileStream stream)
        {
            if (DataBase.FileSAT == null) return;
            DataBase.FileSAT.Save(stream, DataBase.NodeSAT.Nodes.Cast<Object3D>().Select(o => o.ObjLineRef).ToList());
        }

        public static void SaveFileEAT(FileStream stream)
        {
            if (DataBase.FileEAT == null) return;
            DataBase.FileEAT.Save(stream, DataBase.NodeEAT.Nodes.Cast<Object3D>().Select(o => o.ObjLineRef).ToList());
        }

        public static void SaveFileBLK(FileStream stream)
        {
            if (DataBase.FileBLK == null) return;
            DataBase.FileBLK.Save(stream,
                DataBase.NodeBLKConnect.Nodes.Cast<Object3D>().Select(o => o.ObjLineRef).ToList(),
                DataBase.NodeBLKArea.Nodes.Cast<Object3D>().Select(o => o.ObjLineRef).ToList(),
                DataBase.NodeBLKVolume.Nodes.Cast<Object3D>().Select(o => o.ObjLineRef).ToList());
        }

        public static void SaveFileEMI(FileStream stream)
        {
            if (DataBase.FileEMI != null && DataBase.FileEMI.Lines != null)
            {
                byte[] lenght = BitConverter.GetBytes(DataBase.FileEMI.Lines.Count);
                DataBase.FileEMI.StartFile[0x00] = lenght[0];
                DataBase.FileEMI.StartFile[0x01] = lenght[1];
                DataBase.FileEMI.StartFile[0x02] = 0x00;
                DataBase.FileEMI.StartFile[0x03] = 0x00;

                stream.Write(DataBase.FileEMI.StartFile, 0, DataBase.FileEMI.StartFile.Length);

                var nodes = DataBase.NodeEMI.Nodes.Cast<Object3D>();
                ushort[] Order = (from obj in nodes select obj.ObjLineRef).ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = DataBase.FileEMI.Lines[Order[i]];
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileEMI.EndFile != null && DataBase.FileEMI.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileEMI.EndFile, 0, DataBase.FileEMI.EndFile.Length);
                }
            }
        }

        public static void SaveFileAVL(FileStream stream)
        {
            if (DataBase.FileAVL != null)
            {
                DataBase.FileAVL.WriteTo(stream);
            }
        }

        public static void SaveFileSMX(FileStream stream)
        {
            if (DataBase.FileSMX != null)
            {
                DataBase.FileSMX.WriteTo(stream);
            }
        }

        public static void SaveFileCAM(FileStream stream)
        {
            if (DataBase.FileCAM != null)
            {
                DataBase.FileCAM.WriteTo(stream);
            }
        }

        public static void SaveFileRTP(FileStream stream)
        {
            if (DataBase.FileRTP != null)
            {
                DataBase.FileRTP.WriteTo(stream);
            }
        }

        public static void SaveFileESE(FileStream stream)
        {
            if (DataBase.FileESE != null && DataBase.FileESE.Lines != null)
            {
                byte[] lenght = BitConverter.GetBytes(DataBase.FileESE.Lines.Count);
                DataBase.FileESE.StartFile[0x06] = lenght[0];
                DataBase.FileESE.StartFile[0x07] = lenght[1];

                stream.Write(DataBase.FileESE.StartFile, 0, DataBase.FileESE.StartFile.Length);

                var nodes = DataBase.NodeESE.Nodes.Cast<Object3D>();
                ushort[] Order = (from obj in nodes select obj.ObjLineRef).ToArray();

                for (int i = 0; i < Order.Length; i++)
                {
                    byte[] b = DataBase.FileESE.Lines[Order[i]];
                    stream.Write(b, 0, b.Length);
                }

                if (DataBase.FileESE.EndFile != null && DataBase.FileESE.EndFile.Length > 0)
                {
                    stream.Write(DataBase.FileESE.EndFile, 0, DataBase.FileESE.EndFile.Length);
                }
            }
        }

        public static void SaveFileLIT(FileStream stream) 
        {
            if (DataBase.FileLIT != null && DataBase.FileLIT.LightGroups.Lines != null && DataBase.FileLIT.LightEntrys.Lines != null)
            {
                // verificar quantidade de groups;
                // verificar quantidade de entry de cada grupo;

                HashSet<int> GroupsIDs = new HashSet<int>();
                foreach (var item in DataBase.FileLIT.LightGroups.InternalID_GroupOrderID)
                {
                    GroupsIDs.Add(item.Value);
                }
                foreach (var item in DataBase.FileLIT.LightEntrys.GroupConnection)
                {
                    GroupsIDs.Add(item.Value.GroupOrderID);
                }
                int groupCount = GroupsIDs.OrderBy(x => x).LastOrDefault() + 1;
                if (GroupsIDs.Count == 0)
                {
                    groupCount = 0;
                }

                byte[] lenght = BitConverter.GetBytes((ushort)groupCount);
                stream.Write(lenght, 0, 2);
                stream.Write(DataBase.FileLIT.HeaderFile, 0, 2);

                //pega a ordem certa dos grupos
                var GroupOrderID_InternalID = DataBase.FileLIT.LightGroups.InternalID_GroupOrderID.ToDictionary(v => v.Value, k => k.Key);

                //calculo tamanho do header parte dos offset
                int FirstOffset = 4 + (4 * groupCount);
                int nextOffset = FirstOffset;
               
                for (ushort i = 0; i < groupCount; i++)
                {
                    if (GroupsIDs.Contains(i))
                    {
                        stream.Position = 4 + (4 * i);
                        byte[] bNextOffset = BitConverter.GetBytes(nextOffset);
                        stream.Write(bNextOffset, 0, bNextOffset.Length);

                        stream.Position = nextOffset;

                        byte[] arr = new byte[0];
                        if (GroupOrderID_InternalID.ContainsKey(i))
                        {
                            arr = (byte[])DataBase.FileLIT.LightGroups.Lines[GroupOrderID_InternalID[i]].Clone();
                        }
                        else if (DataBase.FileLIT.GetRe4Version == Re4Version.V2007PS2)
                        {
                            arr = new byte[100];
                        }
                        else if (DataBase.FileLIT.GetRe4Version == Re4Version.UHD)
                        {
                            arr = new byte[260];
                        }

                        var entrysIDs = DataBase.FileLIT.LightEntrys.GroupConnection.Where(x => x.Value.GroupOrderID == i).OrderBy(x => x.Value.EntryOrderID).ToArray();
                        int entryCount = entrysIDs.Length;
                        // Light Count: a manual value typed in the group (raw bytes 4..7, 0 = automatic) wins over the real entry count
                        if (BitConverter.ToUInt32(arr, 4) == 0)
                        {
                            byte[] bEntryCount = BitConverter.GetBytes(entryCount);
                            arr[4] = bEntryCount[0];
                            arr[5] = bEntryCount[1];
                            arr[6] = bEntryCount[2];
                            arr[7] = bEntryCount[3];
                        }

                        stream.Write(arr, 0, arr.Length);

                        for (int j = 0; j < entryCount; j++)
                        {
                            byte[] e = DataBase.FileLIT.LightEntrys.Lines[entrysIDs[j].Key];
                            stream.Write(e, 0, e.Length);
                        }

                        nextOffset = (int)stream.Position;
                    }
                }

                //alinhamento
                long div = stream.Position / 16;
                long rest = stream.Position % 16;
                div += rest != 0 ? 1 : 0;
                int dif = (int)((div * 16) - stream.Position);

                if (dif > 0)
                {
                    var bDif = new byte[dif].Select(x => (byte)0xCD).ToArray();
                    stream.Write(bDif, 0, bDif.Length);
                }
            }
        }

        public static void SaveFileEFFBLOB(FileStream stream) 
        {
            if (DataBase.FileEFF != null)
            {
                EFF_SPLIT.TableIndex table0 = new EFF_SPLIT.TableIndex((uint)DataBase.FileEFF._Table0.TableLines.Count);
                for (int i = 0; i < DataBase.FileEFF._Table0.TableLines.Count; i++)
                {
                    table0.Entries[i] = new EFF_SPLIT.TableEntry();
                    table0.Entries[i].Value = DataBase.FileEFF._Table0.TableLines.Where(x => x.Value.OrderID == i).Select(x => x.Value.Line).FirstOrDefault() ?? new byte[8];
                }

                EFF_SPLIT.TableIndex table1 = new EFF_SPLIT.TableIndex((uint)DataBase.FileEFF._Table1.TableLines.Count);
                for (int i = 0; i < DataBase.FileEFF._Table1.TableLines.Count; i++)
                {
                    table1.Entries[i] = new EFF_SPLIT.TableEntry();
                    table1.Entries[i].Value = DataBase.FileEFF._Table1.TableLines.Where(x => x.Value.OrderID == i).Select(x => x.Value.Line).FirstOrDefault() ?? new byte[8];
                }

                var earRows = DataBase.FileEFF._Table2.TableLines.Values.ToLookup(row => row.OrderID, row => row.Line);
                int earRowCount = earRows.Select(row => (int)row.Key).DefaultIfEmpty(-1).Max() + 1;
                EFF_SPLIT.TableIndex table2 = new EFF_SPLIT.TableIndex((uint)earRowCount);
                for (ushort i = 0; i < earRowCount; i++)
                {
                    byte[] line = earRows[i].FirstOrDefault();
                    if (line == null)
                    {
                        line = new byte[8];
                        EndianBitConverter.GetBytes(i, DataBase.FileEFF.Endian).CopyTo(line, 0);
                        EndianBitConverter.GetBytes(ushort.MaxValue, DataBase.FileEFF.Endian).CopyTo(line, 2);
                    }
                    table2.Entries[i] = new EFF_SPLIT.TableEntry { Value = line };
                }

                EFF_SPLIT.TableIndex table3 = new EFF_SPLIT.TableIndex((uint)DataBase.FileEFF._Table3.TableLines.Count);
                for (int i = 0; i < DataBase.FileEFF._Table3.TableLines.Count; i++)
                {
                    table3.Entries[i] = new EFF_SPLIT.TableEntry();
                    table3.Entries[i].Value = DataBase.FileEFF._Table3.TableLines.Where(x => x.Value.OrderID == i).Select(x => x.Value.Line).FirstOrDefault() ?? new byte[8];
                }

                EFF_SPLIT.TableIndex table4 = new EFF_SPLIT.TableIndex((uint)DataBase.FileEFF._Table4.TableLines.Count);
                for (int i = 0; i < DataBase.FileEFF._Table4.TableLines.Count; i++)
                {
                    table4.Entries[i] = new EFF_SPLIT.TableEntry();
                    table4.Entries[i].Value = DataBase.FileEFF._Table4.TableLines.Where(x => x.Value.OrderID == i).Select(x => x.Value.Line).FirstOrDefault() ?? new byte[8];
                }

                EFF_SPLIT.TableIndex table6 = new EFF_SPLIT.TableIndex((uint)DataBase.FileEFF._Table6.TableLines.Count);
                for (int i = 0; i < DataBase.FileEFF._Table6.TableLines.Count; i++)
                {
                    table6.Entries[i] = new EFF_SPLIT.TableEntry();
                    table6.Entries[i].Value = DataBase.FileEFF._Table6.TableLines.Where(x => x.Value.OrderID == i).Select(x => x.Value.Line).FirstOrDefault() ?? new byte[32];
                }

                int table9GroupCount = DataBase.FileEFF._Table9.Table9Lines.Count != 0 ? DataBase.FileEFF._Table9.Table9Lines.Max(x => x.Value.GroupOrderID) + 1 : 0;
                EFF_SPLIT.Table09 table9 = new EFF_SPLIT.Table09((uint)table9GroupCount);
                for (int i = 0; i < table9GroupCount; i++)
                {
                    var selected = DataBase.FileEFF._Table9.Table9Lines.Where(x => x.Value.GroupOrderID == i);
                    int table9EntryCount = selected.Count() != 0 ? selected.Max(x => x.Value.EntryOrderID) + 1 : 0;
                    table9.Entries[i] = new EFF_SPLIT.TableIndex((uint)table9EntryCount);

                    for (int j = 0; j < table9EntryCount; j++)
                    {
                        table9.Entries[i].Entries[j] = new EFF_SPLIT.TableEntry();
                        table9.Entries[i].Entries[j].Value = selected.Where(x => x.Value.EntryOrderID == j).Select(x => x.Value.Line).FirstOrDefault() ?? new byte[40];
                    }
                }

                byte[] content = new byte[46];
                content[0x08] = 0xFE;
                content[0x22] = 0x10;

                EFF_SPLIT.TableEffectType table7 = null;
                EFF_SPLIT.TableEffectType table8 = null;

                {
                    //table7
                    var selectedtable7 = DataBase.FileEFF._TableEffectEntry.EffectEntry.Where(x => x.Value.TableID == EffectEntryTableID.Table7);
                    int table7GroupCount = selectedtable7.Count() != 0 ? selectedtable7.Max(x => x.Value.GroupOrderID) + 1 : 0;
                    if (DataBase.FileEFF._Table7_Effect0_Group.Table_Effect_Group.Count != 0 && DataBase.FileEFF._Table7_Effect0_Group.Table_Effect_Group.Max(x => x.Value.OrderID) >= table7GroupCount)
                    {
                        table7GroupCount = DataBase.FileEFF._Table7_Effect0_Group.Table_Effect_Group.Max(x => x.Value.OrderID) + 1;
                    }

                    table7 = new EFF_SPLIT.TableEffectType((uint)table7GroupCount);

                    for (int i = 0; i < table7GroupCount; i++)
                    {
                        var selectedtable7GroupEntries = selectedtable7.Where(x => x.Value.GroupOrderID == i);
                        int selectedtable7GroupEntriesCount = selectedtable7GroupEntries.Count() != 0 ? selectedtable7GroupEntries.Max(x => x.Value.EntryOrderID) + 1 : 0;

                        byte[] header = DataBase.FileEFF._Table7_Effect0_Group.Table_Effect_Group.Where(x => x.Value.OrderID == i).Select(x => x.Value.Line).FirstOrDefault() ?? content;
                        byte[] headerFix = new byte[48];
                        EndianBitConverter.GetBytes((ushort)selectedtable7GroupEntriesCount, DataBase.FileEFF.Endian).CopyTo(headerFix, 0);
                        header.CopyTo(headerFix, 2);

                        table7.Groups[i] = new EFF_SPLIT.EffectGroup((uint)selectedtable7GroupEntriesCount);
                        table7.Groups[i].Header = headerFix;

                        for (int j = 0; j < selectedtable7GroupEntriesCount; j++)
                        {
                            var Entry = selectedtable7GroupEntries.Where(x => x.Value.EntryOrderID == j).Select(x => x.Value.Line).FirstOrDefault() ?? new byte[300];
                            table7.Groups[i].Entries[j] = new EFF_SPLIT.EffectEntry();
                            table7.Groups[i].Entries[j].Value = Entry;
                        }
                    }
                }

                {
                    //table8
                    var selectedtable8 = DataBase.FileEFF._TableEffectEntry.EffectEntry.Where(x => x.Value.TableID == EffectEntryTableID.Table8);
                    int table8GroupCount = selectedtable8.Count() != 0 ? selectedtable8.Max(x => x.Value.GroupOrderID) + 1 : 0;
                    if (DataBase.FileEFF._Table8_Effect1_Group.Table_Effect_Group.Count != 0 && DataBase.FileEFF._Table8_Effect1_Group.Table_Effect_Group.Max(x => x.Value.OrderID) >= table8GroupCount)
                    {
                        table8GroupCount = DataBase.FileEFF._Table8_Effect1_Group.Table_Effect_Group.Max(x => x.Value.OrderID) + 1;
                    }

                    table8 = new EFF_SPLIT.TableEffectType((uint)table8GroupCount);

                    for (int i = 0; i < table8GroupCount; i++)
                    {
                        var selectedtable8GroupEntries = selectedtable8.Where(x => x.Value.GroupOrderID == i);
                        int selectedtable8GroupEntriesCount = selectedtable8GroupEntries.Count() != 0 ? selectedtable8GroupEntries.Max(x => x.Value.EntryOrderID) + 1 : 0;

                        byte[] header = DataBase.FileEFF._Table8_Effect1_Group.Table_Effect_Group.Where(x => x.Value.OrderID == i).Select(x => x.Value.Line).FirstOrDefault() ?? content;
                        byte[] headerFix = new byte[48];
                        EndianBitConverter.GetBytes((ushort)selectedtable8GroupEntriesCount, DataBase.FileEFF.Endian).CopyTo(headerFix, 0);
                        header.CopyTo(headerFix, 2);

                        table8.Groups[i] = new EFF_SPLIT.EffectGroup((uint)selectedtable8GroupEntriesCount);
                        table8.Groups[i].Header = headerFix;

                        for (int j = 0; j < selectedtable8GroupEntriesCount; j++)
                        {
                            var Entry = selectedtable8GroupEntries.Where(x => x.Value.EntryOrderID == j).Select(x => x.Value.Line).FirstOrDefault() ?? new byte[300];
                            table8.Groups[i].Entries[j] = new EFF_SPLIT.EffectEntry();
                            table8.Groups[i].Entries[j].Value = Entry;
                        }
                    }

                }

                EFF_SPLIT.TablesGroup tablesGroup = new EFF_SPLIT.TablesGroup();
                tablesGroup.Table00 = table0;
                tablesGroup.Table01 = table1;
                tablesGroup.Table02 = table2;
                tablesGroup.Table03 = table3;
                tablesGroup.Table04 = table4;
                tablesGroup.Table06 = table6;
                tablesGroup.Table09 = table9;
                tablesGroup.Table07_Effect_0_Type = table7;
                tablesGroup.Table08_Effect_1_Type = table8;

                EFF_SPLIT.Join join = new EFF_SPLIT.Join(tablesGroup);
                byte[][] tpl5 = DataBase.FileEFF.Table5Tpl;
                byte[][] bin10 = DataBase.FileEFF.Table10Bin;
                byte[][] tpl10 = DataBase.FileEFF.Table10Tpl;
                join.WriteTable05 = (bw, isPS2) => EFF_SPLIT.Repack.WriteTable05(bw, tpl5);
                join.WriteTable10 = (bw, isPS2) => EFF_SPLIT.Repack.WriteTable10(bw, bin10, tpl10);
                join.Create_EFF_File(stream, DataBase.FileEFF.Endian);

            }
        }

        #endregion

    }
}

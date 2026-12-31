using OpenTK;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Re4QuadExtremeEditor.src.Class.Files
{
    /// <summary>
    /// Classe que representa os arquivos .ITA (Items) e .AEV (Eventos);
    /// </summary>
    public class FileSpecialGroup
    {
        /// <summary>
        /// de qual versão do re4 que é o arquivo;
        /// </summary>
        public Re4Version GetRe4Version { get; }
        /// <summary>
        /// especifica se é ITA ou AEV;
        /// </summary>
        public SpecialFileFormat GetSpecialFileFormat { get; }
        /// <summary>
        /// <para>aqui contem o comeco do arquivo 16 bytes fixos;</para>
        /// <para>offset 0, 1 e 2 formato do arquivo, ascii: AEV ou ITA;</para>
        /// <para>offset 3 fixo: 0x00;</para>
        /// <para>offset 4 e 5: AEV: 0x0401 e ITA: 0x0501;</para>
        /// <para>offset 6 e 7: ushort value usado para a quantidade de "linhas";</para>
        /// </summary>
        public byte[] StartFile;
        /// <summary>
        /// <para>aqui contem o conteudo de todos os "Speciais" do mapa;</para>
        /// <para>id da linha, sequencia de 176 bytes (.ITA) para re4 classic;</para>
        /// <para>id da linha, sequencia de 156 bytes (.ITA) para re4 uhd;</para>
        /// <para>id da linha, sequencia de 160 bytes (.AEV) para re4 classic;</para>
        /// <para>id da linha, sequencia de 156 bytes (.AEV) para re4 uhd;</para>
        /// </summary>
        public Dictionary<ushort, byte[]> Lines;
        /// <summary>
        /// aqui contem o resto to arquivo, a parte não usada;
        /// </summary>
        public byte[] EndFile;
        /// <summary>
        /// Id para ser usado para adicionar novas linhas;
        /// </summary>
        public ushort IdForNewLine = 0;

        /// <summary>
        /// lista de FirtIndex offset[0x36]
        /// <para>Specialindex, line</para>
        /// </summary>
        public Dictionary<byte, List<ushort>> FirtIndexList;

        /// <summary>
        /// lista de SecundIndex, somente para o tipo item
        /// <para>SecundIndex, Line</para>
        /// </summary>
        public Dictionary<ushort, List<ushort>> SecundIndexList;

        public FileSpecialGroup(Re4Version version, SpecialFileFormat fileFormat)
        {
            GetRe4Version = version;
            GetSpecialFileFormat = fileFormat;
            StartFile = new byte[16];
            Lines = new Dictionary<ushort, byte[]>();
            EndFile = new byte[0];

            FirtIndexList = new Dictionary<byte, List<ushort>>();
            SecundIndexList = new Dictionary<ushort, List<ushort>>();

            Methods = new SpecialMethods();
            Methods.ReturnRe4Version = ReturnRe4Version;
            Methods.GetSpecialFileFormat = GetSpecialFileFormatMethod;

            Methods.GetSpecialType = GetSpecialType;
            Methods.GetSpecialZoneCategory = GetSpecialZoneCategory;
            Methods.GetRefInteractionType = GetRefInteractionType;
            
            Methods.ReturnLine = ReturnLine;
            Methods.SetLine = SetLine;

            Methods.ReturnByteFromPosition = ReturnByteFromPosition;
            Methods.SetByteFromPosition = SetByteFromPosition;

            Methods.ReturnSpecialType = ReturnSpecialType;
            Methods.SetSpecialType = SetSpecialType;
            Methods.ReturnSpecialIndex = ReturnSpecialIndex;
            Methods.SetSpecialIndex = SetSpecialIndex;

            #region PART1
            Methods.ReturnUnknown_GG = ReturnUnknown_GG;
            Methods.SetUnknown_GG = SetUnknown_GG;
            Methods.ReturnUnknown_GH = ReturnUnknown_GH;
            Methods.SetUnknown_GH = SetUnknown_GH;
            Methods.ReturnCategoy = ReturnCategory;
            Methods.SetCategoy = SetCategory;
            Methods.ReturnUnknown_GK = ReturnUnknown_GK;
            Methods.SetUnknown_GK = SetUnknown_GK;

           
            //TriggerZone
            Methods.ReturnTriggerZoneCorner0_X = ReturnTriggerZoneCorner0_X;
            Methods.ReturnTriggerZoneCorner0_Z = ReturnTriggerZoneCorner0_Z;
            Methods.ReturnTriggerZoneCorner1_X = ReturnTriggerZoneCorner1_X;
            Methods.ReturnTriggerZoneCorner1_Z = ReturnTriggerZoneCorner1_Z;
            Methods.ReturnTriggerZoneCorner2_X = ReturnTriggerZoneCorner2_X;
            Methods.ReturnTriggerZoneCorner2_Z = ReturnTriggerZoneCorner2_Z;
            Methods.ReturnTriggerZoneCorner3_X = ReturnTriggerZoneCorner3_X;
            Methods.ReturnTriggerZoneCorner3_Z = ReturnTriggerZoneCorner3_Z;
            Methods.ReturnTriggerZoneTrueY = ReturnTriggerZoneTrueY;
            Methods.ReturnTriggerZoneMoreHeight = ReturnTriggerZoneMoreHeight;
            Methods.ReturnTriggerZoneCircleRadius = ReturnTriggerZoneCircleRadius;
            Methods.ReturnTriggerZoneCorner0_X_Hex = ReturnTriggerZoneCorner0_X_Hex;
            Methods.ReturnTriggerZoneCorner0_Z_Hex = ReturnTriggerZoneCorner0_Z_Hex;
            Methods.ReturnTriggerZoneCorner1_X_Hex = ReturnTriggerZoneCorner1_X_Hex;
            Methods.ReturnTriggerZoneCorner1_Z_Hex = ReturnTriggerZoneCorner1_Z_Hex;
            Methods.ReturnTriggerZoneCorner2_X_Hex = ReturnTriggerZoneCorner2_X_Hex;
            Methods.ReturnTriggerZoneCorner2_Z_Hex = ReturnTriggerZoneCorner2_Z_Hex;
            Methods.ReturnTriggerZoneCorner3_X_Hex = ReturnTriggerZoneCorner3_X_Hex;
            Methods.ReturnTriggerZoneCorner3_Z_Hex = ReturnTriggerZoneCorner3_Z_Hex;
            Methods.ReturnTriggerZoneTrueY_Hex = ReturnTriggerZoneTrueY_Hex;
            Methods.ReturnTriggerZoneMoreHeight_Hex = ReturnTriggerZoneMoreHeight_Hex;
            Methods.ReturnTriggerZoneCircleRadius_Hex = ReturnTriggerZoneCircleRadius_Hex;
            Methods.SetTriggerZoneCorner0_X = SetTriggerZoneCorner0_X;
            Methods.SetTriggerZoneCorner0_Z = SetTriggerZoneCorner0_Z;
            Methods.SetTriggerZoneCorner1_X = SetTriggerZoneCorner1_X;
            Methods.SetTriggerZoneCorner1_Z = SetTriggerZoneCorner1_Z;
            Methods.SetTriggerZoneCorner2_X = SetTriggerZoneCorner2_X;
            Methods.SetTriggerZoneCorner2_Z = SetTriggerZoneCorner2_Z;
            Methods.SetTriggerZoneCorner3_X = SetTriggerZoneCorner3_X;
            Methods.SetTriggerZoneCorner3_Z = SetTriggerZoneCorner3_Z;
            Methods.SetTriggerZoneTrueY = SetTriggerZoneTrueY;
            Methods.SetTriggerZoneMoreHeight = SetTriggerZoneMoreHeight;
            Methods.SetTriggerZoneCircleRadius = SetTriggerZoneCircleRadius;
            Methods.SetTriggerZoneCorner0_X_Hex = SetTriggerZoneCorner0_X_Hex;
            Methods.SetTriggerZoneCorner0_Z_Hex = SetTriggerZoneCorner0_Z_Hex;
            Methods.SetTriggerZoneCorner1_X_Hex = SetTriggerZoneCorner1_X_Hex;
            Methods.SetTriggerZoneCorner1_Z_Hex = SetTriggerZoneCorner1_Z_Hex;
            Methods.SetTriggerZoneCorner2_X_Hex = SetTriggerZoneCorner2_X_Hex;
            Methods.SetTriggerZoneCorner2_Z_Hex = SetTriggerZoneCorner2_Z_Hex;
            Methods.SetTriggerZoneCorner3_X_Hex = SetTriggerZoneCorner3_X_Hex;
            Methods.SetTriggerZoneCorner3_Z_Hex = SetTriggerZoneCorner3_Z_Hex;
            Methods.SetTriggerZoneTrueY_Hex = SetTriggerZoneTrueY_Hex;
            Methods.SetTriggerZoneMoreHeight_Hex = SetTriggerZoneMoreHeight_Hex;
            Methods.SetTriggerZoneCircleRadius_Hex = SetTriggerZoneCircleRadius_Hex;


            Methods.ReturnUnknown_KG = ReturnUnknown_KG;
            Methods.SetUnknown_KG = SetUnknown_KG;
            Methods.ReturnUnknown_KJ = ReturnUnknown_KJ;
            Methods.SetUnknown_KJ = SetUnknown_KJ;
            Methods.ReturnUnknown_LI = ReturnUnknown_LI;
            Methods.SetUnknown_LI = SetUnknown_LI;
            Methods.ReturnUnknown_LO = ReturnUnknown_LO;
            Methods.SetUnknown_LO = SetUnknown_LO;
            Methods.ReturnUnknown_LU = ReturnUnknown_LU;
            Methods.SetUnknown_LU = SetUnknown_LU;
            Methods.ReturnUnknown_LH = ReturnUnknown_LH;
            Methods.SetUnknown_LH = SetUnknown_LH;
            Methods.ReturnUnknown_MI = ReturnUnknown_MI;
            Methods.SetUnknown_MI = SetUnknown_MI;
            Methods.ReturnUnknown_MO = ReturnUnknown_MO;
            Methods.SetUnknown_MO = SetUnknown_MO;
            Methods.ReturnUnknown_MU = ReturnUnknown_MU;
            Methods.SetUnknown_MU = SetUnknown_MU;
            Methods.ReturnUnknown_NI = ReturnUnknown_NI;
            Methods.SetUnknown_NI = SetUnknown_NI;
            Methods.ReturnUnknown_NO = ReturnUnknown_NO;
            Methods.SetUnknown_NO = SetUnknown_NO;
            Methods.ReturnUnknown_NS = ReturnUnknown_NS;
            Methods.SetUnknown_NS = SetUnknown_NS;
            Methods.ReturnRefInteractionType = ReturnRefInteractionType;
            Methods.SetRefInteractionType = SetRefInteractionType;
            Methods.ReturnRefInteractionIndex = ReturnRefInteractionIndex;
            Methods.SetRefInteractionIndex = SetRefInteractionIndex;
            Methods.ReturnUnknown_NT = ReturnUnknown_NT;
            Methods.SetUnknown_NT = SetUnknown_NT;
            Methods.ReturnUnknown_NU = ReturnUnknown_NU;
            Methods.SetUnknown_NU = SetUnknown_NU;
            Methods.ReturnPromptMessage = ReturnPromptMessage;
            Methods.SetPromptMessage = SetPromptMessage;
            Methods.ReturnUnknown_PI = ReturnUnknown_PI;
            Methods.SetUnknown_PI = SetUnknown_PI;
            Methods.ReturnUnknown_PO = ReturnUnknown_PO;
            Methods.SetUnknown_PO = SetUnknown_PO;
            Methods.ReturnUnknown_PU = ReturnUnknown_PU;
            Methods.SetUnknown_PU = SetUnknown_PU;
            Methods.ReturnUnknown_PK = ReturnUnknown_PK;
            Methods.SetUnknown_PK = SetUnknown_PK;
            Methods.ReturnMessageColor = ReturnMessageColor;
            Methods.SetMessageColor = SetMessageColor;
            Methods.ReturnUnknown_QI = ReturnUnknown_QI;
            Methods.SetUnknown_QI = SetUnknown_QI;
            Methods.ReturnUnknown_QO = ReturnUnknown_QO;
            Methods.SetUnknown_QO = SetUnknown_QO;

            //CLASSIC
            Methods.ReturnUnknown_QU = ReturnUnknown_QU;
            Methods.SetUnknown_QU = SetUnknown_QU;
            #endregion


            #region part2 and itens
            // itens (ITA)


            Methods.ReturnObjPointW = ReturnObjPointW;
            Methods.SetObjPointW = SetObjPointW;

            Methods.ReturnObjPointW_onlyClassic = ReturnObjPointW_onlyClassic;
            Methods.SetObjPointW_onlyClassic = SetObjPointW_onlyClassic;


            Methods.ReturnObjPointX_Hex = ReturnObjPositionX_Hex;
            Methods.ReturnObjPointY_Hex = ReturnObjPositionY_Hex;
            Methods.ReturnObjPointZ_Hex = ReturnObjPositionZ_Hex;         
            Methods.ReturnUnknown_RI_X_Hex = ReturnUnknown_RI_X_Hex;
            Methods.ReturnUnknown_RI_Y_Hex = ReturnUnknown_RI_Y_Hex;
            Methods.ReturnUnknown_RI_Z_Hex = ReturnUnknown_RI_Z_Hex;
            Methods.ReturnItemTriggerRadius_Hex = ReturnItemTriggerRadius_Hex;
            Methods.ReturnItemAngleX_Hex = ReturnItemAngleX_Hex;
            Methods.ReturnItemAngleY_Hex = ReturnItemAngleY_Hex;
            Methods.ReturnItemAngleZ_Hex = ReturnItemAngleZ_Hex;
            Methods.SetObjPointX_Hex = SetObjPositionX_Hex;
            Methods.SetObjPointY_Hex = SetObjPositionY_Hex;
            Methods.SetObjPointZ_Hex = SetObjPositionZ_Hex;
            Methods.SetUnknown_RI_X_Hex = SetUnknown_RI_X_Hex;
            Methods.SetUnknown_RI_Y_Hex = SetUnknown_RI_Y_Hex;
            Methods.SetUnknown_RI_Z_Hex = SetUnknown_RI_Z_Hex;
            Methods.SetItemTriggerRadius_Hex = SetItemTriggerRadius_Hex;
            Methods.SetItemAngleX_Hex = SetItemAngleX_Hex;
            Methods.SetItemAngleY_Hex = SetItemAngleY_Hex;
            Methods.SetItemAngleZ_Hex = SetItemAngleZ_Hex;
            Methods.ReturnObjPointX = ReturnObjPositionX;
            Methods.ReturnObjPointY = ReturnObjPositionY;
            Methods.ReturnObjPointZ = ReturnObjPositionZ;
            Methods.ReturnUnknown_RI_X = ReturnUnknown_RI_X;
            Methods.ReturnUnknown_RI_Y = ReturnUnknown_RI_Y;
            Methods.ReturnUnknown_RI_Z = ReturnUnknown_RI_Z;
            Methods.ReturnItemTriggerRadius = ReturnItemTriggerRadius;
            Methods.ReturnItemAngleX = ReturnItemAngleX;
            Methods.ReturnItemAngleY = ReturnItemAngleY;
            Methods.ReturnItemAngleZ = ReturnItemAngleZ;
            Methods.SetObjPointX = SetObjPositionX;
            Methods.SetObjPointY = SetObjPositionY;
            Methods.SetObjPointZ = SetObjPositionZ;
            Methods.SetUnknown_RI_X = SetUnknown_RI_X;
            Methods.SetUnknown_RI_Y = SetUnknown_RI_Y;
            Methods.SetUnknown_RI_Z = SetUnknown_RI_Z;   
            Methods.SetItemTriggerRadius = SetItemTriggerRadius;
            Methods.SetItemAngleX = SetItemAngleX;
            Methods.SetItemAngleY = SetItemAngleY;
            Methods.SetItemAngleZ = SetItemAngleZ;

            // itens (ITA)

   
            Methods.ReturnUnknown_RI_W = ReturnUnknown_RI_W; 
            Methods.SetUnknown_RI_W = SetUnknown_RI_W;
            Methods.ReturnItemAngleW = ReturnItemAngleW;
            Methods.SetItemAngleW = SetItemAngleW;

            Methods.ReturnUnknown_RO = ReturnUnknown_RO;
            Methods.SetUnknown_RO = SetUnknown_RO;
            Methods.ReturnItemNumber = ReturnItemNumber;
            Methods.SetItemNumber = SetItemNumber;
            Methods.ReturnUnknown_RU = ReturnUnknown_RU;
            Methods.SetUnknown_RU = SetUnknown_RU;
            Methods.ReturnItemAmount = ReturnItemAmount;
            Methods.SetItemAmount = SetItemAmount;
            Methods.ReturnSecundIndex = ReturnSecundIndex;
            Methods.SetSecundIndex = SetSecundIndex;
            Methods.ReturnItemAuraType = ReturnItemAuraType;
            Methods.SetItemAuraType = SetItemAuraType;

            Methods.ReturnUnknown_QM = ReturnUnknown_QM;
            Methods.SetUnknown_QM = SetUnknown_QM;
            Methods.ReturnUnknown_QL = ReturnUnknown_QL;
            Methods.SetUnknown_QL = SetUnknown_QL;
            Methods.ReturnUnknown_QR = ReturnUnknown_QR;
            Methods.SetUnknown_QR = SetUnknown_QR;
            Methods.ReturnUnknown_QH = ReturnUnknown_QH;
            Methods.SetUnknown_QH = SetUnknown_QH;
            Methods.ReturnUnknown_QG = ReturnUnknown_QG;
            Methods.SetUnknown_QG = SetUnknown_QG;



            //ITA classic
            Methods.ReturnUnknown_VS = ReturnUnknown_VS;
            Methods.SetUnknown_VS = SetUnknown_VS;
            Methods.ReturnUnknown_VT = ReturnUnknown_VT;
            Methods.SetUnknown_VT = SetUnknown_VT;
            Methods.ReturnUnknown_VI = ReturnUnknown_VI;
            Methods.SetUnknown_VI = SetUnknown_VI;
            Methods.ReturnUnknown_VO = ReturnUnknown_VO;
            Methods.SetUnknown_VO = SetUnknown_VO;

            #endregion

            #region part2, Unknown/geral types

            //special Unknown/geral types
            Methods.ReturnUnknown_HH = ReturnUnknown_HH;
            Methods.SetUnknown_HH = SetUnknown_HH;
            Methods.ReturnUnknown_HK = ReturnUnknown_HK;
            Methods.SetUnknown_HK = SetUnknown_HK;
            Methods.ReturnUnknown_HL = ReturnUnknown_HL;
            Methods.SetUnknown_HL = SetUnknown_HL;
            Methods.ReturnUnknown_HM = ReturnUnknown_HM;
            Methods.SetUnknown_HM = SetUnknown_HM;
            Methods.ReturnUnknown_HN = ReturnUnknown_HN;
            Methods.SetUnknown_HN = SetUnknown_HN;
            Methods.ReturnUnknown_HR = ReturnUnknown_HR;
            Methods.SetUnknown_HR = SetUnknown_HR;
            Methods.ReturnUnknown_RH = ReturnUnknown_RH;
            Methods.SetUnknown_RH = SetUnknown_RH;
            Methods.ReturnUnknown_RJ = ReturnUnknown_RJ;
            Methods.SetUnknown_RJ = SetUnknown_RJ;
            Methods.ReturnUnknown_RK = ReturnUnknown_RK;
            Methods.SetUnknown_RK = SetUnknown_RK;
            Methods.ReturnUnknown_RL = ReturnUnknown_RL;
            Methods.SetUnknown_RL = SetUnknown_RL;
            Methods.ReturnUnknown_RM = ReturnUnknown_RM;
            Methods.SetUnknown_RM = SetUnknown_RM;
            Methods.ReturnUnknown_RN = ReturnUnknown_RN;
            Methods.SetUnknown_RN = SetUnknown_RN;
            Methods.ReturnUnknown_RP = ReturnUnknown_RP;
            Methods.SetUnknown_RP = SetUnknown_RP;
            Methods.ReturnUnknown_RQ = ReturnUnknown_RQ;
            Methods.SetUnknown_RQ = SetUnknown_RQ;
            Methods.ReturnUnknown_TG = ReturnUnknown_TG;
            Methods.SetUnknown_TG = SetUnknown_TG;
            Methods.ReturnUnknown_TH = ReturnUnknown_TH;
            Methods.SetUnknown_TH = SetUnknown_TH;
            Methods.ReturnUnknown_TJ = ReturnUnknown_TJ;
            Methods.SetUnknown_TJ = SetUnknown_TJ;
            Methods.ReturnUnknown_TK = ReturnUnknown_TK;
            Methods.SetUnknown_TK = SetUnknown_TK;
            Methods.ReturnUnknown_TL = ReturnUnknown_TL;
            Methods.SetUnknown_TL = SetUnknown_TL;
            Methods.ReturnUnknown_TM = ReturnUnknown_TM;
            Methods.SetUnknown_TM = SetUnknown_TM;
            Methods.ReturnUnknown_TN = ReturnUnknown_TN;
            Methods.SetUnknown_TN = SetUnknown_TN;
            Methods.ReturnUnknown_TP = ReturnUnknown_TP;
            Methods.SetUnknown_TP = SetUnknown_TP;
            Methods.ReturnUnknown_TQ = ReturnUnknown_TQ;
            Methods.SetUnknown_TQ = SetUnknown_TQ;

            // para os outros specials

            Methods.ReturnNeededItemNumber = ReturnNeededItemNumber;
            Methods.SetNeededItemNumber = SetNeededItemNumber;
            Methods.ReturnEnemyGroup = ReturnUnknown_HK_Ushort;
            Methods.SetEnemyGroup = SetUnknown_HK_Ushort;
            Methods.ReturnRoomMessage = ReturnUnknown_HK_Ushort;
            Methods.SetRoomMessage = SetUnknown_HK_Ushort;
            Methods.ReturnMessageCutSceneID = ReturnMessageCutSceneID;
            Methods.SetMessageCutSceneID = SetMessageCutSceneID;
            Methods.ReturnMessageID = ReturnMessageID;
            Methods.SetMessageID = SetMessageID;
            Methods.ReturnActivationType = ReturnActivationType;
            Methods.SetActivationType = SetActivationType;
            Methods.ReturnDamageType = ReturnDamageType;
            Methods.SetDamageType = SetDamageType;
            Methods.ReturnBlockingType = ReturnBlockingType;
            Methods.SetBlockingType = SetBlockingType;
            Methods.ReturnUnknown_SJ = ReturnUnknown_SJ;
            Methods.SetUnknown_SJ = SetUnknown_SJ;
            Methods.ReturnDamageAmount = ReturnDamageAmount;
            Methods.SetDamageAmount = SetDamageAmount;

            // warp door
            Methods.ReturnDestinationFacingAngle = ReturnDestinationFacingAngle;
            Methods.SetDestinationFacingAngle = SetDestinationFacingAngle;
            Methods.ReturnDestinationFacingAngle_Hex = ReturnDestinationFacingAngle_Hex;
            Methods.SetDestinationFacingAngle_Hex = SetDestinationFacingAngle_Hex;

            Methods.ReturnDestinationRoom = ReturnDestinationRoom;
            Methods.SetDestinationRoom = SetDestinationRoom;

            Methods.ReturnLockedDoorType = ReturnLockedDoorType;
            Methods.SetLockedDoorType = SetLockedDoorType;
            Methods.ReturnLockedDoorIndex = ReturnLockedDoorIndex;
            Methods.SetLockedDoorIndex = SetLockedDoorIndex;



            // localTeleportation
            Methods.ReturnTeleportationFacingAngle = ReturnLocationAndLadderFacingAngle; // basicamente aqui é os mesmos offsets
            Methods.SetTeleportationFacingAngle = SetLocationAndLadderFacingAngle;
            Methods.ReturnTeleportationFacingAngle_Hex = ReturnLocationAndLadderFacingAngle_Hex;
            Methods.SetTeleportationFacingAngle_Hex = SetLocationAndLadderFacingAngle_Hex;
            #endregion

            #region LadderClimbUp
            //LadderClimbUp
            Methods.ReturnLadderFacingAngle = ReturnLocationAndLadderFacingAngle;
            Methods.SetLadderFacingAngle = SetLocationAndLadderFacingAngle;
            Methods.ReturnLadderFacingAngle_Hex = ReturnLocationAndLadderFacingAngle_Hex;
            Methods.SetLadderFacingAngle_Hex = SetLocationAndLadderFacingAngle_Hex;
            Methods.ReturnLadderStepCount = ReturnLadderStepCount;
            Methods.SetLadderStepCount = SetLadderStepCount;
            Methods.ReturnLadderParameter0 = ReturnLadderParameter0;
            Methods.SetLadderParameter0 = SetLadderParameter0;
            Methods.ReturnLadderParameter1 = ReturnLadderParameter1;
            Methods.SetLadderParameter1 = SetLadderParameter1;
            Methods.ReturnLadderParameter2 = ReturnLadderParameter2;
            Methods.SetLadderParameter2 = SetLadderParameter2;
            Methods.ReturnLadderParameter3 = ReturnLadderParameter3;
            Methods.SetLadderParameter3 = SetLadderParameter3;
            Methods.ReturnUnknown_SG = ReturnUnknown_SG;
            Methods.SetUnknown_SG = SetUnknown_SG;
            Methods.ReturnUnknown_SH = ReturnUnknown_SH;
            Methods.SetUnknown_SH = SetUnknown_SH;
            #endregion

            #region GrappleGun
            //GrappleGun
            Methods.ReturnGrappleGunEndPointX = ReturnGrappleGunEndPointX;
            Methods.SetGrappleGunEndPointX = SetGrappleGunEndPointX;
            Methods.ReturnGrappleGunEndPointY = ReturnGrappleGunEndPointY;
            Methods.SetGrappleGunEndPointY = SetGrappleGunEndPointY;
            Methods.ReturnGrappleGunEndPointZ = ReturnGrappleGunEndPointZ;
            Methods.SetGrappleGunEndPointZ = SetGrappleGunEndPointZ;
            Methods.ReturnGrappleGunEndPointW = ReturnUnknown_RI_W;
            Methods.SetGrappleGunEndPointW = SetUnknown_RI_W;
            Methods.ReturnGrappleGunThirdPointX = ReturnGrappleGunThirdPointX;
            Methods.SetGrappleGunThirdPointX = SetGrappleGunThirdPointX;
            Methods.ReturnGrappleGunThirdPointY = ReturnGrappleGunThirdPointY;
            Methods.SetGrappleGunThirdPointY = SetGrappleGunThirdPointY;
            Methods.ReturnGrappleGunThirdPointZ = ReturnGrappleGunThirdPointZ;
            Methods.SetGrappleGunThirdPointZ = SetGrappleGunThirdPointZ;
            Methods.ReturnGrappleGunThirdPointW = ReturnGrappleGunThirdPointW;
            Methods.SetGrappleGunThirdPointW = SetGrappleGunThirdPointW;
            Methods.ReturnGrappleGunFacingAngle = ReturnGrappleGunFacingAngle;
            Methods.SetGrappleGunFacingAngle = SetGrappleGunFacingAngle;
            Methods.ReturnGrappleGunEndPointX_Hex = ReturnGrappleGunEndPointX_Hex;
            Methods.SetGrappleGunEndPointX_Hex = SetGrappleGunEndPointX_Hex;
            Methods.ReturnGrappleGunEndPointY_Hex = ReturnGrappleGunEndPointY_Hex;
            Methods.SetGrappleGunEndPointY_Hex = SetGrappleGunEndPointY_Hex;
            Methods.ReturnGrappleGunEndPointZ_Hex = ReturnGrappleGunEndPointZ_Hex;
            Methods.SetGrappleGunEndPointZ_Hex = SetGrappleGunEndPointZ_Hex;
            Methods.ReturnGrappleGunThirdPointX_Hex = ReturnGrappleGunThirdPointX_Hex;
            Methods.SetGrappleGunThirdPointX_Hex = SetGrappleGunThirdPointX_Hex;
            Methods.ReturnGrappleGunThirdPointY_Hex = ReturnGrappleGunThirdPointY_Hex;
            Methods.SetGrappleGunThirdPointY_Hex = SetGrappleGunThirdPointY_Hex;
            Methods.ReturnGrappleGunThirdPointZ_Hex = ReturnGrappleGunThirdPointZ_Hex;
            Methods.SetGrappleGunThirdPointZ_Hex = SetGrappleGunThirdPointZ_Hex;
            Methods.ReturnGrappleGunFacingAngle_Hex = ReturnGrappleGunFacingAngle_Hex;
            Methods.SetGrappleGunFacingAngle_Hex = SetGrappleGunFacingAngle_Hex;
            Methods.ReturnGrappleGunParameter0 = ReturnGrappleGunParameter0;
            Methods.SetGrappleGunParameter0 = SetGrappleGunParameter0;
            Methods.ReturnGrappleGunParameter1 = ReturnGrappleGunParameter1;
            Methods.SetGrappleGunParameter1 = SetGrappleGunParameter1;
            Methods.ReturnGrappleGunParameter2 = ReturnGrappleGunParameter2;
            Methods.SetGrappleGunParameter2 = SetGrappleGunParameter2;
            Methods.ReturnGrappleGunParameter3 = ReturnGrappleGunParameter3;
            Methods.SetGrappleGunParameter3 = SetGrappleGunParameter3;
            Methods.ReturnUnknown_SK = ReturnUnknown_SK;
            Methods.SetUnknown_SK = SetUnknown_SK;
            Methods.ReturnUnknown_SL = ReturnUnknown_SL;
            Methods.SetUnknown_SL = SetUnknown_SL;
            #endregion

            #region AshleyHiding
            //AshleyHiding
            Methods.ReturnAshleyHidingPointX = ReturnAshleyHidingPointX;
            Methods.SetAshleyHidingPointX = SetAshleyHidingPointX;
            Methods.ReturnAshleyHidingPointY = ReturnAshleyHidingPointY;
            Methods.SetAshleyHidingPointY = SetAshleyHidingPointY;
            Methods.ReturnAshleyHidingPointZ = ReturnAshleyHidingPointZ;
            Methods.SetAshleyHidingPointZ = SetAshleyHidingPointZ;
            Methods.ReturnAshleyHidingZoneCorner0_X = ReturnAshleyHidingZoneCorner0_X;
            Methods.SetAshleyHidingZoneCorner0_X = SetAshleyHidingZoneCorner0_X;
            Methods.ReturnAshleyHidingZoneCorner0_Z = ReturnAshleyHidingZoneCorner0_Z;
            Methods.SetAshleyHidingZoneCorner0_Z = SetAshleyHidingZoneCorner0_Z;
            Methods.ReturnAshleyHidingZoneCorner1_X = ReturnAshleyHidingZoneCorner1_X;
            Methods.SetAshleyHidingZoneCorner1_X = SetAshleyHidingZoneCorner1_X;
            Methods.ReturnAshleyHidingZoneCorner1_Z = ReturnAshleyHidingZoneCorner1_Z;
            Methods.SetAshleyHidingZoneCorner1_Z = SetAshleyHidingZoneCorner1_Z;
            Methods.ReturnAshleyHidingZoneCorner2_X = ReturnAshleyHidingZoneCorner2_X;
            Methods.SetAshleyHidingZoneCorner2_X = SetAshleyHidingZoneCorner2_X;
            Methods.ReturnAshleyHidingZoneCorner2_Z = ReturnAshleyHidingZoneCorner2_Z;
            Methods.SetAshleyHidingZoneCorner2_Z = SetAshleyHidingZoneCorner2_Z;
            Methods.ReturnAshleyHidingZoneCorner3_X = ReturnAshleyHidingZoneCorner3_X;
            Methods.SetAshleyHidingZoneCorner3_X = SetAshleyHidingZoneCorner3_X;
            Methods.ReturnAshleyHidingZoneCorner3_Z = ReturnAshleyHidingZoneCorner3_Z;
            Methods.SetAshleyHidingZoneCorner3_Z = SetAshleyHidingZoneCorner3_Z;
            Methods.ReturnAshleyHidingPointX_Hex = ReturnAshleyHidingPointX_Hex;
            Methods.SetAshleyHidingPointX_Hex = SetAshleyHidingPointX_Hex;
            Methods.ReturnAshleyHidingPointY_Hex = ReturnAshleyHidingPointY_Hex;
            Methods.SetAshleyHidingPointY_Hex = SetAshleyHidingPointY_Hex;
            Methods.ReturnAshleyHidingPointZ_Hex = ReturnAshleyHidingPointZ_Hex;
            Methods.SetAshleyHidingPointZ_Hex = SetAshleyHidingPointZ_Hex;
            Methods.ReturnAshleyHidingZoneCorner0_X_Hex = ReturnAshleyHidingZoneCorner0_X_Hex;
            Methods.SetAshleyHidingZoneCorner0_X_Hex = SetAshleyHidingZoneCorner0_X_Hex;
            Methods.ReturnAshleyHidingZoneCorner0_Z_Hex = ReturnAshleyHidingZoneCorner0_Z_Hex;
            Methods.SetAshleyHidingZoneCorner0_Z_Hex = SetAshleyHidingZoneCorner0_Z_Hex;
            Methods.ReturnAshleyHidingZoneCorner1_X_Hex = ReturnAshleyHidingZoneCorner1_X_Hex;
            Methods.SetAshleyHidingZoneCorner1_X_Hex = SetAshleyHidingZoneCorner1_X_Hex;
            Methods.ReturnAshleyHidingZoneCorner1_Z_Hex = ReturnAshleyHidingZoneCorner1_Z_Hex;
            Methods.SetAshleyHidingZoneCorner1_Z_Hex = SetAshleyHidingZoneCorner1_Z_Hex;
            Methods.ReturnAshleyHidingZoneCorner2_X_Hex = ReturnAshleyHidingZoneCorner2_X_Hex;
            Methods.SetAshleyHidingZoneCorner2_X_Hex = SetAshleyHidingZoneCorner2_X_Hex;
            Methods.ReturnAshleyHidingZoneCorner2_Z_Hex = ReturnAshleyHidingZoneCorner2_Z_Hex;
            Methods.SetAshleyHidingZoneCorner2_Z_Hex = SetAshleyHidingZoneCorner2_Z_Hex;
            Methods.ReturnAshleyHidingZoneCorner3_X_Hex = ReturnAshleyHidingZoneCorner3_X_Hex;
            Methods.SetAshleyHidingZoneCorner3_X_Hex = SetAshleyHidingZoneCorner3_X_Hex;
            Methods.ReturnAshleyHidingZoneCorner3_Z_Hex = ReturnAshleyHidingZoneCorner3_Z_Hex;
            Methods.SetAshleyHidingZoneCorner3_Z_Hex = SetAshleyHidingZoneCorner3_Z_Hex;
            Methods.ReturnUnknown_SM = ReturnUnknown_SM;
            Methods.SetUnknown_SM = SetUnknown_SM;
            Methods.ReturnUnknown_SN = ReturnUnknown_SN;
            Methods.SetUnknown_SN = SetUnknown_SN;
            Methods.ReturnUnknown_SP = ReturnUnknown_SP;
            Methods.SetUnknown_SP = SetUnknown_SP;
            Methods.ReturnUnknown_SQ = ReturnUnknown_SQ;
            Methods.SetUnknown_SQ = SetUnknown_SQ;
            Methods.ReturnUnknown_SR = ReturnUnknown_SR;
            Methods.SetUnknown_SR = SetUnknown_SR;
            Methods.ReturnUnknown_SS = ReturnUnknown_SS;
            Methods.SetUnknown_SS = SetUnknown_SS;
            #endregion

            DisplayMethods = new NodeDisplayMethods();
            DisplayMethods.GetNodeText = GetNodeText;
            DisplayMethods.GetNodeColor = GetNodeColor;
            Methods.GetNodeText = GetNodeText;

            MoveMethods = new NodeMoveMethods();
            MoveMethods.GetObjPostion_ToCamera = GetObjPostion_ToCamera;
            MoveMethods.GetObjAngleY_ToCamera = GetObjAngleY_ToCamera;
            MoveMethods.GetObjPostion_ToMove_General = GetObjPostion_ToMove_General;
            MoveMethods.SetObjPostion_ToMove_General = SetObjPostion_ToMove_General;
            MoveMethods.GetObjRotationAngles_ToMove = GetObjRotationAngles_ToMove;
            MoveMethods.SetObjRotationAngles_ToMove = SetObjRotationAngles_ToMove;
            MoveMethods.GetObjScale_ToMove = GetObjScale_ToMove;
            MoveMethods.SetObjScale_ToMove = SetObjScale_ToMove;
            MoveMethods.GetTriggerZoneCategory = ID =>
            {
                SpecialZoneCategory category = GetSpecialZoneCategory(ID);
                return category == SpecialZoneCategory.Category01 ? TriggerZoneCategory.Category01
                    : category == SpecialZoneCategory.Category02 ? TriggerZoneCategory.Category02 : TriggerZoneCategory.Disable;
            };

            MethodsForGL = new SpecialMethodsForGL();
            MethodsForGL.GetSpecialType = GetSpecialType;
            MethodsForGL.GetTriggerZone = GetTriggerZone;
            MethodsForGL.GetCircleTriggerZone = GetCircleTriggerZone;
            MethodsForGL.GetZoneCategory = GetSpecialZoneCategory;
            MethodsForGL.GetItemPosition = GetItemPosition;
            MethodsForGL.GetItemRotation = GetItemRotation;
            MethodsForGL.GetItemAltRotation = GetItemAltRotation;
            MethodsForGL.GetItemModelID = ReturnItemNumber;
            MethodsForGL.GetItemTrigggerRadius = GetItemTriggerRadiusToRender;
            MethodsForGL.GetSnakeEnemyModelID = GetSnakeEnemyModelIDToRender;
            MethodsForGL.GetSnakeEnemyScale = GetSnakeEnemyScale;
            MethodsForGL.GetSnakeEnemySet = ID => ReturnUnknown_PO(ID)[2];
            MethodsForGL.GetSnakeEnemyFlags = ID =>
            {
                byte[] pu = ReturnUnknown_PU(ID); // Linked to Action, Equip 1; then Equip 2 and Weapons
                return pu[0] | (uint)pu[1] << 8 | (uint)ReturnUnknown_PK(ID) << 16 | (uint)ReturnMessageColor(ID) << 24;
            };
            MethodsForGL.GetIsEnabled = ID => (Lines[ID][0x34] & 1) != 0;
            MethodsForGL.GetIsAtOtherObject = ID => { Vector3 at; return TryGetAssociatedPosition(ID, out at); };
            MethodsForGL.GetSnakeEnemyRotation = GetSnakeEnemyRotationToRender;

            ExtrasMethodsForGL = new ExtrasMethodsForGL();
            ExtrasMethodsForGL.GetSpecialType = GetSpecialType;
            ExtrasMethodsForGL.GetFirtPosition = GetFirtPosition;
            ExtrasMethodsForGL.GetWarpRotation = GetWarpRotation;
            ExtrasMethodsForGL.GetWarpAltRotation = GetWarpAltRotation;
            ExtrasMethodsForGL.GetLocationAndLadderRotation = GetLocationAndLadderRotation;
            ExtrasMethodsForGL.GetLocationAndLadderAltRotation = GetLocationAndLadderAltRotation;
            ExtrasMethodsForGL.GetLadderStepCount = ReturnLadderStepCount;
            ExtrasMethodsForGL.GetAshleyPoint = GetAshleyPoint;
            ExtrasMethodsForGL.GetAshleyHidingZoneCorner = GetAshleyHidingZoneCorner;
            ExtrasMethodsForGL.GetGrappleGunEndPosition = GetGrappleGunEndPosition;
            ExtrasMethodsForGL.GetGrappleGunThirdPosition = GetGrappleGunThirdPosition;
            ExtrasMethodsForGL.GetGrappleGunFacingAngleRotation = GetGrappleGunFacingAngleRotation;
            ExtrasMethodsForGL.GetGrappleGunFacingAngleAltRotation = GetGrappleGunFacingAngleAltRotation;
            ExtrasMethodsForGL.GetGrappleGunParameter3 = ReturnGrappleGunParameter3;

            ChangeAmountMethods = new NodeChangeAmountMethods();
            ChangeAmountMethods.AddNewLineID = AddNewLineID;
            ChangeAmountMethods.RemoveLineID = RemoveLineID;

        }


        /// <summary>
        /// Classe com os metodos que serão passados para classe Specialproperty;
        /// </summary>
        public SpecialMethods Methods { get; }

        /// <summary>
        /// classe com os metodos responsaveis pelo oque sera exibido no node;
        /// </summary>
        public NodeDisplayMethods DisplayMethods { get; }

        /// <summary>
        ///  classe com os metodos responsaveis pela movimentação dos objetos e da camera
        /// </summary>
        public NodeMoveMethods MoveMethods { get; }

        /// <summary>
        /// Classe com os metodos para o GL
        /// </summary>
        public SpecialMethodsForGL MethodsForGL { get; }

        /// <summary>
        /// outros metodos para rederizar os objetos faltantes
        /// </summary>
        public ExtrasMethodsForGL ExtrasMethodsForGL { get; }

        /// <summary>
        /// Classe com os metodos responsaveis para adicinar e remover linhas/lines
        /// </summary>
        public NodeChangeAmountMethods ChangeAmountMethods { get; }


        #region FixOffset

        private int FixOffset(int OffsetUHD)
        {
            int newOffset = OffsetUHD;
            if (GetRe4Version == Re4Version.Classic && OffsetUHD >= 0x5C)
            {
                newOffset += 0x4;
            }
            return newOffset;
        }

        //Item
        private int ItemFixOffset(int OffsetUHD)
        {
            int newOffset = OffsetUHD;
            if (GetRe4Version == Re4Version.Classic)
            {
                if (OffsetUHD >= 0x5C)
                {
                    newOffset += 0x4;
                }
                if (OffsetUHD >= 0x78)
                {
                    newOffset += 0x8; // são so 8, pois ja são somados 4 bytes acima
                }
            }
            return newOffset;
        }

        //LadderClimbUp
        private int LadderFixOffset(int OffsetUHD)
        {
            int newOffset = OffsetUHD;
            if (GetRe4Version == Re4Version.Classic)
            {
                if (OffsetUHD >= 0x5C)
                {
                    newOffset += 0x4;
                }
                if (OffsetUHD >= 0x68) // move os 4 bytes do descolamento de StartPoint.W
                {
                    newOffset += 0x4;
                }
                /*if (OffsetUHD >= 0x78) // aqui fica na possição original
                {
                    newOffset -= 0x4;
                }*/
            }
            return newOffset;
        }

        //AshleyHiding
        private int AshleyFixOffset(int OffsetUHD)
        {
            int newOffset = OffsetUHD;
            if (GetRe4Version == Re4Version.Classic)
            {
                if (OffsetUHD >= 0x5C)
                {
                    newOffset += 0x4;
                }
                if (OffsetUHD >= 0x8C)
                {
                    newOffset += 0x4;
                }
                if (OffsetUHD >= 0x5C && OffsetUHD <= 0x7F)
                {
                    newOffset += 0x10;
                }           
                if (OffsetUHD >= 0x80 && OffsetUHD <= 0x8B)
                {
                    newOffset = OffsetUHD -= 0x20;
                }
            }
            return newOffset;
        }

        //GrappleGun
        private int GrappleGunFixOffset(int OffsetUHD)
        {
            int newOffset = OffsetUHD;
            if (GetRe4Version == Re4Version.Classic)
            {
                if (OffsetUHD >= 0x5C)
                {
                    newOffset += 0x4;
                }
                if (OffsetUHD >= 0x68)
                {
                    newOffset += 0x4;
                }
                if (OffsetUHD >= 0x74)
                {
                    newOffset += 0x4;
                }
                if (OffsetUHD >= 0x80)
                {
                    newOffset += 0x4;
                }
            }
            return newOffset;
        }

        #endregion


        #region metodos para os Nodes

        // texto do treeNode
        public string GetNodeText(ushort ID)
        {

            if (Globals.TreeNodeRenderHexValues)
            {
                return BitConverter.ToString(Lines[ID]).Replace("-", "");
            }
            else
            {
                string r = "[" + ReturnSpecialIndex(ID).ToString("X2") + "] ";

                switch (GetSpecialType(ID))
                {
                    case SpecialType.T03_Items:
                        r += "[" + ReturnSecundIndex(ID).ToString("X4") + "] 0x";
                        ushort itemId = ReturnItemNumber(ID);
                        r += itemId.ToString("X4") + ": ";
                        // "Change Name in the tree": for the snake item (0x1000), show the name
                        // of the enemy currently set in Snake_EnemyId instead of the snake's own
                        // "Snake in the box" name - display-only, doesn't touch saved data.
                        ushort snakeEnemyIdForName = itemId == 0x1000 ? GetSnakeEnemyModelIDToRender(ID) : (ushort)0;
                        if (itemId == 0x1000 && Globals.RenderSnakeNameInTree && snakeEnemyIdForName != 0x0000 && DataBase.EnemiesIDs.ContainsKey(snakeEnemyIdForName))
                        {
                            r += DataBase.EnemiesIDs[snakeEnemyIdForName].Name;
                        }
                        else if (DataBase.ItemsIDs.ContainsKey(itemId))
                        {
                            r += DataBase.ItemsIDs[itemId].Name;
                        }
                        else 
                        {
                            r += Lang.GetAttributeText(aLang.ListBoxUnknownItem);
                        }
                        ushort amount = ReturnItemAmount(ID);

                        r += " (" + Lang.T("Amount") + ": ";

                        if (amount == 0)
                        {
                            r += Lang.T("Default");
                        }
                        else 
                        {
                            r += amount;
                        }

                        r += ") {" + Lang.T("Aura Type") + ": 0x";

                        ushort aura = ReturnItemAuraType(ID);
                        r += aura.ToString("X2") + "}";

                        // continuar
                        break;
                    case SpecialType.T00_GeneralPurpose:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType00_GeneralPurpose);
                        break;
                    case SpecialType.T01_WarpDoor:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType01_WarpDoor) + " [R" + ReturnDestinationRoom(ID).ToString("X3") + "]";
                        byte lockedDoorType = ReturnLockedDoorType(ID);
                        if (lockedDoorType == 0x01)
                        {
                            r += " {" + Lang.T("Is Locked Door") + " (0x" + ReturnLockedDoorIndex(ID).ToString("X2") + ")}";
                        }
                        else if (lockedDoorType == 0x02)
                        {
                            r += " {" + Lang.T("Is UnLocked Door") + " (0x" + ReturnLockedDoorIndex(ID).ToString("X2") + ")}";
                        }
                        break;
                    case SpecialType.T02_CutSceneEvents:
                        r += "0x" + Player7zHelp.TreeName02(ReturnUnknown_TM(ID), ReturnUnknown_HH(ID), ReturnUnknown_HK(ID), Lang.GetAttributeText(aLang.SpecialType02_CutSceneEvents));
                        break;
                    case SpecialType.T04_GroupedEnemyTrigger:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType04_GroupedEnemyTrigger) + " [" + ReturnUnknown_HK_Ushort(ID).ToString("X4") + "]";
                        break;
                    case SpecialType.T05_Message:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType05_Message) 
                            + " [" + ReturnUnknown_HK_Ushort(ID).ToString("X4") + "] [" +
                            ReturnMessageCutSceneID(ID).ToString("X4") + "] [" +
                            ReturnMessageID(ID).ToString("X4") + "]";
                        break;
                    case SpecialType.T08_TypeWriter:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType08_TypeWriter);
                        break;
                    case SpecialType.T0A_DamagesThePlayer:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType0A_DamagesThePlayer) +
                          "; " + Lang.T("Activation Type") + ": 0x" + ReturnActivationType(ID).ToString("X2") +
                          " " + Lang.T("Damage Type") + ": 0x" + ReturnDamageType(ID).ToString("X2") +
                          " " + Lang.T("Blocking Type") + ": 0x" +ReturnBlockingType(ID).ToString("X2") +
                          " " + Lang.T("Damage Amount") + ": " + ReturnDamageAmount(ID);
                        break;
                    case SpecialType.T0B_FalseCollision:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType0B_FalseCollision);
                        break;
                    case SpecialType.T0D_Unknown:
                        r += "0x" + Player7zHelp.TreeName0D(ReturnUnknown_TM(ID), Lang.GetAttributeText(aLang.SpecialType0D_Unknown));
                        break;
                    case SpecialType.T0E_Crouch:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType0E_Crouch);
                        break;
                    case SpecialType.T10_FixedLadderClimbUp:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType10_FixedLadderClimbUp) +
                            " (" + Lang.T("Step Count") + ": " + ReturnLadderStepCount(ID)
                            + ") " + Lang.T("Parameters") + ": [" + ReturnLadderParameter0(ID).ToString("X2") + "] [" +
                            ReturnLadderParameter1(ID).ToString("X2") + "] [" +
                            ReturnLadderParameter2(ID).ToString("X2") + "] [" +
                            ReturnLadderParameter3(ID).ToString("X2") + "]";
                        break;
                    case SpecialType.T11_ItemDependentEvents:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType11_ItemDependentEvents) + "; 0x";
                        ushort needitemNumber = ReturnNeededItemNumber(ID);
                        r += needitemNumber.ToString("X4") + ": ";
                        if (DataBase.ItemsIDs.ContainsKey(needitemNumber))
                        {
                            r += DataBase.ItemsIDs[needitemNumber].Name;
                        }
                        else
                        {
                            r += Lang.GetAttributeText(aLang.ListBoxUnknownItem);
                        }
                        break;
                    case SpecialType.T12_AshleyHideCommand:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType12_AshleyHideCommand) + " [" + ReturnUnknown_SP(ID).ToString("X2") + "]";
                        break;
                    case SpecialType.T13_LocalTeleportation:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType13_LocalTeleportation);
                        break;
                    case SpecialType.T14_UsedForElevators:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType14_UsedForElevators);
                        break;
                    case SpecialType.T15_AdaGrappleGun:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType15_AdaGrappleGun)
                             + "; " + Lang.T("Parameters") + ": [" + ReturnGrappleGunParameter0(ID).ToString("X2") + "] [" +
                            ReturnGrappleGunParameter1(ID).ToString("X2") + "] [" +
                            ReturnGrappleGunParameter2(ID).ToString("X2") + "] [" +
                            ReturnGrappleGunParameter3(ID).ToString("X2") + "]"; ;
                        break;
                    case SpecialType.T06_MulitTriggerZone:
                        r += "0x" + Lang.GetAttributeText(aLang.SpecialType06_MulitTriggerZone);
                        break;
                    case SpecialType.T07_Unused:
                        r += "0x07: " + Player7zHelp.TypeName(0x07, Lang.GetAttributeText(aLang.SpecialTypeUnspecifiedType));
                        break;
                    case SpecialType.T09_Unused:
                        r += "0x09: " + Player7zHelp.TreeName09(ReturnUnknown_TM(ID), Lang.GetAttributeText(aLang.SpecialTypeUnspecifiedType));
                        break;
                    case SpecialType.T0F_Unused:
                        r += "0x0F: " + (GetRe4Version == Re4Version.UHD ? Player7zHelp.TreeName0F(Lines[ID], Lang.GetAttributeText(aLang.SpecialTypeUnspecifiedType)) : Lang.GetAttributeText(aLang.SpecialTypeUnspecifiedType));
                        break;
                    case SpecialType.T0C_Unused:
                        r += "0x0C: " + (GetRe4Version == Re4Version.UHD ? Player7zHelp.TreeName0C(Lines[ID], Lang.GetAttributeText(aLang.SpecialTypeUnspecifiedType)) : Lang.GetAttributeText(aLang.SpecialTypeUnspecifiedType));
                        break;
                    case SpecialType.UnspecifiedType:
                    default:
                        r += "0x" + ReturnSpecialType(ID).ToString("X2") + ": " + Lang.GetAttributeText(aLang.SpecialTypeUnspecifiedType);
                        break;
                }

                if (GetRefInteractionType(ID) == RefInteractionType.Enemy)
                {
                    r += " - " + Lang.T("Associated Enemy ID") + ": 0x" + ReturnRefInteractionIndex(ID).ToString("X2");
                    int linkedRoom = LinkedRoom(Lines[ID]);
                    if (GetSpecialFileFormat == SpecialFileFormat.AEV && linkedRoom != 0) r += " (R" + linkedRoom.ToString("X3") + ")";
                }
                else if (GetRefInteractionType(ID) == RefInteractionType.EtcModel)
                {
                    r += " - " + Lang.T("Associated Ets ID") + ": 0x" + ReturnRefInteractionIndex(ID).ToString("X2");
                }
                else if (GetRefInteractionType(ID) == RefInteractionType.TakeIdFromESL)
                {
                    r += " - " + Lang.T("Take Id from ESL") + ": 0x" + ReturnRefInteractionIndex(ID).ToString("X2");
                }

                return r;
            }              
        }

        public Color GetNodeColor(ushort ID)
        {
            if (!Globals.RenderItemsITA && GetSpecialFileFormat == SpecialFileFormat.ITA)
            {
                return Globals.NodeColorHided;
            }
            else if (!Globals.RenderEventsAEV && GetSpecialFileFormat == SpecialFileFormat.AEV)
            {
                return Globals.NodeColorHided;
            }
            else if (!Globals.RenderSpecialTriggerZone && GetSpecialType(ID) != SpecialType.T03_Items)
            {
                return Globals.NodeColorHided;
            }
            return Globals.NodeColorEntry;
        }

        private ushort AddNewLineID()
        {
            ushort newID = IdForNewLine;
            if (IdForNewLine == ushort.MaxValue)
            {
                var Ushots = Utils.AllUshots();
                var Useds = Lines.Keys.ToList();
                Ushots.RemoveAll(x => Useds.Contains(x));
                newID = Ushots[0];
            }
            else
            {
                IdForNewLine++;
            }

            byte newFirstIndex = 0;
            if (FirtIndexList.Count > 0)
            {
                newFirstIndex = FirtIndexList.Max(o => o.Key);
            }
            if (newFirstIndex != byte.MaxValue)
            {
                newFirstIndex++;
            }

            ushort newSecundIndex = 0;
            if (SecundIndexList.Count > 0)
            {
                newSecundIndex = SecundIndexList.Max(o => o.Key);
            }
            if (newSecundIndex != ushort.MaxValue)
            {
                newSecundIndex++;
            }
            byte[] newSecundIndex_Bytes = BitConverter.GetBytes(newSecundIndex);

            byte[] content = null;
            if (GetRe4Version == Re4Version.Classic)
            {
                if (GetSpecialFileFormat == SpecialFileFormat.AEV)
                {
                    content = new byte[160];
                }
                else if (GetSpecialFileFormat == SpecialFileFormat.ITA)
                {
                    content = new byte[176];

                    content[0x35] = 0x03; // type, item

                    content[0x6C] = 0x3F;
                    content[0x6D] = 0x80;

                    content[0x7C] = 0x3F;
                    content[0x7D] = 0x80;

                    content[0x8A] = newSecundIndex_Bytes[0];
                    content[0x8B] = newSecundIndex_Bytes[1];
                    AddNewSecundIndexList(newID, newSecundIndex);

                    // AngleZ = 1.0f (ItemFixOffset(0x94) = 0xA0 for Classic). Without this, a
                    // new item's AngleZ stays 0 and GetItemRotation returns Identity by default
                    // (Globals.ItemDisableRotationIfZisNotGreaterThanZero = true), so rotation
                    // silently never applies until the user manually edits Z - even after they
                    // set X/Y via the gizmo or PropertyGrid.
                    content[0xA0] = 0x00;
                    content[0xA1] = 0x00;
                    content[0xA2] = 0x80;
                    content[0xA3] = 0x3F;
                }
            }
            else if (GetRe4Version == Re4Version.UHD)
            {
                content = new byte[156];

                if (GetSpecialFileFormat == SpecialFileFormat.ITA)
                {
                    content[0x35] = 0x03; // type, item

                    content[0x7E] = newSecundIndex_Bytes[0];
                    content[0x7F] = newSecundIndex_Bytes[1];
                    AddNewSecundIndexList(newID, newSecundIndex);

                    // AngleZ = 1.0f (0x94 directly for UHD - ItemFixOffset only adds the Classic
                    // offset). Same reasoning as the Classic branch above.
                    content[0x94] = 0x00;
                    content[0x95] = 0x00;
                    content[0x96] = 0x80;
                    content[0x97] = 0x3F;
                }
            }

            if (content != null)
            {
                content[0x04] = 0x01; // fixed 0x01
                content[0x05] = 0x01; // triggerZone Category

                // trigger Zone height2, float 1000
                content[0x0E] = 0x7A;
                content[0x0F] = 0x44;

                // trigger Zone more scale, float 750
                content[0x11] = 0x80;
                content[0x12] = 0x3B;
                content[0x13] = 0x44;

                //C47A0000 = -1000
                //447A0000 = +1000

                //TZC0.X  +
                content[0x15] = 0x80;
                content[0x16] = 0x3B;
                content[0x17] = 0x44;
                //TZC0.Z  +
                content[0x19] = 0x80;
                content[0x1A] = 0x3B;
                content[0x1B] = 0x44;

                //TZC1.X  +
                content[0x1D] = 0x80;
                content[0x1E] = 0x3B;
                content[0x1F] = 0xC4;
                //TZC1.Z  -
                content[0x21] = 0x80;
                content[0x22] = 0x3B;
                content[0x23] = 0x44;

                //TZC2.X  -
                content[0x25] = 0x80;
                content[0x26] = 0x3B;
                content[0x27] = 0xC4;
                //TZC2.Z  -
                content[0x29] = 0x80;
                content[0x2A] = 0x3B;
                content[0x2B] = 0xC4;

                //TZC3.X  -
                content[0x2D] = 0x80;
                content[0x2E] = 0x3B;
                content[0x2F] = 0x44;
                //TZC3.Z  +
                content[0x31] = 0x80;
                content[0x32] = 0x3B;
                content[0x33] = 0xC4;

                //U_KG
                content[0x34] = 0x03; // fixed 0x03
                
                
                content[0x36] = newFirstIndex; // index

                //U_KJ
                content[0x37] = 0x01;
                //U_LI
                content[0x38] = 0x02;
                //U_LO
                content[0x39] = 0x01;

                //U_NO
                content[0x44] = 0x02;

                //U_NU
                content[0x49] = 0x2D;
            }

            AddNewFirtIndexList(newID, newFirstIndex);
            Lines.Add(newID, content);
            return newID;
        }

        private void RemoveLineID(ushort ID)
        {
            DataBase.Extras.RefInteractionTypeListRemove(GetRefInteractionType(ID), ReturnRefInteractionIndex(ID), GetSpecialFileFormat, ID);
            RemoveFirtIndexList(ID, ReturnSpecialIndex(ID));
            if (GetSpecialType(ID) == SpecialType.T03_Items)
            {
                RemoveSecundIndexList(ID, ReturnSecundIndex(ID));
            }
            Lines.Remove(ID);
        }


        #endregion


        #region move metodos

        private Vector3 GetObjPostion_ToCamera(ushort ID)
        {
            Vector3 position = Vector3.Zero;
            if (GetSpecialType(ID) == SpecialType.T03_Items)
            {
                position = GetItemPosition(ID);
            }
            else
            {
                var TriggerZone = GetTriggerZone(ID);
                float Xmin = TriggerZone[0].X;
                float Zmin = TriggerZone[0].Y;
                float Xmax = TriggerZone[0].X;
                float Zmax = TriggerZone[0].Y;
                for (int i = 1; i <= 3; i++)
                {
                    if (TriggerZone[i].X < Xmin)
                    {
                        Xmin = TriggerZone[i].X;
                    }
                    if (TriggerZone[i].Y < Zmin)
                    {
                        Zmin = TriggerZone[i].Y;
                    }
                    if (TriggerZone[i].X > Xmax)
                    {
                        Xmax = TriggerZone[i].X;
                    }
                    if (TriggerZone[i].Y > Zmax)
                    {
                        Zmax = TriggerZone[i].Y;
                    }
                }

                position.X = Xmin + ((Xmax - Xmin) / 2);
                position.Z = Zmin + ((Zmax - Zmin) / 2);

                float Ymin = TriggerZone[4].X;
                float Ymax = TriggerZone[4].Y;
                if (TriggerZone[4].Y < Ymin)
                {
                    Ymin = TriggerZone[4].Y;
                    Ymax = TriggerZone[4].X;
                }
                position.Y = Ymin + ((Ymax - Ymin) / 2);
            }
            if (float.IsNaN(position.X) || float.IsInfinity(position.X)) { position.X = 0; }
            if (float.IsNaN(position.Y) || float.IsInfinity(position.Y)) { position.Y = 0; }
            if (float.IsNaN(position.Z) || float.IsInfinity(position.Z)) { position.Z = 0; }
            return position;
        }


        private float GetObjAngleY_ToCamera(ushort ID)
        {
            float AngleY = 0f;
            if (GetSpecialType(ID) == SpecialType.T03_Items)
            {
                AngleY = ReturnItemAngleY(ID);
                if (float.IsNaN(AngleY) || float.IsInfinity(AngleY)) { AngleY = 0; }
            }
            return AngleY;
        }


        private Vector3[] GetObjPostion_ToMove_General(ushort ID) 
        {
            Vector3[] pos = new Vector3[7];
            if (GetSpecialType(ID) == SpecialType.T03_Items)
            {
                pos[0] = new Vector3(ReturnObjPositionX(ID), ReturnObjPositionY(ID), ReturnObjPositionZ(ID));
            }
            else 
            {
                pos[0] = Vector3.Zero;
            }

            pos[5] = new Vector3(ReturnTriggerZoneCircleRadius(ID), ReturnTriggerZoneTrueY(ID), ReturnTriggerZoneMoreHeight(ID));

            SpecialZoneCategory category = GetSpecialZoneCategory(ID);

            if (category == SpecialZoneCategory.Category01)
            {
                pos[1] = new Vector3(ReturnTriggerZoneCorner0_X(ID), 0, ReturnTriggerZoneCorner0_Z(ID));
                pos[2] = new Vector3(ReturnTriggerZoneCorner1_X(ID), 0, ReturnTriggerZoneCorner1_Z(ID));
                pos[3] = new Vector3(ReturnTriggerZoneCorner2_X(ID), 0, ReturnTriggerZoneCorner2_Z(ID));
                pos[4] = new Vector3(ReturnTriggerZoneCorner3_X(ID), 0, ReturnTriggerZoneCorner3_Z(ID));
            }
            else if (category == SpecialZoneCategory.Category02)
            {
                pos[1] = new Vector3(ReturnTriggerZoneCorner0_X(ID), 0, ReturnTriggerZoneCorner0_Z(ID));
                pos[2] = pos[1];
                pos[3] = pos[1];
                pos[4] = pos[1];
            }
            else 
            {
                pos[1] = Vector3.Zero;
                pos[2] = Vector3.Zero;
                pos[3] = Vector3.Zero;
                pos[4] = Vector3.Zero;
            }

            // center
            float Xmin = pos[1].X;
            float Zmin = pos[1].Z;
            float Xmax = pos[1].X;
            float Zmax = pos[1].Z;
            for (int i = 2; i <= 4; i++)
            {
                if (pos[i].X < Xmin)
                {
                    Xmin = pos[i].X;
                }
                if (pos[i].Z < Zmin)
                {
                    Zmin = pos[i].Z;
                }
                if (pos[i].X > Xmax)
                {
                    Xmax = pos[i].X;
                }
                if (pos[i].Z > Zmax)
                {
                    Zmax = pos[i].Z;
                }
            }
            Vector3 center = Vector3.Zero;
            center.X = Xmin + ((Xmax - Xmin) / 2);
            center.Z = Zmin + ((Zmax - Zmin) / 2);
            pos[6] = center;

            Utils.ToMoveCheckLimits(ref pos);
            return pos;
        }


        private void SetObjPostion_ToMove_General(ushort ID, Vector3[] value) 
        {
            if (value != null && value.Length >= 6)
            {
                if (GetSpecialType(ID) == SpecialType.T03_Items)
                {
                    SetObjPositionX(ID, value[0].X);
                    SetObjPositionY(ID, value[0].Y);
                    SetObjPositionZ(ID, value[0].Z);
                }

                {
                    // the zone of an item too: whoever moves only the item gives the corners back unchanged
                    SpecialZoneCategory category = GetSpecialZoneCategory(ID);

                    if (category == SpecialZoneCategory.Category01 || category == SpecialZoneCategory.Category02)
                    {
                        SetTriggerZoneCircleRadius(ID, value[5].X);
                        SetTriggerZoneTrueY(ID, value[5].Y);
                        SetTriggerZoneMoreHeight(ID, value[5].Z);

                        SetTriggerZoneCorner0_X(ID, value[1].X);
                        SetTriggerZoneCorner0_Z(ID, value[1].Z);

                        if (category == SpecialZoneCategory.Category01)
                        {
                            SetTriggerZoneCorner1_X(ID, value[2].X);
                            SetTriggerZoneCorner1_Z(ID, value[2].Z);
                            SetTriggerZoneCorner2_X(ID, value[3].X);
                            SetTriggerZoneCorner2_Z(ID, value[3].Z);
                            SetTriggerZoneCorner3_X(ID, value[4].X);
                            SetTriggerZoneCorner3_Z(ID, value[4].Z);
                        }
                    }
                }

            }
        
        }

        /// <summary>
        /// AEV-specific scale: only trigger-zone entries (not T03_Items, which are points with no
        /// box) have anything to scale. Mirrors BaseTriggerZoneGroup.GetTriggerZoneScale_ToMove/
        /// SetTriggerZoneScale_ToMove (same Category01 rectangle / Category02 circle + MoreHeight
        /// model) since AEV keeps its own separate copy of the corner/category accessors instead
        /// of inheriting that base class - see the SpecialZoneCategory checks throughout this
        /// file's GetObjPostion_ToMove_General/SetObjPostion_ToMove_General above for the same
        /// pattern already in use for position.
        /// </summary>
        private Vector3[] GetObjScale_ToMove(ushort ID)
        {
            Vector3[] v = new Vector3[1];

            if (GetSpecialType(ID) == SpecialType.T03_Items)
            {
                v[0] = Vector3.Zero;
                return v;
            }

            SpecialZoneCategory category = GetSpecialZoneCategory(ID);

            if (category == SpecialZoneCategory.Category01)
            {
                float x0 = ReturnTriggerZoneCorner0_X(ID);
                float x1 = ReturnTriggerZoneCorner1_X(ID);
                float x2 = ReturnTriggerZoneCorner2_X(ID);
                float x3 = ReturnTriggerZoneCorner3_X(ID);
                float z0 = ReturnTriggerZoneCorner0_Z(ID);
                float z1 = ReturnTriggerZoneCorner1_Z(ID);
                float z2 = ReturnTriggerZoneCorner2_Z(ID);
                float z3 = ReturnTriggerZoneCorner3_Z(ID);

                float xMin = Math.Min(Math.Min(x0, x1), Math.Min(x2, x3));
                float xMax = Math.Max(Math.Max(x0, x1), Math.Max(x2, x3));
                float zMin = Math.Min(Math.Min(z0, z1), Math.Min(z2, z3));
                float zMax = Math.Max(Math.Max(z0, z1), Math.Max(z2, z3));

                v[0] = new Vector3(xMax - xMin, ReturnTriggerZoneMoreHeight(ID), zMax - zMin);
            }
            else if (category == SpecialZoneCategory.Category02)
            {
                float diameter = ReturnTriggerZoneCircleRadius(ID) * 2f;
                v[0] = new Vector3(diameter, ReturnTriggerZoneMoreHeight(ID), diameter);
            }
            else
            {
                v[0] = Vector3.Zero;
            }

            return v;
        }

        private void SetObjScale_ToMove(ushort ID, Vector3[] value)
        {
            if (value == null || value.Length < 1)
            {
                return;
            }

            if (GetSpecialType(ID) == SpecialType.T03_Items)
            {
                return;
            }

            SpecialZoneCategory category = GetSpecialZoneCategory(ID);
            Vector3 newSize = value[0];
            const float minSize = 0.01f;
            newSize.X = Math.Max(newSize.X, minSize);
            newSize.Y = Math.Max(newSize.Y, minSize);
            newSize.Z = Math.Max(newSize.Z, minSize);

            if (category == SpecialZoneCategory.Category01)
            {
                float x0 = ReturnTriggerZoneCorner0_X(ID);
                float x1 = ReturnTriggerZoneCorner1_X(ID);
                float x2 = ReturnTriggerZoneCorner2_X(ID);
                float x3 = ReturnTriggerZoneCorner3_X(ID);
                float z0 = ReturnTriggerZoneCorner0_Z(ID);
                float z1 = ReturnTriggerZoneCorner1_Z(ID);
                float z2 = ReturnTriggerZoneCorner2_Z(ID);
                float z3 = ReturnTriggerZoneCorner3_Z(ID);

                float xMin = Math.Min(Math.Min(x0, x1), Math.Min(x2, x3));
                float xMax = Math.Max(Math.Max(x0, x1), Math.Max(x2, x3));
                float zMin = Math.Min(Math.Min(z0, z1), Math.Min(z2, z3));
                float zMax = Math.Max(Math.Max(z0, z1), Math.Max(z2, z3));

                float centerX = xMin + ((xMax - xMin) / 2f);
                float centerZ = zMin + ((zMax - zMin) / 2f);
                float halfX = newSize.X / 2f;
                float halfZ = newSize.Z / 2f;

                SetTriggerZoneCorner0_X(ID, centerX - halfX);
                SetTriggerZoneCorner0_Z(ID, centerZ - halfZ);
                SetTriggerZoneCorner1_X(ID, centerX + halfX);
                SetTriggerZoneCorner1_Z(ID, centerZ - halfZ);
                SetTriggerZoneCorner2_X(ID, centerX + halfX);
                SetTriggerZoneCorner2_Z(ID, centerZ + halfZ);
                SetTriggerZoneCorner3_X(ID, centerX - halfX);
                SetTriggerZoneCorner3_Z(ID, centerZ + halfZ);

                SetTriggerZoneMoreHeight(ID, newSize.Y);
            }
            else if (category == SpecialZoneCategory.Category02)
            {
                float newRadius = ((newSize.X / 2f) + (newSize.Z / 2f)) / 2f;
                SetTriggerZoneCircleRadius(ID, newRadius);
                SetTriggerZoneMoreHeight(ID, newSize.Y);
            }
        }


        private Vector3[] GetObjRotationAngles_ToMove(ushort ID) 
        {
            Vector3[] v = new Vector3[1];
            if (GetSpecialType(ID) == SpecialType.T03_Items)
            {
                float AngleZ = 0;
                if (!(GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.AEV))
                {
                    AngleZ = ReturnItemAngleZ(ID);
                }
                v[0] = new Vector3(ReturnItemAngleX(ID), ReturnItemAngleY(ID), AngleZ);
            }
            else if (GetSpecialZoneCategory(ID) == SpecialZoneCategory.Category01)
            {
                // Category01 (rectangular trigger zone) has no stored angle field - its facing is
                // only ever implicit in the corner layout (same corners MoveZoneRotate spins).
                // Derive the current Y yaw from the pos[1]->pos[2] edge so the Gizmo's Rotate
                // ring reflects the box's real orientation instead of always reading zero.
                v[0] = new Vector3(0, GetZoneYawFromCorners(ID), 0);
            }
            else
            {
                // Category02 (circular zone) and anything else has no meaningful rotation.
                v[0] = Vector3.Zero;
            }
            Utils.ToMoveCheckLimits(ref v);
            return v;
        }

        private void SetObjRotationAngles_ToMove(ushort ID, Vector3[] value)
        {
            if (value != null && value.Length >= 1)
            {
                if (GetSpecialType(ID) == SpecialType.T03_Items)
                {
                    SetItemAngleX(ID, value[0].X);
                    SetItemAngleY(ID, value[0].Y);
                    if (!(GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.AEV))
                    {
                        SetItemAngleZ(ID, value[0].Z);
                    }
                }
                else if (GetSpecialZoneCategory(ID) == SpecialZoneCategory.Category01)
                {
                    // Only Y is honored - the zone has no real X/Z rotation (same restriction
                    // MoveZoneRotate already has, it only ever spins around Y).
                    float currentYaw = GetZoneYawFromCorners(ID);
                    float deltaYaw = value[0].Y - currentYaw;
                    if (deltaYaw != 0)
                    {
                        RotateZoneCornersAroundCenter(ID, deltaYaw);
                    }
                }
            }
        }

        /// <summary>
        /// Current Y yaw (radians) of a Category01 zone box, derived from the pos[1]->pos[2] edge
        /// of GetObjPostion_ToMove_General - same corner pair MoveZoneRotate keeps adjacent while
        /// rotating. Mirrors the convention the rest of the rotation pipeline uses elsewhere in
        /// this project (atan2 of X,Z). Returns 0 for anything without that edge.
        /// </summary>
        private float GetZoneYawFromCorners(ushort ID)
        {
            Vector3 p1 = new Vector3(ReturnTriggerZoneCorner0_X(ID), 0, ReturnTriggerZoneCorner0_Z(ID));
            Vector3 p2 = new Vector3(ReturnTriggerZoneCorner1_X(ID), 0, ReturnTriggerZoneCorner1_Z(ID));
            Vector3 edge = p2 - p1;
            if (edge.X == 0 && edge.Z == 0)
            {
                return 0f;
            }
            return (float)Math.Atan2(edge.X, edge.Z);
        }

        /// <summary>
        /// Rotates a Category01 zone's four corners around its own center by deltaYaw (radians),
        /// same Matrix4.CreateRotationY-around-center math as MoveObj.MoveZoneRotate, but driven
        /// by an absolute Y-angle delta (Gizmo rotate) instead of raw mouse-X delta (the legacy
        /// moveObjHorizontal2 drag). Writes back through SetObjPostion_ToMove_General so both
        /// paths end up touching the exact same corner fields.
        /// </summary>
        private void RotateZoneCornersAroundCenter(ushort ID, float deltaYaw)
        {
            Vector3[] pos = GetObjPostion_ToMove_General(ID);
            if (pos == null || pos.Length < 7)
            {
                return;
            }

            Matrix4 rotation = Matrix4.CreateRotationY(deltaYaw);
            Vector3 center = pos[6];

            Vector3[] newPos = (Vector3[])pos.Clone();
            newPos[1] = (new Vector4(pos[1] - center, 1) * rotation).Xyz + center;
            newPos[2] = (new Vector4(pos[2] - center, 1) * rotation).Xyz + center;
            newPos[3] = (new Vector4(pos[3] - center, 1) * rotation).Xyz + center;
            newPos[4] = (new Vector4(pos[4] - center, 1) * rotation).Xyz + center;

            SetObjPostion_ToMove_General(ID, newPos);
        }

        #endregion


        #region metodos das propriedades // geral

        private Re4Version ReturnRe4Version()
        {
            return GetRe4Version;
        }

        private SpecialFileFormat GetSpecialFileFormatMethod()
        {
            return GetSpecialFileFormat;
        }

        private byte ReturnByteFromPosition(ushort ID, byte FromPostion)
        {
            return Lines[ID][FromPostion];
        }

        private void SetByteFromPosition(ushort ID, byte FromPostion, byte value)
        {
            Lines[ID][FromPostion] = value;
        }

        private byte[] ReturnLine(ushort ID)
        {
            return (byte[])Lines[ID].Clone();
        }

        private void SetLine(ushort ID, byte[] value)
        {
            byte oldType = ReturnSpecialType(ID);
            byte OldIndex = ReturnSpecialIndex(ID);
            ushort oldsecondIndex = ReturnSecundIndex(ID);

            RefInteractionType oldRefInteractionType = GetRefInteractionType(ID);
            ushort oldRefInteractionIndex = ReturnRefInteractionIndex(ID);

            //
            Lines[ID] = value;
            //

            if (oldType == 0x03)
            {
                RemoveSecundIndexList(ID, oldsecondIndex);
            }
            if (ReturnSpecialType(ID) == 0x03)
            {
                AddNewSecundIndexList(ID, ReturnSecundIndex(ID));
            }

            UpdateFirtIndexList(ID, OldIndex, ReturnSpecialIndex(ID));

            //
            DataBase.Extras.RefInteractionTypeListRemove(oldRefInteractionType, oldRefInteractionIndex, GetSpecialFileFormat, ID);
            DataBase.Extras.RefInteractionTypeListAdd(GetRefInteractionType(ID), ReturnRefInteractionIndex(ID), GetSpecialFileFormat, ID);

        }

        private SpecialType GetSpecialType(ushort ID)
        {
            byte Type = Lines[ID][0x35];
            if (Type < 0x16)
            {
                return (SpecialType)Type;
            }
            return SpecialType.UnspecifiedType;
        }

        private byte ReturnSpecialType(ushort ID)
        {
            return Lines[ID][0x35];
        }

        private void SetSpecialType(ushort ID, byte value)
        {
            byte oldType = Lines[ID][0x35];
            Lines[ID][0x35] = value;
            if (oldType != value && GetRe4Version == Re4Version.UHD && GetSpecialFileFormat == SpecialFileFormat.AEV)
                Player7zHelp.SetNewAevDefaults(Lines[ID], value);

            if (oldType == 0x03)
            {
                RemoveSecundIndexList(ID, ReturnSecundIndex(ID));
            }
            if (value == 0x03)
            {
                AddNewSecundIndexList(ID, ReturnSecundIndex(ID));
            }
        }

        private byte ReturnSpecialIndex(ushort ID)
        {
            return Lines[ID][0x36];
        }

        private void SetSpecialIndex(ushort ID, byte value)
        {
            byte OldIndex = ReturnSpecialIndex(ID);
            Lines[ID][0x36] = value;
            UpdateFirtIndexList(ID, OldIndex, value);
        }



        #endregion


        #region metodos das propriedades // parte 1 geral

        private byte[] ReturnUnknown_GG(ushort ID)
        {
            byte[] b = new byte[4];
            b[0] = Lines[ID][0x00];
            b[1] = Lines[ID][0x01];
            b[2] = Lines[ID][0x02];
            b[3] = Lines[ID][0x03];
            return b;
        }

        private void SetUnknown_GG(ushort ID, byte[] value)
        {
            Lines[ID][0x00] = value[0];
            Lines[ID][0x01] = value[1];
            Lines[ID][0x02] = value[2];
            Lines[ID][0x03] = value[3];
        }

        private byte ReturnUnknown_GH(ushort ID)
        {
            return Lines[ID][0x04];
        }

        private void SetUnknown_GH(ushort ID, byte value)
        {
            Lines[ID][0x04] = value;
        }

        private byte ReturnCategory(ushort ID)
        {
            return Lines[ID][0x05];
        }

        private SpecialZoneCategory GetSpecialZoneCategory(ushort ID) 
        {
            byte Category = Lines[ID][0x05];
            if (Category < 3)
            {
                return (SpecialZoneCategory)Category;
            }
            return SpecialZoneCategory.AnotherValue;
        }


        private void SetCategory(ushort ID, byte value)
        {
            Lines[ID][0x05] = value;
        }


        private byte[] ReturnUnknown_GK(ushort ID)
        {
            byte[] b = new byte[2];
            b[0] = Lines[ID][0x06];
            b[1] = Lines[ID][0x07];
            return b;
        }

        private void SetUnknown_GK(ushort ID, byte[] value)
        {
            Lines[ID][0x06] = value[0];
            Lines[ID][0x07] = value[1];
        }


        #endregion


        #region TriggerZone
        //TriggerZone Return uint
        private uint ReturnTriggerZoneTrueY_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], 0x08);
        }

        private uint ReturnTriggerZoneMoreHeight_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], 0x0C);
        }

        private uint ReturnTriggerZoneCircleRadius_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], 0x10);
        }

        private uint ReturnTriggerZoneCorner0_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], 0x14);
        }

        private uint ReturnTriggerZoneCorner0_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], 0x18);
        }

        private uint ReturnTriggerZoneCorner1_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], 0x1C);
        }

        private uint ReturnTriggerZoneCorner1_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], 0x20);
        }

        private uint ReturnTriggerZoneCorner2_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], 0x24);
        }

        private uint ReturnTriggerZoneCorner2_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], 0x28);
        }

        private uint ReturnTriggerZoneCorner3_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], 0x2C);
        }

        private uint ReturnTriggerZoneCorner3_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], 0x30);
        }

        //TriggerZone Set uint
        private void SetTriggerZoneTrueY_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x08] = b[0];
            Lines[ID][0x09] = b[1];
            Lines[ID][0x0A] = b[2];
            Lines[ID][0x0B] = b[3];
        }

        private void SetTriggerZoneMoreHeight_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x0C] = b[0];
            Lines[ID][0x0D] = b[1];
            Lines[ID][0x0E] = b[2];
            Lines[ID][0x0F] = b[3];
        }

        private void SetTriggerZoneCircleRadius_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x10] = b[0];
            Lines[ID][0x11] = b[1];
            Lines[ID][0x12] = b[2];
            Lines[ID][0x13] = b[3];
        }

        private void SetTriggerZoneCorner0_X_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x14] = b[0];
            Lines[ID][0x15] = b[1];
            Lines[ID][0x16] = b[2];
            Lines[ID][0x17] = b[3];
        }

        private void SetTriggerZoneCorner0_Z_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x18] = b[0];
            Lines[ID][0x19] = b[1];
            Lines[ID][0x1A] = b[2];
            Lines[ID][0x1B] = b[3];
        }

        private void SetTriggerZoneCorner1_X_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x1C] = b[0];
            Lines[ID][0x1D] = b[1];
            Lines[ID][0x1E] = b[2];
            Lines[ID][0x1F] = b[3];
        }

        private void SetTriggerZoneCorner1_Z_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x20] = b[0];
            Lines[ID][0x21] = b[1];
            Lines[ID][0x22] = b[2];
            Lines[ID][0x23] = b[3];
        }

        private void SetTriggerZoneCorner2_X_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x24] = b[0];
            Lines[ID][0x25] = b[1];
            Lines[ID][0x26] = b[2];
            Lines[ID][0x27] = b[3];
        }

        private void SetTriggerZoneCorner2_Z_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x28] = b[0];
            Lines[ID][0x29] = b[1];
            Lines[ID][0x2A] = b[2];
            Lines[ID][0x2B] = b[3];
        }

        private void SetTriggerZoneCorner3_X_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x2C] = b[0];
            Lines[ID][0x2D] = b[1];
            Lines[ID][0x2E] = b[2];
            Lines[ID][0x2F] = b[3];
        }

        private void SetTriggerZoneCorner3_Z_Hex(ushort ID, uint value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x30] = b[0];
            Lines[ID][0x31] = b[1];
            Lines[ID][0x32] = b[2];
            Lines[ID][0x33] = b[3];
        }

        //TriggerZone Return float
        private float ReturnTriggerZoneTrueY(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], 0x08);
        }

        private float ReturnTriggerZoneMoreHeight(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], 0x0C);
        }

        private float ReturnTriggerZoneCircleRadius(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], 0x10);
        }

        private float ReturnTriggerZoneCorner0_X(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], 0x14);
        }

        private float ReturnTriggerZoneCorner0_Z(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], 0x18);
        }

        private float ReturnTriggerZoneCorner1_X(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], 0x1C);
        }

        private float ReturnTriggerZoneCorner1_Z(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], 0x20);
        }

        private float ReturnTriggerZoneCorner2_X(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], 0x24);
        }

        private float ReturnTriggerZoneCorner2_Z(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], 0x28);
        }

        private float ReturnTriggerZoneCorner3_X(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], 0x2C);
        }

        private float ReturnTriggerZoneCorner3_Z(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], 0x30);
        }

        //TriggerZone Set float
        private void SetTriggerZoneTrueY(ushort ID, float value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x08] = b[0];
            Lines[ID][0x09] = b[1];
            Lines[ID][0x0A] = b[2];
            Lines[ID][0x0B] = b[3];
        }

        private void SetTriggerZoneMoreHeight(ushort ID, float value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x0C] = b[0];
            Lines[ID][0x0D] = b[1];
            Lines[ID][0x0E] = b[2];
            Lines[ID][0x0F] = b[3];
        }

        private void SetTriggerZoneCircleRadius(ushort ID, float value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x10] = b[0];
            Lines[ID][0x11] = b[1];
            Lines[ID][0x12] = b[2];
            Lines[ID][0x13] = b[3];
        }

        private void SetTriggerZoneCorner0_X(ushort ID, float value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x14] = b[0];
            Lines[ID][0x15] = b[1];
            Lines[ID][0x16] = b[2];
            Lines[ID][0x17] = b[3];
        }

        private void SetTriggerZoneCorner0_Z(ushort ID, float value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x18] = b[0];
            Lines[ID][0x19] = b[1];
            Lines[ID][0x1A] = b[2];
            Lines[ID][0x1B] = b[3];
        }

        private void SetTriggerZoneCorner1_X(ushort ID, float value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x1C] = b[0];
            Lines[ID][0x1D] = b[1];
            Lines[ID][0x1E] = b[2];
            Lines[ID][0x1F] = b[3];
        }

        private void SetTriggerZoneCorner1_Z(ushort ID, float value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x20] = b[0];
            Lines[ID][0x21] = b[1];
            Lines[ID][0x22] = b[2];
            Lines[ID][0x23] = b[3];
        }

        private void SetTriggerZoneCorner2_X(ushort ID, float value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x24] = b[0];
            Lines[ID][0x25] = b[1];
            Lines[ID][0x26] = b[2];
            Lines[ID][0x27] = b[3];
        }

        private void SetTriggerZoneCorner2_Z(ushort ID, float value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x28] = b[0];
            Lines[ID][0x29] = b[1];
            Lines[ID][0x2A] = b[2];
            Lines[ID][0x2B] = b[3];
        }

        private void SetTriggerZoneCorner3_X(ushort ID, float value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x2C] = b[0];
            Lines[ID][0x2D] = b[1];
            Lines[ID][0x2E] = b[2];
            Lines[ID][0x2F] = b[3];
        }

        private void SetTriggerZoneCorner3_Z(ushort ID, float value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][0x30] = b[0];
            Lines[ID][0x31] = b[1];
            Lines[ID][0x32] = b[2];
            Lines[ID][0x33] = b[3];
        }


        #endregion


        #region Geral depois de triggerZone

        // depois de triggerZone

        private byte ReturnUnknown_KG(ushort ID)
        {
            return Lines[ID][0x34];
        }

        private void SetUnknown_KG(ushort ID, byte value)
        {
            Lines[ID][0x34] = value;
        }


        private byte ReturnUnknown_KJ(ushort ID)
        {
            return Lines[ID][0x37];
        }

        private void SetUnknown_KJ(ushort ID, byte value)
        {
            Lines[ID][0x37] = value;
        }

        private byte ReturnUnknown_LI(ushort ID)
        {
            return Lines[ID][0x38];
        }

        private bool IsSfdEvent(ushort id) =>
            GetRe4Version == Re4Version.UHD && GetSpecialFileFormat == SpecialFileFormat.AEV &&
            Lines[id][0x35] == 0x02 && Player7zHelp.IsSfd(ReturnUnknown_TM(id));

        private void SetUnknown_LI(ushort ID, byte value)
        {
            if (IsSfdEvent(ID)) Player7zHelp.SetSfdTrigger(Lines[ID], value);
            else Lines[ID][0x38] = value;
        }

        private byte ReturnUnknown_LO(ushort ID)
        {
            return Lines[ID][0x39];
        }

        private void SetUnknown_LO(ushort ID, byte value)
        {
            Lines[ID][0x39] = value;
        }

        private byte ReturnUnknown_LU(ushort ID)
        {
            return Lines[ID][0x3A];
        }

        private void SetUnknown_LU(ushort ID, byte value)
        {
            Lines[ID][0x3A] = value;
        }

        private byte ReturnUnknown_LH(ushort ID)
        {
            return Lines[ID][0x3B];
        }

        private void SetUnknown_LH(ushort ID, byte value)
        {
            Lines[ID][0x3B] = value;
        }

        private byte[] ReturnUnknown_MI(ushort ID)
        {
            byte[] b = new byte[2];
            b[0] = Lines[ID][0x3C];
            b[1] = Lines[ID][0x3D];
            return b;
        }

        private void SetUnknown_MI(ushort ID, byte[] value)
        {
            Lines[ID][0x3C] = value[0];
            Lines[ID][0x3D] = value[1];
        }


        private byte[] ReturnUnknown_MO(ushort ID)
        {
            byte[] b = new byte[2];
            b[0] = Lines[ID][0x3E];
            b[1] = Lines[ID][0x3F];
            return b;
        }

        private void SetUnknown_MO(ushort ID, byte[] value)
        {
            Lines[ID][0x3E] = value[0];
            Lines[ID][0x3F] = value[1];
        }

        private byte[] ReturnUnknown_MU(ushort ID)
        {
            byte[] b = new byte[2];
            b[0] = Lines[ID][0x40];
            b[1] = Lines[ID][0x41];
            return b;
        }

        private void SetUnknown_MU(ushort ID, byte[] value)
        {
            Lines[ID][0x40] = value[0];
            Lines[ID][0x41] = value[1];
        }

        private byte[] ReturnUnknown_NI(ushort ID)
        {
            byte[] b = new byte[2];
            b[0] = Lines[ID][0x42];
            b[1] = Lines[ID][0x43];
            return b;
        }

        private void SetUnknown_NI(ushort ID, byte[] value)
        {
            Lines[ID][0x42] = value[0];
            Lines[ID][0x43] = value[1];
        }

        private byte ReturnUnknown_NO(ushort ID)
        {
            return Lines[ID][0x44];
        }

        private void SetUnknown_NO(ushort ID, byte value)
        {
            Lines[ID][0x44] = value;
        }

        private byte ReturnUnknown_NS(ushort ID)
        {
            return Lines[ID][0x45];
        }

        private void SetUnknown_NS(ushort ID, byte value)
        {
            Lines[ID][0x45] = value;
        }

        private byte ReturnRefInteractionType(ushort ID)
        {
            return Lines[ID][0x46];
        }

        private RefInteractionType GetRefInteractionType(ushort ID) 
        {
            byte refInteractionType = Lines[ID][0x46];
            if (refInteractionType <= (byte)RefInteractionType.TakeIdFromESL)
            {
                return (RefInteractionType)refInteractionType;
            }
            return RefInteractionType.AnotherValue;
        }

        private void SetRefInteractionType(ushort ID, byte value)
        {
            RefInteractionType oldvalue = GetRefInteractionType(ID);
            Lines[ID][0x46] = value;
            RefInteractionType newvalue = GetRefInteractionType(ID);
            DataBase.Extras.UpdateRefInteractionTypeList(GetSpecialFileFormat, ID, oldvalue, newvalue, ReturnRefInteractionIndex(ID));
        }

        private byte ReturnRefInteractionIndex(ushort ID)
        {
            return Lines[ID][0x47];
        }

        private void SetRefInteractionIndex(ushort ID, byte value)
        {
            RefInteractionType refInteractionType = GetRefInteractionType(ID);
            ushort oldRefInteractionIndex = ReturnRefInteractionIndex(ID);
            Lines[ID][0x47] = value;
            DataBase.Extras.UpdateRefInteractionTypeList(GetSpecialFileFormat, ID, refInteractionType, oldRefInteractionIndex, value);
        }


        private byte ReturnUnknown_NT(ushort ID)
        {
            return Lines[ID][0x48];
        }

        private void SetUnknown_NT(ushort ID, byte value)
        {
            Lines[ID][0x48] = value;
        }


        private byte ReturnUnknown_NU(ushort ID)
        {
            return Lines[ID][0x49];
        }

        private void SetUnknown_NU(ushort ID, byte value)
        {
            Lines[ID][0x49] = value;
        }


        private byte ReturnPromptMessage(ushort ID)
        {
            return Lines[ID][0x4A];
        }

        private void SetPromptMessage(ushort ID, byte value)
        {
            Lines[ID][0x4A] = value;
        }


        private byte ReturnUnknown_PI(ushort ID)
        {
            return Lines[ID][0x4B];
        }

        private void SetUnknown_PI(ushort ID, byte value)
        {
            Lines[ID][0x4B] = value;
        }


        /// <summary>
        /// Same byte packing as Snake_EnemyId_Hex / Snake_EnemyId in SpecialProperty.cs
        /// (Unknown_PO bytes 0-1, big-endian). Used by the render side to fetch the
        /// enemy model ID the "Change Snake Model" option should draw instead of the
        /// snake item's own model.
        /// </summary>
        private ushort GetSnakeEnemyModelIDToRender(ushort ID)
        {
            byte[] po = ReturnUnknown_PO(ID);
            return (ushort)((po[0] << 8) | po[1]);
        }

        /// <summary>Unknown QG is a percentage like Scale of the ESL, used only with Item Aura XXFE; 0 = 100%.</summary>
        private Vector3 GetSnakeEnemyScale(ushort ID)
        {
            if (!Globals.ShowScaleEnemy || GetSpecialFileFormat != SpecialFileFormat.ITA || (ReturnItemAuraType(ID) & 0xFF) != 0xFE) { return Vector3.One; }
            byte[] size = ReturnUnknown_QG(ID);
            int percent = size[0] | size[1] << 8;
            return new Vector3(percent == 0 ? 1f : percent / 100f);
        }

        /// <summary>
        /// The room whose enemy an AEV waits for, 0 = its own ("Link room to room": Unknown TG 00 00 13 01 = R113).
        /// The types that Player7z extended keep other data there.
        /// </summary>
        internal static int LinkedRoom(byte[] line)
        {
            if (line.Length != 156 || line[0x46] != 1) return 0;
            byte type = line[0x35];
            if (type == 0x03 || type == 0x07 || type == 0x09 || type == 0x0C || type == 0x0D || type == 0x0F || line[0x78] != 0 || line[0x79] != 0) return 0;
            int room = BitConverter.ToUInt16(line, 0x7A);
            return room >= 0x100 && room <= 0x7FF ? room : 0;
        }

        /// <summary>
        /// Same X/Y/Z angle fields GetItemRotation reads (ReturnItemAngleX/Y/Z), but always
        /// applies all three axes with no identity guard - matching FileEnemyEslGroup.GetRotation
        /// (ESL enemies always rotate unconditionally). Used only by "Change Snake Model" so the
        /// swapped-in enemy model actually rotates with the snake's placed angle.
        /// </summary>
        private Matrix4 GetSnakeEnemyRotationToRender(ushort ID)
        {
            float AngleX = ReturnItemAngleX(ID);
            float AngleY = ReturnItemAngleY(ID);
            float AngleZ = 0;

            if (!(GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.AEV))
            {
                AngleZ = ReturnItemAngleZ(ID);
            }

            // Snake enemy rotation only uses X and Y (not Z - Z is just the "does it rotate at
            // all" gate here, same as the original item behavior: freeze at Identity whenever
            // Z == 0, but unlike GetItemRotation it does NOT also require X and Y to be nonzero.
            if (AngleZ == 0)
            {
                return Matrix4.Identity;
            }

            return Matrix4.CreateRotationX(AngleX) * Matrix4.CreateRotationY(AngleY);
        }

        private byte[] ReturnUnknown_PO(ushort ID)
        {
            byte[] b = new byte[4];
            b[0] = Lines[ID][0x4C];
            b[1] = Lines[ID][0x4D];
            b[2] = Lines[ID][0x4E];
            b[3] = Lines[ID][0x4F];
            return b;
        }

        private void SetUnknown_PO(ushort ID, byte[] value)
        {
            Lines[ID][0x4C] = value[0];
            Lines[ID][0x4D] = value[1];
            Lines[ID][0x4E] = value[2];
            Lines[ID][0x4F] = value[3];
        }

        private byte[] ReturnUnknown_PU(ushort ID)
        {
            byte[] b = new byte[2];
            b[0] = Lines[ID][0x50];
            b[1] = Lines[ID][0x51];
            return b;
        }

        private void SetUnknown_PU(ushort ID, byte[] value)
        {
            Lines[ID][0x50] = value[0];
            Lines[ID][0x51] = value[1];
        }

        private byte ReturnUnknown_PK(ushort ID)
        {
            return Lines[ID][0x52];
        }

        private void SetUnknown_PK(ushort ID, byte value)
        {
            Lines[ID][0x52] = value;
        }

        private byte ReturnMessageColor(ushort ID)
        {
            return Lines[ID][0x53];
        }

        private void SetMessageColor(ushort ID, byte value)
        {
            Lines[ID][0x53] = value;
        }


        private byte[] ReturnUnknown_QI(ushort ID)
        {
            byte[] b = new byte[4];
            b[0] = Lines[ID][0x54];
            b[1] = Lines[ID][0x55];
            b[2] = Lines[ID][0x56];
            b[3] = Lines[ID][0x57];
            return b;
        }

        private void SetUnknown_QI(ushort ID, byte[] value)
        {
            Lines[ID][0x54] = value[0];
            Lines[ID][0x55] = value[1];
            Lines[ID][0x56] = value[2];
            Lines[ID][0x57] = value[3];
        }

        private byte[] ReturnUnknown_QO(ushort ID)
        {
            byte[] b = new byte[4];
            b[0] = Lines[ID][0x58];
            b[1] = Lines[ID][0x59];
            b[2] = Lines[ID][0x5A];
            b[3] = Lines[ID][0x5B];
            return b;
        }

        private void SetUnknown_QO(ushort ID, byte[] value)
        {
            Lines[ID][0x58] = value[0];
            Lines[ID][0x59] = value[1];
            Lines[ID][0x5A] = value[2];
            Lines[ID][0x5B] = value[3];
        }

        // Somente para o Classic
        private byte[] ReturnUnknown_QU(ushort ID)
        {
            if (GetRe4Version == Re4Version.Classic)
            {
                byte[] b = new byte[4];
                b[0] = Lines[ID][0x5C];
                b[1] = Lines[ID][0x5D];
                b[2] = Lines[ID][0x5E];
                b[3] = Lines[ID][0x5F];
                return b;
            }
            return new byte[4];
        }

        // Somente para o Classic
        private void SetUnknown_QU(ushort ID, byte[] value)
        {
            if (GetRe4Version == Re4Version.Classic)
            {
                Lines[ID][0x5C] = value[0];
                Lines[ID][0x5D] = value[1];
                Lines[ID][0x5E] = value[2];
                Lines[ID][0x5F] = value[3];
            }
        }


        #endregion


        // special type 0x03 e classic ITA Propertys
        #region Itens Type 0x3 // Floats

        private uint ReturnObjPositionX_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], FixOffset(0x5C));
        }

        private uint ReturnObjPositionY_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], FixOffset(0x60));
        }

        private uint ReturnObjPositionZ_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], FixOffset(0x64));
        }

        private uint ReturnUnknown_RI_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], FixOffset(0x6C));
        }

        private uint ReturnUnknown_RI_Y_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], FixOffset(0x70));
        }

        private uint ReturnUnknown_RI_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], FixOffset(0x74));
        }

        private uint ReturnItemTriggerRadius_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], ItemFixOffset(0x88));
        }

        private uint ReturnItemAngleX_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], ItemFixOffset(0x8C));
        }

        private uint ReturnItemAngleY_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], ItemFixOffset(0x90));
        }

        private uint ReturnItemAngleZ_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], ItemFixOffset(0x94));
        }

        private void SetObjPositionX_Hex(ushort ID, uint value)
        {
            int offset = FixOffset(0x5C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetObjPositionY_Hex(ushort ID, uint value)
        {
            int offset = FixOffset(0x60);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetObjPositionZ_Hex(ushort ID, uint value)
        {
            int offset = FixOffset(0x64);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetUnknown_RI_X_Hex(ushort ID, uint value)
        {
            int offset = FixOffset(0x6C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetUnknown_RI_Y_Hex(ushort ID, uint value)
        {
            int offset = FixOffset(0x70);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetUnknown_RI_Z_Hex(ushort ID, uint value)
        {
            int offset = FixOffset(0x74);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetItemTriggerRadius_Hex(ushort ID, uint value)
        {
            int offset = ItemFixOffset(0x88);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetItemAngleX_Hex(ushort ID, uint value)
        {
            int offset = ItemFixOffset(0x8C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetItemAngleY_Hex(ushort ID, uint value)
        {
            int offset = ItemFixOffset(0x90);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetItemAngleZ_Hex(ushort ID, uint value)
        {
            int offset = ItemFixOffset(0x94);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        //float

        private float ReturnObjPositionX(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], FixOffset(0x5C));
        }

        private float ReturnObjPositionY(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], FixOffset(0x60));
        }

        private float ReturnObjPositionZ(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], FixOffset(0x64));
        }


        private float ReturnUnknown_RI_X(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], FixOffset(0x6C));
        }

        private float ReturnUnknown_RI_Y(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], FixOffset(0x70));
        }

        private float ReturnUnknown_RI_Z(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], FixOffset(0x74));
        }

        private float ReturnItemTriggerRadius(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], ItemFixOffset(0x88));
        }

        private float ReturnItemAngleX(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], ItemFixOffset(0x8C));
        }

        private float ReturnItemAngleY(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], ItemFixOffset(0x90));
        }

        private float ReturnItemAngleZ(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], ItemFixOffset(0x94));
        }

        private void SetObjPositionX(ushort ID, float value)
        {
            int offset = FixOffset(0x5C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetObjPositionY(ushort ID, float value)
        {
            int offset = FixOffset(0x60);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetObjPositionZ(ushort ID, float value)
        {
            int offset = FixOffset(0x64);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetUnknown_RI_X(ushort ID, float value)
        {
            int offset = FixOffset(0x6C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetUnknown_RI_Y(ushort ID, float value)
        {
            int offset = FixOffset(0x70);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetUnknown_RI_Z(ushort ID, float value)
        {
            int offset = FixOffset(0x74);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetItemTriggerRadius(ushort ID, float value)
        {
            int offset = ItemFixOffset(0x88);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetItemAngleX(ushort ID, float value)
        {
            int offset = ItemFixOffset(0x8C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetItemAngleY(ushort ID, float value)
        {
            int offset = ItemFixOffset(0x90);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetItemAngleZ(ushort ID, float value)
        {
            int offset = ItemFixOffset(0x94);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        #endregion


        #region itens Type 0x3 outros

        private byte[] ReturnObjPointW(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = ItemFixOffset(0x68);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }

        private void SetObjPointW(ushort ID, byte[] value)
        {
            int offset = ItemFixOffset(0x68);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }


        private byte[] ReturnUnknown_RI_W(ushort ID) // Somente para o Classic
        {
            if (GetRe4Version == Re4Version.Classic)
            {
                byte[] b = new byte[4];
                b[0] = Lines[ID][0x7C];
                b[1] = Lines[ID][0x7D];
                b[2] = Lines[ID][0x7E];
                b[3] = Lines[ID][0x7F];
                return b;
            }
            return new byte[4];
        }

        private void SetUnknown_RI_W(ushort ID, byte[] value) // Somente para o Classic
        {
            if (GetRe4Version == Re4Version.Classic)
            {
                Lines[ID][0x7C] = value[0];
                Lines[ID][0x7D] = value[1];
                Lines[ID][0x7E] = value[2];
                Lines[ID][0x7F] = value[3];
            }
        }

        private byte[] ReturnUnknown_RO(ushort ID) // Somente para o Classic
        {
            if (GetRe4Version == Re4Version.Classic)
            {
                byte[] b = new byte[4];
                b[0] = Lines[ID][0x80];
                b[1] = Lines[ID][0x81];
                b[2] = Lines[ID][0x82];
                b[3] = Lines[ID][0x83];
                return b;
            }
            return new byte[4];
        }

        private void SetUnknown_RO(ushort ID, byte[] value) // Somente para o Classic
        {
            if (GetRe4Version == Re4Version.Classic)
            {
                Lines[ID][0x80] = value[0];
                Lines[ID][0x81] = value[1];
                Lines[ID][0x82] = value[2];
                Lines[ID][0x83] = value[3];
            }
        }

        private ushort ReturnItemNumber(ushort ID)
        {
            return BitConverter.ToUInt16(Lines[ID], ItemFixOffset(0x78));
        }

        private void SetItemNumber(ushort ID, ushort value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][ItemFixOffset(0x78)] = b[0];
            Lines[ID][ItemFixOffset(0x79)] = b[1];
        }

        private byte[] ReturnUnknown_RU(ushort ID)
        {
            byte[] b = new byte[2];
            b[0] = Lines[ID][ItemFixOffset(0x7A)];
            b[1] = Lines[ID][ItemFixOffset(0x7B)];
            return b;
        }

        private void SetUnknown_RU(ushort ID, byte[] value)
        {
            Lines[ID][ItemFixOffset(0x7A)] = value[0];
            Lines[ID][ItemFixOffset(0x7B)] = value[1];
        }

        private ushort ReturnItemAmount(ushort ID)
        {
            return BitConverter.ToUInt16(Lines[ID], ItemFixOffset(0x7C));
        }

        /// <summary>ITA Weapon Presets (Player7z): there 8192 and more means an empty weapon, so the limit does not apply.</summary>
        private bool HasWeaponPreset(ushort ID)
        {
            return SldPreview.SaveAllExclusionUnlocked && GetSpecialFileFormat == SpecialFileFormat.ITA && GetRe4Version == Re4Version.UHD
                && Player7zHelp.WeaponLevels.ContainsKey(ReturnItemNumber(ID)) && ReturnItemAngleW(ID).Any(level => level != 0);
        }

        private void SetItemAmount(ushort ID, ushort value)
        {
            if (!HasWeaponPreset(ID)) value = Math.Min(value, Consts.ItemAmountLimit); // the game's item amount limit
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][ItemFixOffset(0x7C)] = b[0];
            Lines[ID][ItemFixOffset(0x7D)] = b[1];
        }

        private ushort ReturnSecundIndex(ushort ID) // secundIndex
        {
            return BitConverter.ToUInt16(Lines[ID], ItemFixOffset(0x7E));
        }

        private void SetSecundIndex(ushort ID, ushort value) // secundIndex
        {
            ushort oldIndex = ReturnSecundIndex(ID);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][ItemFixOffset(0x7E)] = b[0];
            Lines[ID][ItemFixOffset(0x7F)] = b[1];
            UpdateSecundIndexList(ID, oldIndex, value);
        }

        private ushort ReturnItemAuraType(ushort ID)
        {
            return BitConverter.ToUInt16(Lines[ID], ItemFixOffset(0x80));
        }

        private void SetItemAuraType(ushort ID, ushort value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][ItemFixOffset(0x80)] = b[0];
            Lines[ID][ItemFixOffset(0x81)] = b[1];
        }

        private byte ReturnUnknown_QM(ushort ID) 
        {
            return Lines[ID][ItemFixOffset(0x82)];
        }

        private void SetUnknown_QM(ushort ID, byte value) 
        {
            Lines[ID][ItemFixOffset(0x82)] = value;
        }


        private byte ReturnUnknown_QL(ushort ID)
        {
            return Lines[ID][ItemFixOffset(0x83)];
        }

        private void SetUnknown_QL(ushort ID, byte value)
        {
            Lines[ID][ItemFixOffset(0x83)] = value;
        }

        private byte ReturnUnknown_QR(ushort ID)
        {
            return Lines[ID][ItemFixOffset(0x84)];
        }

        private void SetUnknown_QR(ushort ID, byte value)
        {
            Lines[ID][ItemFixOffset(0x84)] = value;
        }

        private byte ReturnUnknown_QH(ushort ID)
        {
            return Lines[ID][ItemFixOffset(0x85)];
        }

        private void SetUnknown_QH(ushort ID, byte value)
        {
            Lines[ID][ItemFixOffset(0x85)] = value;
        }


        private byte[] ReturnUnknown_QG(ushort ID)
        {
            byte[] b = new byte[2];
            b[0] = Lines[ID][ItemFixOffset(0x86)];
            b[1] = Lines[ID][ItemFixOffset(0x87)];
            return b;
        }

        private void SetUnknown_QG(ushort ID, byte[] value)
        {
            Lines[ID][ItemFixOffset(0x86)] = value[0];
            Lines[ID][ItemFixOffset(0x87)] = value[1];
        }


        private byte[] ReturnItemAngleW(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = ItemFixOffset(0x98);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }

        private void SetItemAngleW(ushort ID, byte[] value)
        {
            int offset = ItemFixOffset(0x98);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }

        #endregion


        #region somente para o Classic ITA

        // Somente para o Classic ITA
        private byte[] ReturnUnknown_VS(ushort ID)
        {
            if (GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.ITA)
            {
                byte[] b = new byte[4];
                b[0] = Lines[ID][0xA0];
                b[1] = Lines[ID][0xA1];
                b[2] = Lines[ID][0xA2];
                b[3] = Lines[ID][0xA3];
                return b;
            }
            return new byte[4];
        }

        // Somente para o Classic  ITA
        private void SetUnknown_VS(ushort ID, byte[] value)
        {
            if (GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.ITA)
            {
                Lines[ID][0xA0] = value[0];
                Lines[ID][0xA1] = value[1];
                Lines[ID][0xA2] = value[2];
                Lines[ID][0xA3] = value[3];
            }
        }

        // Somente para o Classic ITA
        private byte[] ReturnUnknown_VT(ushort ID)
        {
            if (GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.ITA)
            {
                byte[] b = new byte[4];
                b[0] = Lines[ID][0xA4];
                b[1] = Lines[ID][0xA5];
                b[2] = Lines[ID][0xA6];
                b[3] = Lines[ID][0xA7];
                return b;
            }
            return new byte[4];
        }

        // Somente para o Classic  ITA
        private void SetUnknown_VT(ushort ID, byte[] value)
        {
            if (GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.ITA)
            {
                Lines[ID][0xA4] = value[0];
                Lines[ID][0xA5] = value[1];
                Lines[ID][0xA6] = value[2];
                Lines[ID][0xA7] = value[3];
            }
        }

        // Somente para o Classic ITA
        private byte[] ReturnUnknown_VI(ushort ID)
        {
            if (GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.ITA)
            {
                byte[] b = new byte[4];
                b[0] = Lines[ID][0xA8];
                b[1] = Lines[ID][0xA9];
                b[2] = Lines[ID][0xAA];
                b[3] = Lines[ID][0xAB];
                return b;
            }
            return new byte[4];
        }

        // Somente para o Classic  ITA
        private void SetUnknown_VI(ushort ID, byte[] value)
        {
            if (GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.ITA)
            {
                Lines[ID][0xA8] = value[0];
                Lines[ID][0xA9] = value[1];
                Lines[ID][0xAA] = value[2];
                Lines[ID][0xAB] = value[3];
            }
        }

        // Somente para o Classic ITA
        private byte[] ReturnUnknown_VO(ushort ID)
        {
            if (GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.ITA)
            {
                byte[] b = new byte[4];
                b[0] = Lines[ID][0xAC];
                b[1] = Lines[ID][0xAD];
                b[2] = Lines[ID][0xAE];
                b[3] = Lines[ID][0xAF];
                return b;
            }
            return new byte[4];
        }

        // Somente para o Classic  ITA
        private void SetUnknown_VO(ushort ID, byte[] value)
        {
            if (GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.ITA)
            {
                Lines[ID][0xAC] = value[0];
                Lines[ID][0xAD] = value[1];
                Lines[ID][0xAE] = value[2];
                Lines[ID][0xAF] = value[3];
            }
        }

        #endregion

        // outros special types

        #region Geral Specials / Unknown Special Type

        private byte[] ReturnUnknown_HH(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x5C);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_HH(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x5C);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }


        private byte[] ReturnUnknown_HK(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x5E);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_HK(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x5E);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            if (IsSfdEvent(ID)) Player7zHelp.SetSfdRepeat(Lines[ID]);
        }

        private byte[] ReturnUnknown_HL(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x60);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_HL(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x60);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }

        private byte[] ReturnUnknown_HM(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x62);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_HM(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x62);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }

        private byte[] ReturnUnknown_HN(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x64);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_HN(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x64);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }

        private byte[] ReturnUnknown_HR(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x66);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_HR(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x66);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }


        private byte[] ReturnUnknown_RH(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x68);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_RH(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x68);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }


        private byte[] ReturnUnknown_RJ(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x6A);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_RJ(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x6A);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }


        private byte[] ReturnUnknown_RK(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x6C);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_RK(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x6C);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }


        private byte[] ReturnUnknown_RL(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x6E);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_RL(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x6E);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }


        private byte[] ReturnUnknown_RM(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x70);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_RM(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x70);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }


        private byte[] ReturnUnknown_RN(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x72);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_RN(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x72);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }

        private byte[] ReturnUnknown_RP(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x74);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_RP(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x74);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }

        private byte[] ReturnUnknown_RQ(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = FixOffset(0x76);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_RQ(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x76);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }

        private byte[] ReturnUnknown_TG(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = FixOffset(0x78);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }
        private void SetUnknown_TG(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x78);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }

        private byte[] ReturnUnknown_TH(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = FixOffset(0x7C);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }
        private void SetUnknown_TH(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x7C);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }

        private byte[] ReturnUnknown_TJ(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = FixOffset(0x80);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }
        private void SetUnknown_TJ(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x80);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }

        private byte[] ReturnUnknown_TK(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = FixOffset(0x84);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }
        private void SetUnknown_TK(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x84);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }

        private byte[] ReturnUnknown_TL(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = FixOffset(0x88);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }
        private void SetUnknown_TL(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x88);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }

        private byte[] ReturnUnknown_TM(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = FixOffset(0x8C);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }
        private void SetUnknown_TM(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x8C);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }

        private byte[] ReturnUnknown_TN(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = FixOffset(0x90);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }
        private void SetUnknown_TN(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x90);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }

        private byte[] ReturnUnknown_TP(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = FixOffset(0x94);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }
        private void SetUnknown_TP(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x94);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }

        private byte[] ReturnUnknown_TQ(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = FixOffset(0x98);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }
        private void SetUnknown_TQ(ushort ID, byte[] value)
        {
            int offset = FixOffset(0x98);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }

        #endregion


        // referente aos types

        #region TYPE 0x04, 0x05, 0x0A and 0x11

        private ushort ReturnNeededItemNumber(ushort ID) // U_HH, type 0x11
        {
            return BitConverter.ToUInt16(Lines[ID], FixOffset(0x5C));
        }

        private void SetNeededItemNumber(ushort ID, ushort value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][FixOffset(0x5C)] = b[0];
            Lines[ID][FixOffset(0x5D)] = b[1];
        }

        private ushort ReturnUnknown_HK_Ushort(ushort ID) // EnemyGroup, RoomMessage
        {
            return BitConverter.ToUInt16(Lines[ID], FixOffset(0x5E));
        }

        private void SetUnknown_HK_Ushort(ushort ID, ushort value) // EnemyGroup, RoomMessage
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][FixOffset(0x5E)] = b[0];
            Lines[ID][FixOffset(0x5F)] = b[1];
        }

        private ushort ReturnMessageCutSceneID(ushort ID) // U_HL, type 0x05
        {
            return BitConverter.ToUInt16(Lines[ID], FixOffset(0x60));
        }

        private void SetMessageCutSceneID(ushort ID, ushort value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][FixOffset(0x60)] = b[0];
            Lines[ID][FixOffset(0x61)] = b[1];
        }

        private ushort ReturnMessageID(ushort ID) // U_HM, type 0x05
        {
            return BitConverter.ToUInt16(Lines[ID], FixOffset(0x62));
        }

        private void SetMessageID(ushort ID, ushort value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][FixOffset(0x62)] = b[0];
            Lines[ID][FixOffset(0x63)] = b[1];
        }

        private ushort ReturnDamageAmount(ushort ID) // U_HN, type 0x0A
        {
            return BitConverter.ToUInt16(Lines[ID], FixOffset(0x64));
        }

        private void SetDamageAmount(ushort ID, ushort value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][FixOffset(0x64)] = b[0];
            Lines[ID][FixOffset(0x65)] = b[1];
        }

        private byte ReturnActivationType(ushort ID) // U_HL[0], type 0x0A
        {
            return Lines[ID][FixOffset(0x60)];
        }

        private void SetActivationType(ushort ID, byte value)
        {
            Lines[ID][FixOffset(0x60)] = value;
        }

        private byte ReturnDamageType(ushort ID) // U_HL[1], type 0x0A
        {
            return Lines[ID][FixOffset(0x61)];
        }

        private void SetDamageType(ushort ID, byte value)
        {
            Lines[ID][FixOffset(0x61)] = value;
        }


        private byte ReturnBlockingType(ushort ID) // U_HM[0], type 0x0A
        {
            return Lines[ID][FixOffset(0x62)];
        }

        private void SetBlockingType(ushort ID, byte value)
        {
            Lines[ID][FixOffset(0x62)] = value;
        }

        private byte ReturnUnknown_SJ(ushort ID) // U_HM[1], type 0x0A
        {
            return Lines[ID][FixOffset(0x63)];
        }

        private void SetUnknown_SJ(ushort ID, byte value)
        {
            Lines[ID][FixOffset(0x63)] = value;
        }

        #endregion


        #region Type 0x01
        private float ReturnDestinationFacingAngle(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], FixOffset(0x68));
        }
        private void SetDestinationFacingAngle(ushort ID, float value)
        {
            int offset = FixOffset(0x68);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private uint ReturnDestinationFacingAngle_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], FixOffset(0x68));
        }
        private void SetDestinationFacingAngle_Hex(ushort ID, uint value)
        {
            int offset = FixOffset(0x68);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }


        // aqui o id da rom, não esta invertido, então eu inverto para ficar certo no ushort 
        private ushort ReturnDestinationRoom(ushort ID) // U_RK, type 0x01
        {
            byte[] b = new byte[] { Lines[ID][FixOffset(0x6D)], Lines[ID][FixOffset(0x6C)] };
            return BitConverter.ToUInt16(b, 0);
        }

        // lembrando da estrada invertida de byte
        private void SetDestinationRoom(ushort ID, ushort value)
        {
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][FixOffset(0x6D)] = b[0];
            Lines[ID][FixOffset(0x6C)] = b[1];
        }

        //LockedDoorType
        private byte ReturnLockedDoorType(ushort ID)
        {
            return Lines[ID][FixOffset(0x6E)];
        }
        private void SetLockedDoorType(ushort ID, byte value)
        {
            Lines[ID][FixOffset(0x6E)] = value;
        }

        //LockedDoorIndex
        private byte ReturnLockedDoorIndex(ushort ID)
        {
            return Lines[ID][FixOffset(0x6F)];
        }
        private void SetLockedDoorIndex(ushort ID, byte value)
        {
            Lines[ID][FixOffset(0x6F)] = value;
        }


        #endregion


        #region for Type 0x10, 0x12, 0x15, StartPointW/HidingPointW

        private byte[] ReturnObjPointW_onlyClassic(ushort ID)
        {
            if (GetRe4Version == Re4Version.Classic)
            {
                byte[] b = new byte[4];
                b[0] = Lines[ID][0x6C];
                b[1] = Lines[ID][0x6D];
                b[2] = Lines[ID][0x6E];
                b[3] = Lines[ID][0x6F];
                return b;
            }
            return new byte[4];
        }


        private void SetObjPointW_onlyClassic(ushort ID, byte[] value)
        {
            if (GetRe4Version == Re4Version.Classic)
            {
                Lines[ID][0x6C] = value[0];
                Lines[ID][0x6D] = value[1];
                Lines[ID][0x6E] = value[2];
                Lines[ID][0x6F] = value[3];
            }
        }

        #endregion


        #region Type 0x10 LadderClimbUp

        private uint ReturnLocationAndLadderFacingAngle_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], LadderFixOffset(0x68));
        }
        private void SetLocationAndLadderFacingAngle_Hex(ushort ID, uint value)
        {
            int offset = LadderFixOffset(0x68);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private float ReturnLocationAndLadderFacingAngle(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], LadderFixOffset(0x68));
        }
        private void SetLocationAndLadderFacingAngle(ushort ID, float value)
        {
            int offset = LadderFixOffset(0x68);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private sbyte ReturnLadderStepCount(ushort ID)
        {
            return (sbyte)Lines[ID][LadderFixOffset(0x6C)];
        }
        private void SetLadderStepCount(ushort ID, sbyte value)
        {
            Lines[ID][LadderFixOffset(0x6C)] = (byte)value;
        }

        private byte ReturnLadderParameter0(ushort ID)
        {
            return Lines[ID][LadderFixOffset(0x6D)];
        }
        private void SetLadderParameter0(ushort ID, byte value)
        {
            Lines[ID][LadderFixOffset(0x6D)] = value;
        }


        private byte ReturnLadderParameter1(ushort ID)
        {
            return Lines[ID][LadderFixOffset(0x6E)];
        }
        private void SetLadderParameter1(ushort ID, byte value)
        {
            Lines[ID][LadderFixOffset(0x6E)] = value;
        }

        private byte ReturnLadderParameter2(ushort ID)
        {
            return Lines[ID][LadderFixOffset(0x6F)];
        }
        private void SetLadderParameter2(ushort ID, byte value)
        {
            Lines[ID][LadderFixOffset(0x6F)] = value;
        }

        private byte ReturnLadderParameter3(ushort ID)
        {
            return Lines[ID][LadderFixOffset(0x70)];
        }
        private void SetLadderParameter3(ushort ID, byte value)
        {
            Lines[ID][LadderFixOffset(0x70)] = value;
        }

        private byte ReturnUnknown_SG(ushort ID)
        {
            return Lines[ID][LadderFixOffset(0x71)];
        }
        private void SetUnknown_SG(ushort ID, byte value)
        {
            Lines[ID][LadderFixOffset(0x71)] = value;
        }

        private byte[] ReturnUnknown_SH(ushort ID)
        {
            int offset = LadderFixOffset(0x72);
            byte[] b = new byte[2];
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }
        private void SetUnknown_SH(ushort ID, byte[] value)
        {
            int offset = LadderFixOffset(0x72);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }

        #endregion


        #region Type 0x12 AshleyHiding

        private float ReturnAshleyHidingZoneCorner0_X(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], AshleyFixOffset(0x60));
        }
        private void SetAshleyHidingZoneCorner0_X(ushort ID, float value)
        {
            int offset = AshleyFixOffset(0x60);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private float ReturnAshleyHidingZoneCorner0_Z(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], AshleyFixOffset(0x64));
        }
        private void SetAshleyHidingZoneCorner0_Z(ushort ID, float value)
        {
            int offset = AshleyFixOffset(0x64);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private float ReturnAshleyHidingZoneCorner1_X(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], AshleyFixOffset(0x68));
        }
        private void SetAshleyHidingZoneCorner1_X(ushort ID, float value)
        {
            int offset = AshleyFixOffset(0x68);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private float ReturnAshleyHidingZoneCorner1_Z(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], AshleyFixOffset(0x6C));
        }
        private void SetAshleyHidingZoneCorner1_Z(ushort ID, float value)
        {
            int offset = AshleyFixOffset(0x6C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private float ReturnAshleyHidingZoneCorner2_X(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], AshleyFixOffset(0x70));
        }
        private void SetAshleyHidingZoneCorner2_X(ushort ID, float value)
        {
            int offset = AshleyFixOffset(0x70);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private float ReturnAshleyHidingZoneCorner2_Z(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], AshleyFixOffset(0x74));
        }
        private void SetAshleyHidingZoneCorner2_Z(ushort ID, float value)
        {
            int offset = AshleyFixOffset(0x74);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private float ReturnAshleyHidingZoneCorner3_X(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], AshleyFixOffset(0x78));
        }
        private void SetAshleyHidingZoneCorner3_X(ushort ID, float value)
        {
            int offset = AshleyFixOffset(0x78);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private float ReturnAshleyHidingZoneCorner3_Z(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], AshleyFixOffset(0x7C));
        }
        private void SetAshleyHidingZoneCorner3_Z(ushort ID, float value)
        {
            int offset = AshleyFixOffset(0x7C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }


        private float ReturnAshleyHidingPointX(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], AshleyFixOffset(0x80));
        }
        private void SetAshleyHidingPointX(ushort ID, float value)
        {
            int offset = AshleyFixOffset(0x80);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private float ReturnAshleyHidingPointY(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], AshleyFixOffset(0x84));
        }
        private void SetAshleyHidingPointY(ushort ID, float value)
        {
            int offset = AshleyFixOffset(0x84);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }


        private float ReturnAshleyHidingPointZ(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], AshleyFixOffset(0x88));
        }
        private void SetAshleyHidingPointZ(ushort ID, float value)
        {
            int offset = AshleyFixOffset(0x88);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private uint ReturnAshleyHidingZoneCorner0_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], AshleyFixOffset(0x60));
        }
        private void SetAshleyHidingZoneCorner0_X_Hex(ushort ID, uint value)
        {
            int offset = AshleyFixOffset(0x60);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private uint ReturnAshleyHidingZoneCorner0_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], AshleyFixOffset(0x64));
        }
        private void SetAshleyHidingZoneCorner0_Z_Hex(ushort ID, uint value)
        {
            int offset = AshleyFixOffset(0x64);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private uint ReturnAshleyHidingZoneCorner1_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], AshleyFixOffset(0x68));
        }
        private void SetAshleyHidingZoneCorner1_X_Hex(ushort ID, uint value)
        {
            int offset = AshleyFixOffset(0x68);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private uint ReturnAshleyHidingZoneCorner1_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], AshleyFixOffset(0x6C));
        }
        private void SetAshleyHidingZoneCorner1_Z_Hex(ushort ID, uint value)
        {
            int offset = AshleyFixOffset(0x6C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private uint ReturnAshleyHidingZoneCorner2_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], AshleyFixOffset(0x70));
        }
        private void SetAshleyHidingZoneCorner2_X_Hex(ushort ID, uint value)
        {
            int offset = AshleyFixOffset(0x70);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private uint ReturnAshleyHidingZoneCorner2_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], AshleyFixOffset(0x74));
        }
        private void SetAshleyHidingZoneCorner2_Z_Hex(ushort ID, uint value)
        {
            int offset = AshleyFixOffset(0x74);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private uint ReturnAshleyHidingZoneCorner3_X_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], AshleyFixOffset(0x78));
        }
        private void SetAshleyHidingZoneCorner3_X_Hex(ushort ID, uint value)
        {
            int offset = AshleyFixOffset(0x78);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private uint ReturnAshleyHidingZoneCorner3_Z_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], AshleyFixOffset(0x7C));
        }
        private void SetAshleyHidingZoneCorner3_Z_Hex(ushort ID, uint value)
        {
            int offset = AshleyFixOffset(0x7C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }


        private uint ReturnAshleyHidingPointX_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], AshleyFixOffset(0x80));
        }
        private void SetAshleyHidingPointX_Hex(ushort ID, uint value)
        {
            int offset = AshleyFixOffset(0x80);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private uint ReturnAshleyHidingPointY_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], AshleyFixOffset(0x84));
        }
        private void SetAshleyHidingPointY_Hex(ushort ID, uint value)
        {
            int offset = AshleyFixOffset(0x84);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }


        private uint ReturnAshleyHidingPointZ_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], AshleyFixOffset(0x88));
        }
        private void SetAshleyHidingPointZ_Hex(ushort ID, uint value)
        {
            int offset = AshleyFixOffset(0x88);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }


        private void SetUnknown_SM(ushort ID, byte[] value)
        {
            int offset = AshleyFixOffset(0x5C);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }
        private byte[] ReturnUnknown_SM(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = AshleyFixOffset(0x5C);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }

        private void SetUnknown_SN(ushort ID, byte[] value)
        {
            int offset = AshleyFixOffset(0x8C);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }
        private byte[] ReturnUnknown_SN(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = AshleyFixOffset(0x8C);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }

        private void SetUnknown_SS(ushort ID, byte[] value)
        {
            int offset = AshleyFixOffset(0x94);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }
        private byte[] ReturnUnknown_SS(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = AshleyFixOffset(0x94);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }

        private void SetUnknown_SR(ushort ID, byte[] value)
        {
            int offset = AshleyFixOffset(0x92);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
        }
        private byte[] ReturnUnknown_SR(ushort ID)
        {
            byte[] b = new byte[2];
            int offset = AshleyFixOffset(0x92);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            return b;
        }

        private byte ReturnUnknown_SP(ushort ID)
        {
            return Lines[ID][AshleyFixOffset(0x90)];
        }
        private void SetUnknown_SP(ushort ID, byte value)
        {
            Lines[ID][AshleyFixOffset(0x90)] = value;
        }

        private byte ReturnUnknown_SQ(ushort ID)
        {
            return Lines[ID][AshleyFixOffset(0x91)];
        }
        private void SetUnknown_SQ(ushort ID, byte value)
        {
            Lines[ID][AshleyFixOffset(0x91)] = value;
        }

        #endregion


        #region Type 0x15 GrappleGun

        // INFO
        //GrappleGunEndPoint.W = U_RI.W

        private float ReturnGrappleGunEndPointX(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], GrappleGunFixOffset(0x68));
        }

        private float ReturnGrappleGunEndPointY(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], GrappleGunFixOffset(0x6C));
        }

        private float ReturnGrappleGunEndPointZ(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], GrappleGunFixOffset(0x70));
        }

        private void SetGrappleGunEndPointX(ushort ID, float value)
        {
            int offset = GrappleGunFixOffset(0x68);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetGrappleGunEndPointY(ushort ID, float value)
        {
            int offset = GrappleGunFixOffset(0x6C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetGrappleGunEndPointZ(ushort ID, float value)
        {
            int offset = GrappleGunFixOffset(0x70);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private uint ReturnGrappleGunEndPointX_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], GrappleGunFixOffset(0x68));
        }

        private uint ReturnGrappleGunEndPointY_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], GrappleGunFixOffset(0x6C));
        }

        private uint ReturnGrappleGunEndPointZ_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], GrappleGunFixOffset(0x70));
        }

        private void SetGrappleGunEndPointX_Hex(ushort ID, uint value)
        {
            int offset = GrappleGunFixOffset(0x68);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetGrappleGunEndPointY_Hex(ushort ID, uint value)
        {
            int offset = GrappleGunFixOffset(0x6C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetGrappleGunEndPointZ_Hex(ushort ID, uint value)
        {
            int offset = GrappleGunFixOffset(0x70);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private float ReturnGrappleGunThirdPointX(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], GrappleGunFixOffset(0x74));
        }

        private float ReturnGrappleGunThirdPointY(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], GrappleGunFixOffset(0x78));
        }

        private float ReturnGrappleGunThirdPointZ(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], GrappleGunFixOffset(0x7C));
        }

        private void SetGrappleGunThirdPointX(ushort ID, float value)
        {
            int offset = GrappleGunFixOffset(0x74);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetGrappleGunThirdPointY(ushort ID, float value)
        {
            int offset = GrappleGunFixOffset(0x78);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetGrappleGunThirdPointZ(ushort ID, float value)
        {
            int offset = GrappleGunFixOffset(0x7C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private uint ReturnGrappleGunThirdPointX_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], GrappleGunFixOffset(0x74));
        }

        private uint ReturnGrappleGunThirdPointY_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], GrappleGunFixOffset(0x78));
        }

        private uint ReturnGrappleGunThirdPointZ_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], GrappleGunFixOffset(0x7C));
        }

        private void SetGrappleGunThirdPointX_Hex(ushort ID, uint value)
        {
            int offset = GrappleGunFixOffset(0x74);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetGrappleGunThirdPointY_Hex(ushort ID, uint value)
        {
            int offset = GrappleGunFixOffset(0x78);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        private void SetGrappleGunThirdPointZ_Hex(ushort ID, uint value)
        {
            int offset = GrappleGunFixOffset(0x7C);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        //GrappleGunFacingAngle
        private float ReturnGrappleGunFacingAngle(ushort ID)
        {
            return BitConverter.ToSingle(Lines[ID], GrappleGunFixOffset(0x80));
        }
        private void SetGrappleGunFacingAngle(ushort ID, float value)
        {
            int offset = GrappleGunFixOffset(0x80);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }
        private uint ReturnGrappleGunFacingAngle_Hex(ushort ID)
        {
            return BitConverter.ToUInt32(Lines[ID], GrappleGunFixOffset(0x80));
        }
        private void SetGrappleGunFacingAngle_Hex(ushort ID, uint value)
        {
            int offset = GrappleGunFixOffset(0x80);
            byte[] b = BitConverter.GetBytes(value);
            Lines[ID][offset] = b[0];
            Lines[ID][offset + 1] = b[1];
            Lines[ID][offset + 2] = b[2];
            Lines[ID][offset + 3] = b[3];
        }

        //GrappleGunThirdPointW
        private byte[] ReturnGrappleGunThirdPointW(ushort ID)
        {
            if (GetRe4Version == Re4Version.Classic)
            {
                byte[] b = new byte[4];
                b[0] = Lines[ID][0x8C];
                b[1] = Lines[ID][0x8D];
                b[2] = Lines[ID][0x8E];
                b[3] = Lines[ID][0x8F];
                return b;
            }
            return new byte[4];
        }
        private void SetGrappleGunThirdPointW(ushort ID, byte[] value)
        {
            if (GetRe4Version == Re4Version.Classic)
            {
                Lines[ID][0x8C] = value[0];
                Lines[ID][0x8D] = value[1];
                Lines[ID][0x8E] = value[2];
                Lines[ID][0x8F] = value[3];
            }        
        }

        private byte ReturnGrappleGunParameter0(ushort ID)
        {
            return Lines[ID][GrappleGunFixOffset(0x84)];
        }
        private void SetGrappleGunParameter0(ushort ID, byte value)
        {
            Lines[ID][GrappleGunFixOffset(0x84)] = value;
        }

        private byte ReturnGrappleGunParameter1(ushort ID)
        {
            return Lines[ID][GrappleGunFixOffset(0x85)];
        }
        private void SetGrappleGunParameter1(ushort ID, byte value)
        {
            Lines[ID][GrappleGunFixOffset(0x85)] = value;
        }


        private byte ReturnGrappleGunParameter2(ushort ID)
        {
            return Lines[ID][GrappleGunFixOffset(0x86)];
        }
        private void SetGrappleGunParameter2(ushort ID, byte value)
        {
            Lines[ID][GrappleGunFixOffset(0x86)] = value;
        }


        private byte ReturnGrappleGunParameter3(ushort ID)
        {
            return Lines[ID][GrappleGunFixOffset(0x87)];
        }
        private void SetGrappleGunParameter3(ushort ID, byte value)
        {
            Lines[ID][GrappleGunFixOffset(0x87)] = value;
        }

        private void SetUnknown_SK(ushort ID, byte[] value)
        {
            int offset = GrappleGunFixOffset(0x88);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }
        private byte[] ReturnUnknown_SK(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = GrappleGunFixOffset(0x88);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }

        private void SetUnknown_SL(ushort ID, byte[] value)
        {
            int offset = GrappleGunFixOffset(0x8C);
            Lines[ID][offset] = value[0];
            Lines[ID][offset + 1] = value[1];
            Lines[ID][offset + 2] = value[2];
            Lines[ID][offset + 3] = value[3];
        }
        private byte[] ReturnUnknown_SL(ushort ID)
        {
            byte[] b = new byte[4];
            int offset = GrappleGunFixOffset(0x8C);
            b[0] = Lines[ID][offset];
            b[1] = Lines[ID][offset + 1];
            b[2] = Lines[ID][offset + 2];
            b[3] = Lines[ID][offset + 3];
            return b;
        }

        #endregion


        #region MethodsForGL

        //GetTriggerZone

        /// <summary>
        /// <para>ordem dos vector2</para>
        /// <para>[0] point0</para>
        /// <para>[1] point1</para>
        /// <para>[2] point2</para>
        /// <para>[3] point3</para>
        /// <para>[4] X = ReturnTriggerZoneTrueY, Y = ReturnTriggerZoneTrueY + ReturnTriggerZoneMoreHeight</para>
        /// </summary>
        /// <param name="ID"></param>
        /// <returns></returns>
        private Vector2[] GetTriggerZone(ushort ID) 
        {
            Vector2[] v = new Vector2[5];
            SpecialZoneCategory category = GetSpecialZoneCategory(ID);
            if (category == SpecialZoneCategory.Category01)
            {
                v[0] = new Vector2(ReturnTriggerZoneCorner0_X(ID) / 100f, ReturnTriggerZoneCorner0_Z(ID) / 100f);
                v[1] = new Vector2(ReturnTriggerZoneCorner1_X(ID) / 100f, ReturnTriggerZoneCorner1_Z(ID) / 100f);
                v[2] = new Vector2(ReturnTriggerZoneCorner2_X(ID) / 100f, ReturnTriggerZoneCorner2_Z(ID) / 100f);
                v[3] = new Vector2(ReturnTriggerZoneCorner3_X(ID) / 100f, ReturnTriggerZoneCorner3_Z(ID) / 100f);
                v[4] = new Vector2(ReturnTriggerZoneTrueY(ID) / 100f, (ReturnTriggerZoneMoreHeight(ID) + ReturnTriggerZoneTrueY(ID)) / 100f);
            }
            else if (category == SpecialZoneCategory.Category02)
            {
                Vector2 temp = new Vector2(ReturnTriggerZoneCorner0_X(ID) / 100f, ReturnTriggerZoneCorner0_Z(ID) / 100f);
                float Dist = (ReturnTriggerZoneCircleRadius(ID) / 100f);
                v[0] = new Vector2(temp.X - Dist, temp.Y - Dist);
                v[1] = new Vector2(temp.X - Dist, temp.Y + Dist);
                v[2] = new Vector2(temp.X + Dist, temp.Y + Dist);
                v[3] = new Vector2(temp.X + Dist, temp.Y - Dist);
                v[4] = new Vector2(ReturnTriggerZoneTrueY(ID) / 100f, (ReturnTriggerZoneMoreHeight(ID) + ReturnTriggerZoneTrueY(ID)) / 100f);
            }
            else 
            {
                v[0] = Vector2.Zero;
                v[1] = Vector2.Zero;
                v[2] = Vector2.Zero;
                v[3] = Vector2.Zero;
                v[4] = Vector2.Zero;
            }
            return v;
        }

        /// <summary>
        /// <para>ordem dos vector2</para>
        /// <para>[0] Center Point</para>
        /// <para>[1] X = ReturnTriggerZoneTrueY, Y = ReturnTriggerZoneTrueY + ReturnTriggerZoneMoreHeight</para>
        /// <para>[2] X = ReturnTriggerZoneCircleRadius, Y = 0</para>
        /// </summary>
        /// <param name="ID"></param>
        /// <returns></returns>
        private Vector2[] GetCircleTriggerZone(ushort ID) 
        {
            Vector2[] v = new Vector2[3];
            SpecialZoneCategory category = GetSpecialZoneCategory(ID);
            if (category == SpecialZoneCategory.Category02)
            {
                v[0] = new Vector2(ReturnTriggerZoneCorner0_X(ID) / 100f, ReturnTriggerZoneCorner0_Z(ID) / 100f);
                v[1] = new Vector2(ReturnTriggerZoneTrueY(ID) / 100f, (ReturnTriggerZoneMoreHeight(ID) + ReturnTriggerZoneTrueY(ID)) / 100f);
                v[2] = new Vector2(ReturnTriggerZoneCircleRadius(ID) / 100f, 0);
            }
            else
            {
                v[0] = Vector2.Zero;
                v[1] = Vector2.Zero;
                v[2] = Vector2.Zero;
            }
            return v;
        }


        public float GetItemTriggerRadiusToRender(ushort ID) 
        {
            float radius = ReturnItemTriggerRadius(ID) / 100f;
            Vector3 at;
            // the game makes this area where the enemy or object falls (SceAtItemAutoArea), and 0 is 1500 there
            return radius == 0 && TryGetAssociatedPosition(ID, out at) ? 15f : radius;
        }

        private const ushort EnemyItem = 0x1000;

        private static Vector3 OwnPosition(FileSpecialGroup file, ushort ID)
        {
            return new Vector3(file.ReturnObjPositionX(ID) / 100f, file.ReturnObjPositionY(ID) / 100f, file.ReturnObjPositionZ(ID) / 100f);
        }

        /// <summary>The enemies that are entries of the ITA or AEV (item 1000), not of the ESL.</summary>
        private bool TryFindEnemyItem(ushort self, Func<FileSpecialGroup, ushort, bool> fits, out Vector3 position)
        {
            foreach (FileSpecialGroup file in new[] { DataBase.FileITA, DataBase.FileAEV })
            {
                if (file == null) continue;
                foreach (ushort id in file.Lines.Keys)
                {
                    if ((file == this && id == self) || file.GetSpecialType(id) != SpecialType.T03_Items || file.ReturnItemNumber(id) != EnemyItem || !fits(file, id)) continue;
                    position = OwnPosition(file, id);
                    return true;
                }
            }
            position = Vector3.Zero;
            return false;
        }

        /// <summary>An unused ESL row, or one of another room, is not the enemy of this item.</summary>
        private static bool IsEslEnemyHere(ushort ID)
        {
            byte[] row;
            if (DataBase.FileESL == null || !DataBase.FileESL.Lines.TryGetValue(ID, out row) || (row[1] == 0 && row[2] == 0)) return false; // enemy 0000 = no enemy
            return DataBase.SelectedRoom == null || DataBase.FileESL.Methods.ReturnRoomID(ID) == DataBase.SelectedRoom.GetRoomInfo.RoomId;
        }

        /// <summary>Place of the enemy or ETS this item belongs to. False = the item is shown at its own position.</summary>
        private bool TryGetAssociatedPosition(ushort ID, out Vector3 position)
        {
            position = Vector3.Zero;
            if (!Globals.RenderItemPositionAtAssociatedObjectLocation || GetSpecialType(ID) != SpecialType.T03_Items) return false;
            ushort index = ReturnRefInteractionIndex(ID);
            switch (GetRefInteractionType(ID))
            {
                case RefInteractionType.Enemy:
                    if (IsEslEnemyHere(index)) { position = DataBase.FileESL.MethodsForGL.GetPosition(index); return true; }
                    // an ITA / AEV enemy that has this number
                    if (TryFindEnemyItem(ID, (file, id) => file.GetRefInteractionType(id) == RefInteractionType.TakeIdFromESL && file.ReturnRefInteractionIndex(id) == index, out position)) return true;
                    break;
                case RefInteractionType.EtcModel:
                    List<ushort> ets;
                    if (DataBase.FileETS != null && DataBase.FileETS.ETS_ID_List.TryGetValue(index, out ets) && ets.Count != 0 && DataBase.FileETS.Lines.ContainsKey(ets[0]))
                    {
                        position = DataBase.FileETS.MethodsForGL.GetPosition(ets[0]);
                        return true;
                    }
                    break;
            }
            // a hidden item that an ITA / AEV enemy drops: its Special Index is the high byte of the Item Aura of the enemy
            byte own = ReturnSpecialIndex(ID);
            return own != 0 && ReturnUnknown_KG(ID) == 2 && ReturnItemNumber(ID) != EnemyItem
                && TryFindEnemyItem(ID, (file, id) => file.ReturnItemAuraType(id) >> 8 == own, out position);
        }


        private Vector3 GetItemPosition(ushort ID) 
        {
            Vector3 position;
            return TryGetAssociatedPosition(ID, out position) ? position : OwnPosition(this, ID);
        }

        private Matrix4 GetItemRotation(ushort ID)
        {
            if (Globals.ItemDisableRotationAll || Globals.UseOldGL)
            {
                return Matrix4.Identity;
            }

            float AngleX = ReturnItemAngleX(ID);
            float AngleY = ReturnItemAngleY(ID);
            float AngleZ = 0;

            if (!(GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.AEV))
            {
                AngleZ = ReturnItemAngleZ(ID);
            }

           
            if (Globals.ItemDisableRotationIfXorYorZequalZero && (AngleZ == 0 || AngleX == 0 || AngleY == 0))  // senão tive valor nos tres campos no jogo não rotaciona
            {
                return Matrix4.Identity;
            }
            
            if (Globals.ItemDisableRotationIfZisNotGreaterThanZero && (AngleZ <= 0))  // se o valor for 0 ou menor (negativo) não rotaciona
            {
                return Matrix4.Identity;
            }


            Matrix4 X = Matrix4.CreateRotationX(ItemAngleConverter(AngleX));
            Matrix4 Y = Matrix4.CreateRotationY(ItemAngleConverter(AngleY));
            Matrix4 Z = Matrix4.CreateRotationZ(ItemAngleConverter(AngleZ));

            switch (Globals.ItemRotationOrder)
            {
                case ObjRotationOrder.RotationXYZ:
                    return X * Y * Z;
                case ObjRotationOrder.RotationXZY:
                    return X * Z * Y;
                case ObjRotationOrder.RotationYXZ:
                    return Y * X * Z;
                case ObjRotationOrder.RotationYZX:
                    return Y * Z * X;
                case ObjRotationOrder.RotationZYX:
                    return Z * Y * X;
                case ObjRotationOrder.RotationZXY:
                    return Z * X * Y;
                case ObjRotationOrder.RotationXY:
                    return X * Y;
                case ObjRotationOrder.RotationXZ:
                    return X * Z;
                case ObjRotationOrder.RotationYX:
                    return Y * X;
                case ObjRotationOrder.RotationYZ:
                    return Y * Z;
                case ObjRotationOrder.RotationZX:
                    return Z * X;
                case ObjRotationOrder.RotationZY:
                    return Z * Y;
                case ObjRotationOrder.RotationX:
                    return X;
                case ObjRotationOrder.RotationY:
                    return Y;
                case ObjRotationOrder.RotationZ:
                    return Z;
                default:
                    return Matrix4.Identity;
            }
        }


        private static float ItemAngleConverter(float ItemAngle)
        {
            return (Globals.ItemRotationCalculationMultiplier * ItemAngle) / Globals.ItemRotationCalculationDivider;
        }

        private OldRotation GetItemAltRotation(ushort ID)
        {
            if (Globals.ItemDisableRotationAll || !Globals.UseOldGL)
            {
                return OldRotation.Identity;
            }

            float AngleX = ReturnItemAngleX(ID);
            float AngleY = ReturnItemAngleY(ID);
            float AngleZ = 0;

            if (!(GetRe4Version == Re4Version.Classic && GetSpecialFileFormat == SpecialFileFormat.AEV))
            {
                AngleZ = ReturnItemAngleZ(ID);
            }

            if (Globals.ItemDisableRotationIfXorYorZequalZero && (AngleZ == 0 || AngleX == 0 || AngleY == 0))  // senão tive valor nos tres campos no jogo não rotaciona
            {
                return OldRotation.Identity;
            }

            if (Globals.ItemDisableRotationIfZisNotGreaterThanZero && (AngleZ <= 0))  // se o valor for 0 ou menor (negativo) não rotaciona
            {
                return OldRotation.Identity;
            }

            return new OldRotation(ItemAngleConverter(AngleX), ItemAngleConverter(AngleY), ItemAngleConverter(AngleZ), Globals.ItemRotationOrder);
        }



        #endregion


        #region ExtraMethodsForGL

        private Vector3 GetFirtPosition(ushort ID)
        {
            return new Vector3(ReturnObjPositionX(ID) / 100f, ReturnObjPositionY(ID) / 100f, ReturnObjPositionZ(ID) / 100f);
        }

        private Matrix4 GetWarpRotation(ushort ID)
        {
            return Matrix4.CreateRotationY(ReturnDestinationFacingAngle(ID));
        }

        private OldRotation GetWarpAltRotation(ushort ID)
        {
            return new OldRotation(0, ReturnDestinationFacingAngle(ID), 0, ObjRotationOrder.RotationY);
        }

        private Matrix4 GetLocationAndLadderRotation(ushort ID)
        {
            return Matrix4.CreateRotationY(ReturnLocationAndLadderFacingAngle(ID));
        }

        private OldRotation GetLocationAndLadderAltRotation(ushort ID)
        {
            return new OldRotation(0, ReturnLocationAndLadderFacingAngle(ID), 0, ObjRotationOrder.RotationY);
        }

        private Vector3 GetAshleyPoint(ushort ID)
        {
            return new Vector3(ReturnAshleyHidingPointX(ID) / 100f, ReturnAshleyHidingPointY(ID) / 100f, ReturnAshleyHidingPointZ(ID) / 100f);
        }

        /// <summary>
        /// <para>ordem dos vector2</para>
        /// <para>[0] point0</para>
        /// <para>[1] point1</para>
        /// <para>[2] point2</para>
        /// <para>[3] point3</para>
        /// <para>[4] ReturnAshleyHidingPointY, ReturnAshleyHidingPointY</para>
        /// </summary>
        /// <param name="ID"></param>
        /// <returns></returns>
        private Vector2[] GetAshleyHidingZoneCorner(ushort ID)
        {
            Vector2[] v = new Vector2[5];
            v[0] = new Vector2(ReturnAshleyHidingZoneCorner0_X(ID) / 100f, ReturnAshleyHidingZoneCorner0_Z(ID) / 100f);
            v[1] = new Vector2(ReturnAshleyHidingZoneCorner1_X(ID) / 100f, ReturnAshleyHidingZoneCorner1_Z(ID) / 100f);
            v[2] = new Vector2(ReturnAshleyHidingZoneCorner2_X(ID) / 100f, ReturnAshleyHidingZoneCorner2_Z(ID) / 100f);
            v[3] = new Vector2(ReturnAshleyHidingZoneCorner3_X(ID) / 100f, ReturnAshleyHidingZoneCorner3_Z(ID) / 100f);
            v[4] = new Vector2(ReturnAshleyHidingPointY(ID) / 100f, ReturnAshleyHidingPointY(ID) / 100f);
            return v;
        }

        private Vector3 GetGrappleGunEndPosition(ushort ID)
        {
            return new Vector3(ReturnGrappleGunEndPointX(ID) / 100f, ReturnGrappleGunEndPointY(ID) / 100f, ReturnGrappleGunEndPointZ(ID) / 100f);
        }


        private Vector3 GetGrappleGunThirdPosition(ushort ID)
        {
            return new Vector3(ReturnGrappleGunThirdPointX(ID) / 100f, ReturnGrappleGunThirdPointY(ID) / 100f, ReturnGrappleGunThirdPointZ(ID) / 100f);
        }

        private Matrix4 GetGrappleGunFacingAngleRotation(ushort ID)
        {
            return Matrix4.CreateRotationY(ReturnGrappleGunFacingAngle(ID));
        }

        private OldRotation GetGrappleGunFacingAngleAltRotation(ushort ID)
        {
            return new OldRotation(0, ReturnGrappleGunFacingAngle(ID), 0, ObjRotationOrder.RotationY);
        }

        #endregion


        #region index Manager

        //FirtIndexList
        //SecundIndexList

        public void SetStartIdexContent() 
        {
            FirtIndexList.Clear();
            SecundIndexList.Clear();

            ushort[] Keys = Lines.Keys.ToArray();
            for (int i = 0; i < Keys.Length; i++)
            {
                ushort ID = Keys[i];
                byte index = ReturnSpecialIndex(ID);

                if (FirtIndexList.ContainsKey(index))
                {
                    FirtIndexList[index].Add(ID);
                }
                else 
                {
                    List<ushort> internalLines = new List<ushort>();
                    internalLines.Add(ID);
                    FirtIndexList.Add(index, internalLines);
                }

                var specialType = GetSpecialType(ID);
                if (specialType == SpecialType.T03_Items)
                {
                    ushort secondIndex = ReturnSpecialIndex(ID);

                    if (SecundIndexList.ContainsKey(secondIndex))
                    {
                        SecundIndexList[secondIndex].Add(ID);
                    }
                    else
                    {
                        List<ushort> internalLines = new List<ushort>();
                        internalLines.Add(ID);
                        SecundIndexList.Add(secondIndex, internalLines);
                    }

                }

            }

        }

        private void UpdateFirtIndexList(ushort LineID, byte OldIndex, byte NewIndex) 
        {
            if (FirtIndexList.ContainsKey(OldIndex) && FirtIndexList[OldIndex].Contains(LineID))
            {
                FirtIndexList[OldIndex].Remove(LineID);
                if (FirtIndexList[OldIndex].Count == 0)
                {
                    FirtIndexList.Remove(OldIndex);
                }
            }
            if (!FirtIndexList.ContainsKey(NewIndex))
            {
                var List = new List<ushort>();
                List.Add(LineID);
                FirtIndexList.Add(NewIndex, List);
            }
            else
            {
                FirtIndexList[NewIndex].Add(LineID);
            }
        }

        private void UpdateSecundIndexList(ushort LineID, ushort OldIndex, ushort NewIndex)
        {
            if (SecundIndexList.ContainsKey(OldIndex) && SecundIndexList[OldIndex].Contains(LineID))
            {
                SecundIndexList[OldIndex].Remove(LineID);
                if (SecundIndexList[OldIndex].Count == 0)
                {
                    SecundIndexList.Remove(OldIndex);
                }
            }
            if (!SecundIndexList.ContainsKey(NewIndex))
            {
                var List = new List<ushort>();
                List.Add(LineID);
                SecundIndexList.Add(NewIndex, List);
            }
            else
            {
                SecundIndexList[NewIndex].Add(LineID);
            }

        }

        private void RemoveFirtIndexList(ushort LineID, byte OldIndex)
        {
            if (FirtIndexList.ContainsKey(OldIndex) && FirtIndexList[OldIndex].Contains(LineID))
            {
                FirtIndexList[OldIndex].Remove(LineID);
                if (FirtIndexList[OldIndex].Count == 0)
                {
                    FirtIndexList.Remove(OldIndex);
                }
            }

        }

        private void RemoveSecundIndexList(ushort LineID, ushort OldIndex)
        {
            if (SecundIndexList.ContainsKey(OldIndex) && SecundIndexList[OldIndex].Contains(LineID))
            {
                SecundIndexList[OldIndex].Remove(LineID);
                if (SecundIndexList[OldIndex].Count == 0)
                {
                    SecundIndexList.Remove(OldIndex);
                }
            }

        }

        private void AddNewFirtIndexList(ushort LineID, byte NewIndex)
        {
            if (!FirtIndexList.ContainsKey(NewIndex))
            {
                var List = new List<ushort>();
                List.Add(LineID);
                FirtIndexList.Add(NewIndex, List);
            }
            else
            {
                FirtIndexList[NewIndex].Add(LineID);
            }

        }

        private void AddNewSecundIndexList(ushort LineID, ushort NewIndex)
        {
            if (!SecundIndexList.ContainsKey(NewIndex))
            {
                var List = new List<ushort>();
                List.Add(LineID);
                SecundIndexList.Add(NewIndex, List);
            }
            else
            {
                SecundIndexList[NewIndex].Add(LineID);
            }

        }


        #endregion

    }
}


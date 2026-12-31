using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Re4QuadExtremeEditor.src.JSON;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Shaders;
using Re4QuadExtremeEditor.src.Class.ObjMethods;

namespace Re4QuadExtremeEditor.src
{
    /// <summary>
    /// Contem todo o conteudo da modelagem(3d), os conteudos dos arquivos AEV, ESL, ETS e ITA, e as definições dos objetos;
    /// </summary>
    public static class DataBase
    {
        // representa a lista de mapas para serem selecionados
        // poderia carregar na classe SelectRoom, porem deixo aqui para carregar a tradução somente uma vez.
        public static List<RoomInfo> RoomList = new List<RoomInfo>();

        //representa a Room (cenario) selecionada, e a ser renderizada
        public static Room SelectedRoom = null;

        //shaders
        public static IShader ShaderRoom = null;
        public static IShader ShaderObjs = null;
        public static IShader ShaderBoundingBox = null;

        // texturas padrões
        public static int NoTextureIdGL;
        public static int TransparentTextureIdGL;
        public static int SolidTextureIdGL;

        // Opaque white 1x1 texture (alpha = 1.0 everywhere). Used as texture unit 1's default
        // for SMD/UHD room meshes that don't carry their own opacity map, so the alpha channel
        // read by RoomShaderFrag.frag is always 1.0 (fully visible) unless a real opacity map
        // says otherwise — matching NewAge's DataShader.WhiteTexture.Use(TextureUnit.Texture1)
        // default-binding pattern.
        public static int WhiteTextureIdGL;

        // os grupos de objetos presentes no programa
        public static ModelGroup EnemiesModels; // modelos dos inimigos
        public static ModelGroup ItemsModels; // modelos dos itens
        public static ModelGroup EtcModels; // modelos da pasta "etcmodel"
        public static ModelGroup InternalModels; // modelos proprios pra o programa



        // Dicionarios com os ids dos objetos no jogo
        public static Dictionary<ushort, ObjInfo> EnemiesIDs;
        public static Dictionary<ushort, ObjInfo> ItemsIDs;
        public static Dictionary<ushort, ObjInfo> EtcModelIDs;


        // aqui são os objetos que representa os arquivos no programa
        public static FileEnemyEslGroup FileESL;
        public static FileEtcModelEtsGroup FileETS;
        public static FileSpecialGroup FileITA;
        public static FileSpecialGroup FileAEV;
        public static ExtraGroup Extras;
        public static File_DSE_Group FileDSE;
        public static File_CAM_Group FileCAM;
        public static File_EMI_Group FileEMI;
        public static File_SHD_Group FileSHD;
        public static File_Collision_Group FileSAT;
        public static File_Collision_Group FileEAT;
        public static File_SLD_Group FileSLD;
        public static File_SMD_Group FileSMD;
        public static File_OSD_Group FileOSD;
        public static File_ANM_Group FileANM;
        public static File_MDT_Group FileMDT;
        public static File_BLK_Group FileBLK;
        public static File_AVL_Group FileAVL;
        public static File_SMX_Group FileSMX;
        public static File_RTP_Group FileRTP;
        public static File_ESAR_Group FileSAR;
        public static File_ESAR_Group FileEAR;
        public static File_ESE_Group FileESE;
        public static File_FSE_Group FileFSE;
        public static File_LIT_Group FileLIT;
        public static File_EFFBLOB_Group FileEFF;

        //conteudo do treeview
        public static EnemyNodeGroup NodeESL;
        public static EtcModelNodeGroup NodeETS;
        public static SpecialNodeGroup NodeITA;
        public static SpecialNodeGroup NodeAEV;
        public static ExtraNodeGroup NodeEXTRAS;
        public static NewAge_DSE_NodeGroup NodeDSE;
        public static NewAge_EMI_NodeGroup NodeEMI;
        public static NewAge_SHD_NodeGroup NodeSHD;
        public static NewAge_Collision_NodeGroup NodeSAT;
        public static NewAge_Collision_NodeGroup NodeEAT;
        public static NewAge_SLD_NodeGroup NodeSLD;
        public static NewAge_SMD_NodeGroup NodeSMD;
        public static NewAge_OSD_NodeGroup NodeOSD;
        public static NewAge_ANM_NodeGroup NodeANM;
        public static NewAge_MDT_NodeGroup NodeMDT;
        public static NewAge_BLK_NodeGroup NodeBLKConnect;
        public static NewAge_BLK_NodeGroup NodeBLKArea;
        public static NewAge_BLK_NodeGroup NodeBLKVolume;
        public static NewAge_AVL_NodeGroup NodeAVL;
        public static NewAge_SMX_NodeGroup NodeSMX;
        public static NewAge_RTP_NodeGroup NodeRTP;
        public static LeonSpawnNodeGroup NodeLeonSpawn;
        public static NewAge_ESAR_NodeGroup NodeSAR;
        public static NewAge_ESAR_NodeGroup NodeEAR;
        public static NewAge_ESE_NodeGroup NodeESE;
        public static NewAge_FSE_NodeGroup NodeFSE;
        public static NewAge_LIT_Groups_NodeGroup NodeLIT_Groups;
        public static NewAge_LIT_Entrys_NodeGroup NodeLIT_Entrys;
        public static NewAge_EFF_Table0Entry_NodeGroup NodeEFF_Table0;
        public static NewAge_EFF_Table1Entry_NodeGroup NodeEFF_Table1;
        public static NewAge_EFF_Table2Entry_NodeGroup NodeEFF_Table2;
        public static NewAge_EFF_Table3Entry_NodeGroup NodeEFF_Table3;
        public static NewAge_EFF_Table4Entry_NodeGroup NodeEFF_Table4;
        public static NewAge_EFF_Table6Entry_NodeGroup NodeEFF_Table6;
        public static NewAge_CAM_NodeGroup NodeCAM;
        public static NewAge_CAM_Zone_NodeGroup NodeCAM_Zone;
        public static NewAge_EFF_EffectGroup_NodeGroup NodeEFF_Table7_Effect_0;
        public static NewAge_EFF_EffectGroup_NodeGroup NodeEFF_Table8_Effect_1;
        public static NewAge_EFF_EffectEntry_NodeGroup NodeEFF_EffectEntry;
        public static NewAge_EFF_Table9Entry_NodeGroup NodeEFF_Table9;

        // lista de objetos selecionados na treeview
        public static Dictionary<int, TreeNode> SelectedNodes;
        // o ultimo node/objeto selecionado
        public static TreeNode LastSelectNode = null;

        /// <summary>
        /// Per-object "Hide" toggle (the H shortcut in MainForm), independent of the
        /// per-category Globals.RenderXxx toggles (Hide ESL, Hide ETS, etc. in the View menu).
        /// Keyed by TreeNode.GetHashCode(), same convention as SelectedNodes above. Checked by
        /// every RenderXxx()/RenderXxx_ToSelect() pair in TheRender.cs before drawing/making an
        /// object pickable - a hidden object is skipped entirely, not just drawn invisible, so
        /// it also can't be selected by clicking where it would have been.
        /// Not persisted to the save file and not cleared on its own - stays in memory only for
        /// as long as the relevant TreeNode objects do (i.e. until a new file is loaded, which
        /// rebuilds the tree and its nodes from scratch).
        /// </summary>
        public static Dictionary<int, TreeNode> HiddenNodes = new Dictionary<int, TreeNode>();

    }
}

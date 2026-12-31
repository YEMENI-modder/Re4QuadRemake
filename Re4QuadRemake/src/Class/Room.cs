using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Re4QuadExtremeEditor.src.JSON;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using PMD_API;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class.Re4Lit;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Classe que reprenta a estrutura 3d de uma room (não contem seus objetos)
    /// </summary>
    public class Room
    {
        public class MeshData
        {
            // etapa 1;
            // Layout matches NewAge's GLMeshPart.cs vertex buffer exactly: position(3), normal(3),
            // texcoord(2), color-rgba(4) = 12 floats/vertex. Xcar/PMD meshes fill color with
            // (1,1,1,1) and normal is whatever LoadFromXcar already computed; only SMD/UHD meshes
            // (RoomSmdLoader) ever populate a non-white color or a CPU-normalized normal.
            public float[] vertices;
            public uint[] indices;
            public string texturename;

            // Optional opacity/alpha map (SMD/UHD materials only; null for Xcar/PMD rooms).
            // When set, the fragment shader reads alpha from this texture instead of the
            // diffuse texture's own alpha channel, matching NewAge's RoomShaderFrag.frag.
            // This is how baked shadow/darkness meshes (which have an opaque diffuse but a
            // transparent opacity map) get discarded at render time instead of showing as
            // black patches.
            public string alphaTexturename;

            // SMX-driven face culling for this mesh (SMD/UHD only; SmxFaceCulling.FrontAndBack
            // for Xcar/PMD meshes, meaning "no culling", the same default NewAge uses whenever
            // RenderOnlyFrontFace is off - see Room.Render() for how this is actually applied).
            public SmxFaceCulling faceCulling = SmxFaceCulling.FrontAndBack;

            // "Show In game" lighting (Re4Lit). Defaults describe a mesh with no placement info (Xcar/PMD rooms):
            // it is then treated as its own game object, with the origin at the centre of its bounding box.
            public int smxId = -1;                             // SMX_ID of the placement this mesh belongs to, -1 = none
            public int litObjectId = -1;                       // SMD placement index, -1 = unknown
            public bool litHasObjectPos = false;
            public Vector3 litObjectPos;                        // placement origin in game units
            public uint litSelectMask = 0xFFFFFFFFu;            // SMX LightSwitch
            public uint litSmxFlags = 0;                        // SMX Flags (IgnorePointLights / IgnoreFlashLight)
            public Vector3 litMaterial = Vector3.One;           // SMX colour

            // SMX motion (View > SMX Options > Enable Swing And rot And Tex movement). Filled by CopySmxMotion.
            public Vector3 litObjectAngle;                      // initial rotation of the placement (radians), the motion starts from it
            public byte smxMode;                                // 0 = none, 1 = rotate, 2 = swing
            public float smxTexU, smxTexV;                      // texture scroll speed
            public Vector3 smxRotSpeed;                         // mode 1
            public float[] smxSwing;                            // mode 2 (13 floats) or null

            /// <summary>True when the SMX record of this mesh moves something (rotation, swing or texture scroll).</summary>
            public bool HasSmxMotion
            {
                get
                {
                    if (smxTexU != 0f || smxTexV != 0f) { return true; }
                    if (!litHasObjectPos) { return false; }   // rotation and swing turn around the object origin
                    if (smxMode == 1 && (smxRotSpeed.X != 0f || smxRotSpeed.Y != 0f || smxRotSpeed.Z != 0f)) { return true; }
                    return smxMode == 2 && smxSwing != null;
                }
            }

            // ANM motions on FIRST_CHILD: the first bone of the BIN
            public bool hasPart;                                // the BIN has bones
            public Vector3 partPosition;                        // of the bone inside the model, BIN units
            public Vector3 partScale = Vector3.One;             // scale of the placement
            public float[] partWeights;                         // how much of each vertex hangs on that bone (0..1), null = all of them fully
            public int partBufferObject;                        // VBO of partWeights, 0 = none

            // etapa 2;
            public int vertexBufferObject; // vertices  VBO
            public int elementBufferObject; // indices  EBO
            public int vertexArrayObject; // VAO
        }

        /// <summary>Copies the motion data of an SMX record into a mesh (used when the room loads and when SMX records are edited).</summary>
        public static void CopySmxMotion(MeshData m, SmxEntry e)
        {
            m.smxMode = e.Mode;
            m.smxTexU = e.TexMoveU;
            m.smxTexV = e.TexMoveV;
            m.smxRotSpeed = e.RotationSpeed;
            m.smxSwing = e.Swing;
        }

        // todas as meshs
        private List<MeshData> meshes;

        /// <summary>SMD object poses of this room (key = SmxID / WorkNo), used by LIT lights with Parent 02. Null when no SMD is loaded.</summary>
        public Dictionary<int, SmdObjectPose> SmdObjectPoses;
        //todas as imagens
        // nome da imagem, conteudo
        private Dictionary<string, Bitmap> textures;
        // nome da imagem, id no GL
        private Dictionary<string, int> texturesGL;

        public RoomInfo GetRoomInfo { get; }

        /// <summary>
        /// Which source this room's model was loaded from (Xcar/Smd/SmdData/Smd0000).
        /// Saved into the .re4qrp project file so re-opening the project reloads the
        /// same source automatically, instead of always defaulting back to Xcar.
        /// </summary>
        public Enums.RoomModelLoadSource ModelSource { get; private set; }

        const float ExtraScale = 10f;

        /// <summary>
        /// Matches NewAge's RoomSelectedObj.RenderOnlyFrontFace exactly: a global toggle,
        /// defaulting to false (no face culling at all — CullFace(FrontAndBack) + Disable),
        /// which the UI can flip on to actually apply each mesh's SMX-derived FaceCulling value.
        /// This is NewAge's real default behavior, not a simplification: SMX's FaceCulling data
        /// is loaded either way, but only actually affects the draw when this is true.
        /// </summary>
        public static bool RenderOnlyFrontFace = false;

        /// <summary>
        /// Matches NewAge's RoomSelectedObj.RenderVertexColor: a global toggle for the
        /// EnableVertexColors shader uniform, which gates whether matColor/per-vertex color
        /// (RGBA baked into the BIN's Vertex_Color_Array) get multiplied into the final result at
        /// all. Defaults to true here (unlike RenderOnlyFrontFace's false default) since this
        /// editor has no exposed UI toggle for it yet, and leaving it on has no visible effect on
        /// rooms that don't actually carry vertex colors (they're always (1,1,1,1) - a no-op
        /// multiply) - so "on" is the safer default until a UI toggle is added.
        /// </summary>
        public static bool RenderVertexColor = true;

        public Room(RoomInfo roomInfo) : this(roomInfo, Enums.RoomModelLoadSource.Xcar)
        {
        }

        public Room(RoomInfo roomInfo, Enums.RoomModelLoadSource modelSource)
        {
            GetRoomInfo = roomInfo;
            ModelSource = modelSource;

            meshes = new List<MeshData>();
            textures = new Dictionary<string, Bitmap>();
            texturesGL = new Dictionary<string, int>();

            if (modelSource == Enums.RoomModelLoadSource.None)
            {
                // don't load any mesh/texture at all
            }
            else if (modelSource == Enums.RoomModelLoadSource.Smd
                || modelSource == Enums.RoomModelLoadSource.SmdData
                || modelSource == Enums.RoomModelLoadSource.Smd0000
                || modelSource == Enums.RoomModelLoadSource.SmdStageRaz0r
                || modelSource == Enums.RoomModelLoadSource.SmdSideLoadPlayer7z)
            {
                LoadFromSmd(roomInfo, modelSource);
            }
            else
            {
                LoadFromXcar(roomInfo);
            }

            UploadToGL();
        }

        /// <summary>
        /// Loads meshes/textures from a .SMD file ("Load from SMD" / "Load from Smd (Data)" /
        /// "Load from SMD (0000)"), automatically pulling matching ImagePackHD textures.
        /// </summary>
        // size and date of the SMD/SMX/PACK files this room was built from (null = not an SMD source)
        private string sourceFingerprint;

        /// <summary>True when the files on disk differ from the ones this room was loaded from.</summary>
        public bool SourceFilesChanged()
        {
            return sourceFingerprint != null && sourceFingerprint != ComputeFingerprint(GetRoomInfo, ModelSource);
        }

        private static string ComputeFingerprint(RoomInfo roomInfo, Enums.RoomModelLoadSource modelSource)
        {
            string dir = Globals.DirectoryUHDRE4;
            string key = roomInfo.RoomKey;
            string smdPath =
                modelSource == Enums.RoomModelLoadSource.SmdData ? RoomModelPaths.ResolveSmdDataPath(dir, key) :
                modelSource == Enums.RoomModelLoadSource.Smd0000 ? RoomModelPaths.ResolveSmd0000Path(dir, key) :
                modelSource == Enums.RoomModelLoadSource.SmdStageRaz0r ? RoomModelPaths.ResolveSmdStageRaz0rPath(dir, key) :
                modelSource == Enums.RoomModelLoadSource.SmdSideLoadPlayer7z ? RoomModelPaths.ResolveSmdSideLoadPlayer7zPath(dir, key) :
                RoomModelPaths.ResolveSmdPath(dir, key);

            var result = new System.Text.StringBuilder();
            string[] paths = { smdPath, RoomModelPaths.ResolveSmxPath(dir, key, modelSource), RoomModelPaths.ResolveImagePackHDPath(dir, key) };
            foreach (string path in paths)
            {
                result.Append(path).Append('|');
                try
                {
                    if (!string.IsNullOrEmpty(path) && System.IO.File.Exists(path)) result.Append(GameFile.Stamp(path));
                }
                catch (Exception)
                {
                    // unreadable file: use a unique value so the room is reloaded
                    result.Append(Guid.NewGuid());
                }
                result.Append(';');
            }
            return result.ToString();
        }

        private void LoadFromSmd(RoomInfo roomInfo, Enums.RoomModelLoadSource modelSource)
        {
            // taken before reading, so a file changed during the load is detected next time
            PackFiles.SetRoom(roomInfo.RoomKey);
            sourceFingerprint = ComputeFingerprint(roomInfo, modelSource);

            string smdPath;
            if (modelSource == Enums.RoomModelLoadSource.SmdData)
            {
                smdPath = RoomModelPaths.ResolveSmdDataPath(Globals.DirectoryUHDRE4, roomInfo.RoomKey);
            }
            else if (modelSource == Enums.RoomModelLoadSource.Smd0000)
            {
                smdPath = RoomModelPaths.ResolveSmd0000Path(Globals.DirectoryUHDRE4, roomInfo.RoomKey);
            }
            else if (modelSource == Enums.RoomModelLoadSource.SmdStageRaz0r)
            {
                smdPath = RoomModelPaths.ResolveSmdStageRaz0rPath(Globals.DirectoryUHDRE4, roomInfo.RoomKey);
            }
            else if (modelSource == Enums.RoomModelLoadSource.SmdSideLoadPlayer7z)
            {
                smdPath = RoomModelPaths.ResolveSmdSideLoadPlayer7zPath(Globals.DirectoryUHDRE4, roomInfo.RoomKey);
            }
            else
            {
                smdPath = RoomModelPaths.ResolveSmdPath(Globals.DirectoryUHDRE4, roomInfo.RoomKey);
            }

            string packPath = RoomModelPaths.ResolveImagePackHDPath(Globals.DirectoryUHDRE4, roomInfo.RoomKey);
            string smxPath = RoomModelPaths.ResolveSmxPath(Globals.DirectoryUHDRE4, roomInfo.RoomKey, modelSource);
            LoadedSmxPath = smxPath;

            if (string.IsNullOrEmpty(smdPath))
            {
                string notFoundMsg = RoomModelPaths.BuildSmdNotFoundMessage(Globals.DirectoryUHDRE4, roomInfo.RoomKey, modelSource);
                MessageBox.Show(
                    notFoundMsg,
                    Re4QuadExtremeEditor.src.Lang.GetText(Enums.eLang.MessageBoxSmdNotFoundTitle),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            List<MeshData> smdMeshes;
            Dictionary<string, Bitmap> smdTextures;

            try
            {
                // smxPath may be null/missing — RoomSmdLoader.Load treats that as "no SMX" and
                // falls back to neutral per-mesh defaults (see its class-level comment).
                RoomSmdLoader.Load(smdPath, packPath, smxPath, out smdMeshes, out smdTextures);
                SmdObjectPoses = RoomSmdLoader.LastObjectPoses;
            }
            catch (Exception)
            {
                return;
            }

            meshes.AddRange(smdMeshes);
            foreach (var kv in smdTextures)
            {
                if (!textures.ContainsKey(kv.Key))
                {
                    textures.Add(kv.Key, kv.Value);
                }
            }
        }

        /// <summary>
        /// Loads meshes/textures from Xcar/PMD room files (the editor's original/default pipeline).
        /// </summary>
        private void LoadFromXcar(RoomInfo roomInfo)
        {

            for (int iJson = 0; iJson < roomInfo.RoomJsonFiles.Length; iJson++)
            {
                // obtem o caminho completo
                string JsonPath = Consts.RoomJsonFilesDiretory + roomInfo.RoomJsonFiles[iJson];

                //verifica se ele existe
                if (File.Exists(JsonPath))
                {
                    Dictionary<string, PMD> pmds = new Dictionary<string, PMD>();

                    // obtem o RoomJson class
                    RoomJson rj = new RoomJson(null);
                    try { rj = RoomJsonFile.parseRoomJson(JsonPath); } catch (Exception) { }

                    // obtem o caminho completo do diretorio dos arquivos PMD
                    string PmdDiretory = Globals.xscrDiretory + rj.RoomFolder;

                    // verifica se o diretorio dos arquivos PMD existe
                    if (Directory.Exists(PmdDiretory))
                    {
                        // lista de pmds
                        for (int ipmd = 0; ipmd < rj.PmdList.Count; ipmd++)
                        {
                            string PmdPath = PmdDiretory + rj.PmdList[ipmd];

                            if (File.Exists(PmdPath))
                            {
                                try
                                {
                                    pmds.Add(rj.PmdList[ipmd], PmdDecoder.GetPMD(PmdPath));
                                }
                                catch (Exception)
                                {
                                }
                            }
                        }

                        var PmdKeys = pmds.Keys.ToArray();

                        // parte das texturas
                        HashSet<string> TGAs = new HashSet<string>();
                        for (int i = 0; i < PmdKeys.Length; i++)
                        {
                            for (int it = 0; it < pmds[PmdKeys[i]].TextureNames.Length; it++)
                            {
                                if (!rj.BlackListTextures.Contains(pmds[PmdKeys[i]].TextureNames[it]))
                                {
                                    TGAs.Add(pmds[PmdKeys[i]].TextureNames[it]);
                                }
                            }
                        }

                        var TGAnames = TGAs.ToArray();
                        for (int i = 0; i < TGAnames.Length; i++)
                        {
                            string TgaPath = PmdDiretory + TGAnames[i];
                            if (File.Exists(TgaPath))
                            {
                                try
                                {
                                    TGASharpLib.TGA nTGA = new TGASharpLib.TGA(TgaPath);
                                    if (!textures.ContainsKey(TGAnames[i]))
                                    {
                                        textures.Add(TGAnames[i], nTGA.ToBitmap());
                                    }
                                }
                                catch (Exception)
                                {
                                }
                            }
                        }

                        // convert

                        for (int ipmd = 0; ipmd < PmdKeys.Length; ipmd++)
                        {
                            string Pmdname = PmdKeys[ipmd];

                            FixPmd fix = new FixPmd(new Vector3(0, 0, 0), new Vector3(0, 0, 0), new Vector3(1, 1, 1));
                            var rx = Matrix4.CreateRotationX(fix.Rotation.X);
                            var ry = Matrix4.CreateRotationY(fix.Rotation.Y);
                            var rz = Matrix4.CreateRotationZ(fix.Rotation.Z);

                            if (rj.FixPmds.ContainsKey(Pmdname))
                            {
                                fix = rj.FixPmds[Pmdname];
                                rx = Matrix4.CreateRotationX(fix.Rotation.X);
                                ry = Matrix4.CreateRotationY(fix.Rotation.Y);
                                rz = Matrix4.CreateRotationZ(fix.Rotation.Z);
                            }

                            for (int iN = 0; iN < pmds[Pmdname].Nodes.Length; iN++)
                            {
                                for (int iM = 0; iM < pmds[Pmdname].Nodes[iN].Meshs.Length; iM++)
                                {
                                    float[] vertices = new float[pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs.Length * 12];
                                    uint[] indices = pmds[Pmdname].Nodes[iN].Meshs[iM].Orders;

                                    int vOffset = 0;
                                    for (int iv = 0; iv < pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs.Length; iv++)
                                    {

                                        var point = new Vector4(pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].x, pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].y, pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].z, 1);
                                        point = point * rx * ry * rz;

                                        int iS = pmds[Pmdname].Nodes[iN].SkeletonIndex;

                                        vertices[vOffset + 0] = (point.X
                                            * pmds[Pmdname].Skeleton[iS][0]
                                            * fix.Scale.X
                                            + pmds[Pmdname].Skeleton[iS][7]
                                            + fix.Position.X)
                                            * ExtraScale;
                                        vertices[vOffset + 1] = (point.Y
                                            * pmds[Pmdname].Skeleton[iS][1]
                                            * fix.Scale.Y
                                            + pmds[Pmdname].Skeleton[iS][8]
                                            + fix.Position.Y)
                                            * ExtraScale;
                                        vertices[vOffset + 2] = (point.Z
                                            * pmds[Pmdname].Skeleton[iS][2]
                                            * fix.Scale.Z
                                            + pmds[Pmdname].Skeleton[iS][9]
                                            + fix.Position.Z)
                                            * ExtraScale;
                                        // normal (indices 3,4,5) left at (0,0,0): Xcar/PMD has no normal data, and a zero
                                        // normal makes the shader's NormalIsZero check fall back to unlit ambient-only
                                        // rendering, i.e. exactly how Xcar/PMD rooms already looked before lighting existed.
                                        vertices[vOffset + 6] = pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].tu;
                                        vertices[vOffset + 7] = pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].tv;
                                        // color (indices 8,9,10,11): always opaque white for Xcar/PMD (no vertex-color concept)
                                        vertices[vOffset + 8] = 1f;
                                        vertices[vOffset + 9] = 1f;
                                        vertices[vOffset + 10] = 1f;
                                        vertices[vOffset + 11] = 1f;
                                        vOffset += 12;
                                    }

                                    MeshData m = new MeshData();
                                    m.vertices = vertices;
                                    m.indices = indices;
                                    m.texturename = null;
                                    if (textures.ContainsKey(pmds[Pmdname].TextureNames[pmds[Pmdname].Nodes[iN].Meshs[iM].TextureIndex]))
                                    {
                                        m.texturename = pmds[Pmdname].TextureNames[pmds[Pmdname].Nodes[iN].Meshs[iM].TextureIndex];
                                    }
                                    if (rj.BlackListTextures.Contains(pmds[Pmdname].TextureNames[pmds[Pmdname].Nodes[iN].Meshs[iM].TextureIndex]) 
                                        || pmds[Pmdname].TextureNames[pmds[Pmdname].Nodes[iN].Meshs[iM].TextureIndex].Length == 0)
                                    {
                                        m.texturename = Consts.TransparentTextureName;
                                    }
                                    meshes.Add(m);
                                }

                            }
                        }

                    }

                }

            }

        }

        /// <summary>
        /// Uploads all currently-loaded meshes/textures to OpenGL. Shared by both the Xcar and
        /// SMD loading paths so GL buffer setup only lives in one place.
        /// </summary>
        private void UploadToGL()
        {
            // carrega para o GL
            var textureNames = textures.Keys.ToArray();
            for (int i = 0; i < textureNames.Length; i++)
            {
                texturesGL.Add(textureNames[i], Texture.GetTextureIdGLSmooth(textures[textureNames[i]]));
                textures[textureNames[i]].Dispose(); // the GPU has its own copy
            }
            textures.Clear();

            DataBase.ShaderRoom.Use();
            int vertexLocation = DataBase.ShaderRoom.GetAttribLocation("aPosition");
            int normalLocation = DataBase.ShaderRoom.GetAttribLocation("aNormal");
            int texCoordLocation = DataBase.ShaderRoom.GetAttribLocation("aTexCoord");
            int colorLocation = DataBase.ShaderRoom.GetAttribLocation("aColor");


            for (int i = 0; i < meshes.Count; i++)
            {
                if (!Globals.UseOldGL)
                {
                    meshes[i].vertexArrayObject = GL.GenVertexArray();
                    GL.BindVertexArray(meshes[i].vertexArrayObject);
                }
             
                meshes[i].vertexBufferObject = GL.GenBuffer();
                GL.BindBuffer(BufferTarget.ArrayBuffer, meshes[i].vertexBufferObject);
                GL.BufferData(BufferTarget.ArrayBuffer, meshes[i].vertices.Length * sizeof(float), meshes[i].vertices, BufferUsageHint.StaticDraw);

                meshes[i].elementBufferObject = GL.GenBuffer();
                GL.BindBuffer(BufferTarget.ElementArrayBuffer, meshes[i].elementBufferObject);
                GL.BufferData(BufferTarget.ElementArrayBuffer, meshes[i].indices.Length * sizeof(uint), meshes[i].indices, BufferUsageHint.StaticDraw);

                if (!Globals.UseOldGL)
                {
                    //aPosition
                    GL.EnableVertexAttribArray(vertexLocation);
                    GL.VertexAttribPointer(vertexLocation, 3, VertexAttribPointerType.Float, false, 12 * sizeof(float), 0);

                    //aNormal (world-space normal, already rotated+normalized on the CPU; see RoomSmdLoader.cs)
                    if (normalLocation >= 0)
                    {
                        GL.EnableVertexAttribArray(normalLocation);
                        GL.VertexAttribPointer(normalLocation, 3, VertexAttribPointerType.Float, false, 12 * sizeof(float), 3 * sizeof(float));
                    }

                    //aTexCoord
                    GL.EnableVertexAttribArray(texCoordLocation);
                    GL.VertexAttribPointer(texCoordLocation, 2, VertexAttribPointerType.Float, false, 12 * sizeof(float), 6 * sizeof(float));

                    //aColor (per-vertex RGBA color; see RoomSmdLoader.cs class comment)
                    if (colorLocation >= 0)
                    {
                        GL.EnableVertexAttribArray(colorLocation);
                        GL.VertexAttribPointer(colorLocation, 4, VertexAttribPointerType.Float, false, 12 * sizeof(float), 8 * sizeof(float));
                    }

                    if (meshes[i].partWeights != null)
                    {
                        meshes[i].partBufferObject = GL.GenBuffer();
                        GL.BindBuffer(BufferTarget.ArrayBuffer, meshes[i].partBufferObject);
                        GL.BufferData(BufferTarget.ArrayBuffer, meshes[i].partWeights.Length * sizeof(float), meshes[i].partWeights, BufferUsageHint.StaticDraw);
                        GL.EnableVertexAttribArray(PartWeightLocation);
                        GL.VertexAttribPointer(PartWeightLocation, 1, VertexAttribPointerType.Float, false, sizeof(float), 0);
                        GL.BindBuffer(BufferTarget.ArrayBuffer, meshes[i].vertexBufferObject);
                    }
                }
            }

            if (!Globals.UseOldGL) GL.BindVertexArray(0);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);

        }

        public void ClearGL()
        {
            if (Map.OpenMaps.IsWaiting(this)) return;
            
            for (int i = 0; i < meshes.Count; i++)
            {
                if (!Globals.UseOldGL)
                {
                    GL.DeleteVertexArray(meshes[i].vertexArrayObject);
                }

                GL.DeleteBuffer(meshes[i].vertexBufferObject);
                GL.DeleteBuffer(meshes[i].elementBufferObject);
                if (meshes[i].partBufferObject != 0) { GL.DeleteBuffer(meshes[i].partBufferObject); meshes[i].partBufferObject = 0; }

            }

            foreach (var item in texturesGL)
            {
                GL.DeleteTexture(item.Value);
            }
            
            litApplied = false;
            litSignature = 0;
            litFogType = 0;
            InGameFogActive = false;
            meshes.Clear();
            textures.Clear();
            texturesGL.Clear();
        }


        #region SMX (live edit from the SMX editor)

        /// <summary>Path of the .SMX file this room was loaded with (null = none found).</summary>
        public string LoadedSmxPath { get; private set; }

        private int smxStamp = 0;            // bumped every time SMX records are applied
        private int litSmxStampBaked = -1;   // value of smxStamp used by the last lighting bake

        /// <summary>
        /// Applies edited SMX records to the meshes that are already loaded: face culling, LIT light select mask (LightSwitch) and
        /// material colour. The lighting of "Show In game" is baked again on the next frame. Draw order (OpacityHierarchy /
        /// AlphaHierarchy) is decided when the room loads, so it needs the room to be opened again.
        /// </summary>
        public void ApplySmxEntries(Dictionary<int, SmxEntry> entries)
        {
            for (int i = 0; i < meshes.Count; i++)
            {
                MeshData m = meshes[i];
                if (m.smxId < 0) { continue; }
                SmxEntry e;
                if (!entries.TryGetValue(m.smxId, out e) || e == null) { e = new SmxEntry(); }
                m.faceCulling = e.FaceCulling;
                m.litSelectMask = e.LightSwitch;
                m.litSmxFlags = e.Flags;
                m.litMaterial = new Vector3(e.SmxColor.X, e.SmxColor.Y, e.SmxColor.Z);
                CopySmxMotion(m, e);
            }
            smxStamp++;
        }

        /// <summary>Number of room objects (SMD placements) that use the given SMX_ID.</summary>
        public int CountObjectsUsingSmx(int smxId)
        {
            HashSet<int> objects = new HashSet<int>();
            for (int i = 0; i < meshes.Count; i++)
            {
                if (meshes[i].smxId == smxId) { objects.Add(meshes[i].litObjectId); }
            }
            return objects.Count;
        }

        /// <summary>
        /// Position (GL units) of the first room object (lowest SMD placement index) that uses the given SMX_ID.
        /// Used by the camera (Orbit / Auto Move) when an SMX record is selected in the Tree.
        /// </summary>
        public bool TryGetSmxPosition(int smxId, out Vector3 position)
        {
            position = Vector3.Zero;
            int best = int.MaxValue;
            for (int i = 0; i < meshes.Count; i++)
            {
                if (meshes[i].smxId != smxId || !meshes[i].litHasObjectPos) { continue; }
                if (meshes[i].litObjectId < best)
                {
                    best = meshes[i].litObjectId;
                    position = new Vector3(meshes[i].litObjectPos.X / 100f, meshes[i].litObjectPos.Y / 100f, meshes[i].litObjectPos.Z / 100f);
                }
            }
            return best != int.MaxValue;
        }

        /// <summary>
        /// Adds to outVerts (x,y,z per point, GL units, two points per line) the 12 edges of the bounding box of every room
        /// object (SMD placement) that uses the given SMX_ID. Uses the meshes as loaded (initial pose; the SMX motion preview
        /// is not followed). Returns the number of boxes.
        /// </summary>
        public int AppendSmxBoundsLines(int smxId, List<float> outVerts)
        {
            Dictionary<int, float[]> boxes = new Dictionary<int, float[]>();
            Dictionary<int, MeshData> owners = new Dictionary<int, MeshData>();
            for (int i = 0; i < meshes.Count; i++)
            {
                MeshData m = meshes[i];
                if (m.smxId != smxId || m.vertices == null) { continue; }
                float[] b;
                if (!boxes.TryGetValue(m.litObjectId, out b))
                {
                    b = new float[] { float.MaxValue, float.MaxValue, float.MaxValue, float.MinValue, float.MinValue, float.MinValue };
                    boxes[m.litObjectId] = b;
                    owners[m.litObjectId] = m;
                }
                float[] v = m.vertices;
                for (int k = 0; k + 2 < v.Length; k += 12)   // 12 floats per vertex, position first
                {
                    if (v[k] < b[0]) b[0] = v[k];         if (v[k] > b[3]) b[3] = v[k];
                    if (v[k + 1] < b[1]) b[1] = v[k + 1]; if (v[k + 1] > b[4]) b[4] = v[k + 1];
                    if (v[k + 2] < b[2]) b[2] = v[k + 2]; if (v[k + 2] > b[5]) b[5] = v[k + 2];
                }
            }
            int count = 0;
            foreach (KeyValuePair<int, float[]> box in boxes)
            {
                float[] b = box.Value;
                if (b[0] > b[3]) { continue; }   // no vertex
                int first = outVerts.Count;
                float[] x = { b[0], b[3] }, y = { b[1], b[4] }, z = { b[2], b[5] };
                for (int a = 0; a < 2; a++)
                {
                    for (int c = 0; c < 2; c++)
                    {
                        outVerts.AddRange(new float[] { x[0], y[a], z[c], x[1], y[a], z[c] });   // edges along X
                        outVerts.AddRange(new float[] { x[a], y[0], z[c], x[a], y[1], z[c] });   // edges along Y
                        outVerts.AddRange(new float[] { x[a], y[c], z[0], x[a], y[c], z[1] });   // edges along Z
                    }
                }

                // the box turns and moves with the object (SMX motion, ANM)
                Matrix4 rotation; Vector3 offset;
                if (MotionOf(owners[box.Key], out rotation, out offset))
                {
                    for (int k = first; k < outVerts.Count; k += 3)
                    {
                        Vector3 p = Vector3.TransformVector(new Vector3(outVerts[k], outVerts[k + 1], outVerts[k + 2]), rotation) + offset;
                        outVerts[k] = p.X; outVerts[k + 1] = p.Y; outVerts[k + 2] = p.Z;
                    }
                }
                count++;
            }
            return count;
        }

        #endregion

        #region Show In Game lighting (Re4Lit)

        // State of the "View > Light Options > Show In game" bake of this room.
        private bool litApplied = false;     // the GL vertex buffers currently hold lit colours
        private ulong litSignature = 0;      // signature of the LIT group that was baked
        private bool litHadNoData = false;   // option is on but there was no LIT data to bake
        private bool litAnimatedBaked = false; // the last bake used animated lights (Flicker / Wave / ... preview)
        // fog of the baked LIT group, sent to the room shader every frame while the lighting is applied
        private int litFogType = 0;
        private float litFogStart = 0f, litFogEnd = 0f;
        private Vector3 litFogColor = Vector3.Zero;
        /// <summary>True while the in-game fog is active: the viewport background is then cleared with the fog colour, as the game does.</summary>
        public static bool InGameFogActive = false;
        public static System.Drawing.Color InGameFogClearColor = System.Drawing.Color.Black;

        /// <summary>True while the room is drawn with the in-game LIT lighting (forces vertex colours on in the shader).</summary>
        public bool InGameLightingActive { get { return litApplied; } }

        /// <summary>
        /// Keeps the room's vertex colours in sync with Globals.LightShowInGame. Called at the start of Render().
        /// The lighting is computed per vertex on the CPU (the same way the GameCube/GX hardware does it) and
        /// written into the colour attribute of every mesh, so the original room shader is not touched.
        /// </summary>
        private void UpdateInGameLighting()
        {
            if (Globals.UseOldGL) { return; }

            if (!Globals.LightShowInGame)
            {
                if (litApplied) { RestoreOriginalVertexColors(); }
                litHadNoData = false;
                return;
            }

            ulong signature;
            int groupOrderId;
            LitCut cut = LitSceneBuilder.BuildCurrentCut(out signature, out groupOrderId);

            if (cut == null)
            {
                // no usable LIT file loaded: show the normal room
                if (litApplied) { RestoreOriginalVertexColors(); }
                litHadNoData = true;
                return;
            }

            // Light attributes (Flicker, Wave, Spot Rotate, Fade, Shine): played at 30 ticks per second on copies of the lights.
            bool animated = Globals.LightAnimate && Re4Lit.LitAnimator.HasAnimated(cut);
            bool stepped = false;
            if (animated) { cut = Re4Lit.LitAnimator.Step(cut, signature, out stepped); }
            else if (litAnimatedBaked) { Re4Lit.LitAnimator.Reset(); }

            if (litApplied && !litHadNoData && signature == litSignature && litSmxStampBaked == smxStamp
                && !stepped && litAnimatedBaked == animated) { return; } // already up to date

            List<LitMeshInput> inputs = new List<LitMeshInput>(meshes.Count);
            List<int> inputMesh = new List<int>(meshes.Count);
            for (int i = 0; i < meshes.Count; i++)
            {
                if (meshes[i].vertices == null || meshes[i].vertices.Length == 0) { continue; }
                LitMeshInput input = new LitMeshInput();
                input.Vertices = meshes[i].vertices;
                input.ObjectId = meshes[i].litObjectId;
                input.HasObjectPos = meshes[i].litHasObjectPos;
                input.PX = meshes[i].litObjectPos.X; input.PY = meshes[i].litObjectPos.Y; input.PZ = meshes[i].litObjectPos.Z;
                input.SelectMask = meshes[i].litSelectMask;
                input.SmxFlags = meshes[i].litSmxFlags;
                input.MatR = meshes[i].litMaterial.X; input.MatG = meshes[i].litMaterial.Y; input.MatB = meshes[i].litMaterial.Z;
                inputs.Add(input);
                inputMesh.Add(i);
            }

            // pure animation step (same LIT group, same SMX state): meshes whose lighting did not change are skipped
            bool animationStepOnly = litApplied && !litHadNoData && signature == litSignature && litSmxStampBaked == smxStamp && litAnimatedBaked == animated;
            float[][] lit = LitRoomBaker.Bake(cut, inputs, !animationStepOnly);
            for (int k = 0; k < inputs.Count; k++)
            {
                if (lit[k] == null) { continue; }
                UploadVertices(meshes[inputMesh[k]], lit[k]);
            }
            if (!animated) { DevLog.Replace(DevLog.Lit, LitRoomBaker.LastLog); }
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);

            litApplied = true;
            litAnimatedBaked = animated;
            litSignature = signature;
            litSmxStampBaked = smxStamp;
            litHadNoData = false;
            litFogType = cut.Env.FogType;
            litFogStart = cut.Env.FogStart;
            litFogEnd = cut.Env.FogEnd;
            litFogColor = new Vector3(cut.Env.FogR / 255f, cut.Env.FogG / 255f, cut.Env.FogB / 255f);
            InGameFogActive = litFogType != 0;
            InGameFogClearColor = System.Drawing.Color.FromArgb(cut.Env.FogR, cut.Env.FogG, cut.Env.FogB);
        }

        private void RestoreOriginalVertexColors()
        {
            for (int i = 0; i < meshes.Count; i++)
            {
                if (meshes[i].vertices == null || meshes[i].vertices.Length == 0) { continue; }
                UploadVertices(meshes[i], meshes[i].vertices);
            }
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
            litApplied = false;
            litSignature = 0;
            litFogType = 0;
            InGameFogActive = false;
        }

        // meshes[i].vertices (the CPU copy used by DropToGround etc.) is never modified: only the GL buffer changes.
        private static void UploadVertices(MeshData mesh, float[] data)
        {
            GL.BindBuffer(BufferTarget.ArrayBuffer, mesh.vertexBufferObject);
            int bytes = data.Length * sizeof(float);
            int size;
            GL.GetBufferParameter(BufferTarget.ArrayBuffer, BufferParameterName.BufferSize, out size);
            if (size == bytes) { GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, (IntPtr)bytes, data); }   // no reallocation
            else { GL.BufferData(BufferTarget.ArrayBuffer, bytes, data, BufferUsageHint.StaticDraw); }
        }

        #endregion

        private static readonly System.Diagnostics.Stopwatch smxClock = System.Diagnostics.Stopwatch.StartNew();
        private const double SmxMotionFps = 30.0;

        // the room reads its SMX for the light and transparency even when it is not opened, but nothing moves until it is
        private static bool SmxMotionOn { get { return Globals.SmxEnableMotion && DataBase.FileSMX != null; } }
        private static double frameFrames;   // SMX time of the picture that is being drawn

        // cObjScr::moveRotate / moveSwingRot and the texture scroll of the model (texanm_info), same formulas as the game
        private static Matrix4 SmxMotionRotation(MeshData m, double frames)
        {
            const double TwoPi = Math.PI * 2.0;
            Vector3 init = m.litObjectAngle;
            Vector3 anim = init;

            if (m.smxMode == 1)
            {
                // angle += speed * deltaTime every frame
                anim = new Vector3(
                    init.X + (float)((m.smxRotSpeed.X * frames) % TwoPi),
                    init.Y + (float)((m.smxRotSpeed.Y * frames) % TwoPi),
                    init.Z + (float)((m.smxRotSpeed.Z * frames) % TwoPi));
            }
            else if (m.smxMode == 2 && m.smxSwing != null && m.smxSwing.Length >= 13)
            {
                // angle = sin(time * speed + start) * range + initial angle, time starts at Swing3
                float[] s = m.smxSwing;
                double t = s[3] + frames;
                anim = new Vector3(
                    init.X + (float)(Math.Sin(t * s[6] + s[4]) * s[5]),
                    init.Y + (float)(Math.Sin(t * s[9] + s[7]) * s[8]),
                    init.Z + (float)(Math.Sin(t * s[2] + s[0]) * s[1]));
            }

            // vertices are already placed in the world with the initial rotation: undo it, apply the animated one
            Matrix4 initRot = Matrix4.CreateRotationX(init.X) * Matrix4.CreateRotationY(init.Y) * Matrix4.CreateRotationZ(init.Z);
            Matrix4 animRot = Matrix4.CreateRotationX(anim.X) * Matrix4.CreateRotationY(anim.Y) * Matrix4.CreateRotationZ(anim.Z);
            return Matrix4.Transpose(initRot) * animRot;
        }

        private static Vector3 SmxPivot(MeshData m) { return m.litObjectPos / 100f; }

        private const int PartWeightLocation = 4; // aPart in RoomShaderVert.vert

        /// <summary>AnmPlayer: rotation around the pivot (the object origin, or its first bone) and the way it moved, in editor units.</summary>
        private static void AnmMotion(MeshData m, out Matrix4 rotation, out Vector3 pivot, out Vector3 move)
        {
            if (AnmPlayer.OnFirstChild) { AnmPartMotion(m, out rotation, out pivot, out move); return; }
            pivot = SmxPivot(m);
            Vector3 angles = AnmPlayer.HasStart ? AnmPlayer.StartAngles : m.litObjectAngle;
            Vector3 position = AnmPlayer.HasStart ? AnmPlayer.StartPosition : m.litObjectPos;
            angles += AnmPlayer.Current.Rotate;
            Vector3 own = m.litObjectAngle;
            Matrix4 ownRot = Matrix4.CreateRotationX(own.X) * Matrix4.CreateRotationY(own.Y) * Matrix4.CreateRotationZ(own.Z);
            rotation = Matrix4.Transpose(ownRot) * Matrix4.CreateRotationX(angles.X) * Matrix4.CreateRotationY(angles.Y) * Matrix4.CreateRotationZ(angles.Z);
            move = (position + AnmPlayer.Current.Move - m.litObjectPos) / 100f;
        }

        /// <summary>
        /// The bone turns inside the model, but the vertices are placed in the room already: the placement (scale, rotation) is undone,
        /// the bone turned and the placement done again. In the BIN the bone has no angle of its own.
        /// </summary>
        private static void AnmPartMotion(MeshData m, out Matrix4 rotation, out Vector3 pivot, out Vector3 move)
        {
            Vector3 s = m.partScale;
            Vector3 angles = AnmPlayer.Current.Rotate, way = AnmPlayer.Current.Move;
            if (AnmPlayer.HasStart) { angles += AnmPlayer.StartAngles; way += AnmPlayer.StartPosition - m.partPosition; }
            Matrix4 own = SmdMotion.Rotation(m.litObjectAngle), place = Matrix4.CreateScale(s) * own;
            rotation = Matrix4.Transpose(own) * Matrix4.CreateScale(1f / s.X, 1f / s.Y, 1f / s.Z) * SmdMotion.Rotation(angles) * place;
            pivot = (m.litObjectPos + Vector3.TransformVector(m.partPosition, place)) / 100f;
            move = Vector3.TransformVector(way, place) / 100f;
        }

        /// <summary>For what can only move as a whole (picking, bounds): most of the mesh hangs on the bone.</summary>
        private static bool AnmMovesMost(MeshData m)
        {
            return IsAnmModel(m) && (!AnmPlayer.OnFirstChild || m.partWeights == null || m.partWeights.Average() >= 0.5f);
        }

        /// <summary>The room has the model of this ANM record. Only a room that is loaded from its SMD has the numbers.</summary>
        internal bool HasAnmModel(int modelId, bool firstChild)
        {
            return meshes.Any(m => m.litHasObjectPos && m.smxId == modelId && (!firstChild || m.hasPart));
        }

        internal bool TryGetAnmAttachmentPose(out Matrix4 rotation, out Vector3 origin, out Vector3 move)
        {
            var owner = meshes.FirstOrDefault(IsAnmModel);
            if (owner == null)
            {
                rotation = Matrix4.Identity;
                origin = move = Vector3.Zero;
                return false;
            }
            AnmMotion(owner, out rotation, out origin, out move);
            return true;
        }

        /// <summary>Play Type 09 / 0D Motions: what the code of this room does to the object. Same results as AnmMotion.</summary>
        private bool CodeMotion(MeshData m, out Matrix4 rotation, out Vector3 move)
        {
            rotation = Matrix4.Identity;
            move = Vector3.Zero;
            int room;
            if (!Globals.PlaySmdMotion || !m.litHasObjectPos || !int.TryParse((GetRoomInfo.RoomKey ?? "").TrimStart('r', 'R'), System.Globalization.NumberStyles.HexNumber, null, out room)) return false;
            var place = new SmdMotion.Place { Position = m.litObjectPos, Angles = m.litObjectAngle, Scale = Vector3.One, Part = Matrix4.Identity };
            if (!SmdMotion.TryRoomCode(room, m.smxId, SmdMotion.Now, ref place)) return false;
            Matrix4 now = SmdMotion.Rotation(place.Angles);
            rotation = Matrix4.Transpose(SmdMotion.Rotation(m.litObjectAngle)) * place.Part.ClearTranslation() * now;
            move = (place.Position - m.litObjectPos + Vector3.TransformVector(place.Part.ExtractTranslation(), now)) / 100f;
            return true;
        }

        private static bool IsAnmModel(MeshData m) { return m.litHasObjectPos && m.smxId == AnmPlayer.ModelId && (!AnmPlayer.OnFirstChild || m.hasPart); }

        /// <summary>Where the mesh is drawn now: point * rotation + offset, in editor units. False when it stays in its place.</summary>
        private bool MotionOf(MeshData m, out Matrix4 rotation, out Vector3 offset)
        {
            rotation = Matrix4.Identity;
            offset = Vector3.Zero;
            if (Globals.UseOldGL) { return false; }
            Vector3 move = Vector3.Zero, pivot = SmxPivot(m);
            if (AnmPlayer.Update() && AnmMovesMost(m)) { AnmMotion(m, out rotation, out pivot, out move); }
            else if (CodeMotion(m, out rotation, out move)) { }
            else if (SmxMotionOn && m.HasSmxMotion) { rotation = SmxMotionRotation(m, frameFrames); }
            else { return false; }
            offset = pivot - Vector3.TransformVector(pivot, rotation) + move;
            return true;
        }

        private void SetSmxMotionUniforms(MeshData m, double frames)
        {
            DataBase.ShaderRoom.SetVector3("smxMove", Vector3.Zero);
            // GX texture scroll: offset = speed * frames, wrapped (the game wraps it at 2)
            double u = (m.smxTexU * frames) % 2.0;
            double v = (m.smxTexV * frames) % 2.0;

            DataBase.ShaderRoom.SetInt("smxMotion", 1);
            DataBase.ShaderRoom.SetInt("smxPartOnly", 0);
            DataBase.ShaderRoom.SetMatrix4("smxRot", SmxMotionRotation(m, frames));
            DataBase.ShaderRoom.SetVector3("smxPivot", SmxPivot(m));
            DataBase.ShaderRoom.SetVector3("smxUv", new Vector3((float)u, (float)v, 0f));
        }

        private static void ApplyFaceCulling(MeshData m)
        {
            // Matches NewAge's RoomSelectedObj.Render() exactly: face culling is only ever
            // actually applied when RenderOnlyFrontFace is on; otherwise every mesh draws
            // with culling disabled regardless of its SMX FaceCulling value.
            if (RenderOnlyFrontFace)
            {
                switch (m.faceCulling)
                {
                    case SmxFaceCulling.OnlyFront:
                        GL.Enable(EnableCap.CullFace);
                        GL.CullFace(CullFaceMode.Back);
                        break;
                    case SmxFaceCulling.OnlyBack:
                        GL.Enable(EnableCap.CullFace);
                        GL.CullFace(CullFaceMode.Front);
                        break;
                    default: // FrontAndBack == no culling
                        GL.CullFace(CullFaceMode.FrontAndBack);
                        GL.Disable(EnableCap.CullFace);
                        break;
                }
            }
            else
            {
                GL.CullFace(CullFaceMode.FrontAndBack);
                GL.Disable(EnableCap.CullFace);
            }
        }

        private static bool CanDrawMesh(MeshData mesh)
        {
            return mesh.indices != null && mesh.indices.Length != 0 && mesh.vertexBufferObject != 0 &&
                mesh.elementBufferObject != 0 && (Globals.UseOldGL || mesh.vertexArrayObject != 0);
        }

        public void Render()
        {
            UpdateInGameLighting();

            GL.Enable(EnableCap.AlphaTest);
            GL.AlphaFunc(AlphaFunction.Gequal, 0.5f);
            GL.Enable(EnableCap.Blend);
            GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

            if (!Globals.UseOldGL)
            {
                // Smart lighting (ambient+diffuse from camera-as-light) disabled: it was making
                // rooms render too dark/undifferentiated. Setting this to 0 makes the fragment
                // shader always take its "ambient_result" branch (raw texture color * alpha,
                // no lighting math at all) - i.e. the flat/normal look the room had before the
                // lighting system was added. The lighting code itself is left in place (shader
                // unchanged) in case it needs revisiting later; this is the on/off switch for it.
                DataBase.ShaderRoom.SetInt("EnableNormals", 0);
                DataBase.ShaderRoom.SetInt("EnableVertexColors", (RenderVertexColor || litApplied) ? 1 : 0);
                DataBase.ShaderRoom.SetInt("FogType", litApplied ? litFogType : 0);
                DataBase.ShaderRoom.SetFloat("FogStart", litFogStart);
                DataBase.ShaderRoom.SetFloat("FogEnd", litFogEnd);
                DataBase.ShaderRoom.SetVector3("FogColor", litFogColor);
                // matColor: confirmed against NewAge's own LoadUhdBinModel/LoadPs2BinModel — every
                // UHD BIN material's MatColor is hardcoded to Vector4.One (UHD BIN materials carry
                // no real per-material tint color at all, unlike .PMD materials which do). So
                // (1,1,1,1) here isn't a placeholder for a missing feature — it's the same value
                // NewAge itself always uses for this room format.
                DataBase.ShaderRoom.SetVector4("matColor", new Vector4(1f, 1f, 1f, 1f));
            }

            GL.ActiveTexture(TextureUnit.Texture0);

            // SMX motion (View > SMX Options): time in game frames (the game runs at 30 fps)
            bool smxMotionOn = SmxMotionOn && !Globals.UseOldGL;
            double smxFrames = frameFrames = smxMotionOn ? smxClock.Elapsed.TotalSeconds * SmxMotionFps : 0.0;
            bool anmOn = !Globals.UseOldGL && AnmPlayer.Update();
            bool smxMotionUniformOn = false;
            if (!Globals.UseOldGL)
            {
                DataBase.ShaderRoom.SetInt("smxMotion", 0);
            }

            // Cache the currently bound texture id per unit so BindTexture is only called
            // when the mesh actually needs a different texture than the previous one drawn
            // (adjacent meshes very often share the same texture).
            int currentTexture0 = -1;
            int currentTexture1 = -1;

            if (Globals.UseOldGL)
            {
                GL.EnableClientState(ArrayCap.VertexArray);
                GL.EnableClientState(ArrayCap.TextureCoordArray);
            }

            for (int i = 0; i < meshes.Count; i++)
            {
                if (!CanDrawMesh(meshes[i])) continue;
                if (!Globals.UseOldGL)
                {
                    GL.BindVertexArray(meshes[i].vertexArrayObject);
                    GL.BindBuffer(BufferTarget.ElementArrayBuffer, meshes[i].elementBufferObject);
                }    

                Matrix4 anmRotation = Matrix4.Identity; Vector3 anmMove = Vector3.Zero, anmPivot = SmxPivot(meshes[i]);
                bool anmModel = anmOn && IsAnmModel(meshes[i]);
                if (anmModel || (!Globals.UseOldGL && CodeMotion(meshes[i], out anmRotation, out anmMove)))
                {
                    if (anmModel) { AnmMotion(meshes[i], out anmRotation, out anmPivot, out anmMove); }
                    DataBase.ShaderRoom.SetInt("smxMotion", 1);
                    DataBase.ShaderRoom.SetInt("smxPartOnly", anmModel && AnmPlayer.OnFirstChild && meshes[i].partBufferObject != 0 ? 1 : 0);
                    DataBase.ShaderRoom.SetMatrix4("smxRot", anmRotation);
                    DataBase.ShaderRoom.SetVector3("smxPivot", anmPivot);
                    DataBase.ShaderRoom.SetVector3("smxUv", Vector3.Zero);
                    DataBase.ShaderRoom.SetVector3("smxMove", anmMove);
                    smxMotionUniformOn = true;
                }
                else if (smxMotionOn && meshes[i].HasSmxMotion)
                {
                    SetSmxMotionUniforms(meshes[i], smxFrames);
                    smxMotionUniformOn = true;
                }
                else if (smxMotionUniformOn)
                {
                    DataBase.ShaderRoom.SetInt("smxMotion", 0);
                    smxMotionUniformOn = false;
                }

                ApplyFaceCulling(meshes[i]);

                if (meshes[i].texturename != null && texturesGL.ContainsKey(meshes[i].texturename))
                {
                    int texId = texturesGL[meshes[i].texturename];
                    if (texId != currentTexture0)
                    {
                        GL.BindTexture(TextureTarget.Texture2D, texId);
                        currentTexture0 = texId;
                    }
                }
                else if (meshes[i].texturename == Consts.TransparentTextureName)
                {
                    if (DataBase.TransparentTextureIdGL != currentTexture0)
                    {
                        GL.BindTexture(TextureTarget.Texture2D, DataBase.TransparentTextureIdGL);
                        currentTexture0 = DataBase.TransparentTextureIdGL;
                    }
                }
                else
                {
                    if (DataBase.NoTextureIdGL != currentTexture0)
                    {
                        GL.BindTexture(TextureTarget.Texture2D, DataBase.NoTextureIdGL);
                        currentTexture0 = DataBase.NoTextureIdGL;
                    }
                }

                if (!Globals.UseOldGL)
                {
                    // Opacity/alpha map (SMD/UHD rooms only). Every mesh must (re)bind texture
                    // unit 1 every draw call — otherwise it silently keeps whatever the PREVIOUS
                    // mesh bound there (GL state leaks across draw calls). Meshes with a real
                    // opacity map bind it; everything else (including all Xcar/PMD meshes, which
                    // never set alphaTexturename) falls back to opaque white, i.e. alpha = 1.0,
                    // so they render exactly as before.
                    GL.ActiveTexture(TextureUnit.Texture1);
                    bool hasRealAlphaMap = meshes[i].alphaTexturename != null && texturesGL.ContainsKey(meshes[i].alphaTexturename);
                    if (hasRealAlphaMap)
                    {
                        int alphaTexId = texturesGL[meshes[i].alphaTexturename];
                        if (alphaTexId != currentTexture1)
                        {
                            GL.BindTexture(TextureTarget.Texture2D, alphaTexId);
                            currentTexture1 = alphaTexId;
                        }
                    }
                    else
                    {
                        if (DataBase.WhiteTextureIdGL != currentTexture1)
                        {
                            GL.BindTexture(TextureTarget.Texture2D, DataBase.WhiteTextureIdGL);
                            currentTexture1 = DataBase.WhiteTextureIdGL;
                        }
                    }
                    GL.ActiveTexture(TextureUnit.Texture0);

                    // EnableAlphaChannel is per-mesh, not room-wide: only SMD/UHD materials with a
                    // real opacity_map should override alpha with texture1's value. Xcar/PMD
                    // meshes (and any SMD material with no opacity map) must keep reading alpha
                    // straight from the diffuse texture's own alpha channel (texColor.a in the
                    // shader) — exactly like the original RoomShaderFrag.frag — so their leaf/
                    // cutout transparency edges render correctly instead of using the opaque-white
                    // texture1 fallback as if it were real alpha data.
                    DataBase.ShaderRoom.SetInt("EnableAlphaChannel", hasRealAlphaMap ? 1 : 0);
                }

                if (Globals.UseOldGL)
                {
                    GL.BindBuffer(BufferTarget.ArrayBuffer, meshes[i].vertexBufferObject);
                    GL.VertexPointer(3, VertexPointerType.Float, 12 * sizeof(float), 0);
                    GL.BindBuffer(BufferTarget.ArrayBuffer, meshes[i].vertexBufferObject);
                    GL.TexCoordPointer(2, TexCoordPointerType.Float, 12 * sizeof(float), 6 * sizeof(float));
                    GL.BindBuffer(BufferTarget.ElementArrayBuffer, meshes[i].elementBufferObject);
                }

                GL.DrawElements(PrimitiveType.Triangles, meshes[i].indices.Length, DrawElementsType.UnsignedInt, 0);
            }

            if (Globals.UseOldGL)
            {
                GL.DisableClientState(ArrayCap.VertexArray);
                GL.DisableClientState(ArrayCap.TextureCoordArray);
            }

            else GL.BindVertexArray(0);
            if (smxMotionUniformOn)
            {
                DataBase.ShaderRoom.SetInt("smxMotion", 0);
            }

            GL.Disable(EnableCap.CullFace);
            GL.Disable(EnableCap.AlphaTest);
            GL.Disable(EnableCap.Blend);

        }

        /// <summary>
        /// The room for the picking pass, with ShaderBoundingBox: objects with a record in the open SMX in the color of that record,
        /// the rest black. Same faces and same SMX motion as the picture.
        /// </summary>
        public void RenderPick(Dictionary<int, Vector4> smxColors)
        {
            bool motion = SmxMotionOn, anmOn = AnmPlayer.Update();
            double frames = smxClock.Elapsed.TotalSeconds * SmxMotionFps;
            Vector4 black = new Vector4(0f, 0f, 0f, 1f);
            Shaders.IShader shader = DataBase.ShaderBoundingBox;
            shader.SetVector3("mScale", Vector3.One);
            foreach (MeshData m in meshes)
            {
                Matrix4 rotation = motion && m.HasSmxMotion ? SmxMotionRotation(m, frames) : Matrix4.Identity;
                Vector3 pivot = SmxPivot(m), move = Vector3.Zero;
                Matrix4 codeRotation; Vector3 codeMove;
                if (anmOn && AnmMovesMost(m)) { AnmMotion(m, out rotation, out pivot, out move); }
                else if (CodeMotion(m, out codeRotation, out codeMove)) { rotation = codeRotation; move = codeMove; }
                shader.SetMatrix4("mRotation", rotation);
                shader.SetVector3("mPosition", rotation == Matrix4.Identity ? move : pivot - Vector3.TransformVector(pivot, rotation) + move);
                Vector4 color;
                shader.SetVector4("mColor", m.smxId >= 0 && smxColors.TryGetValue(m.smxId, out color) ? color : black);
                ApplyFaceCulling(m);
                if (!CanDrawMesh(m)) continue;
                GL.BindVertexArray(m.vertexArrayObject);
                GL.BindBuffer(BufferTarget.ElementArrayBuffer, m.elementBufferObject);
                GL.DrawElements(PrimitiveType.Triangles, m.indices.Length, DrawElementsType.UnsignedInt, 0);
            }
            GL.BindVertexArray(0);
            GL.Disable(EnableCap.CullFace);
        }

        public void Render_Solid()
        {
            if (!Globals.UseOldGL) { DataBase.ShaderRoom.SetInt("FogType", 0); } // picking pass must stay pure black
            GL.ActiveTexture(TextureUnit.Texture0);
            for (int i = 0; i < meshes.Count; i++)
            {
                if (!CanDrawMesh(meshes[i])) continue;
                if (!Globals.UseOldGL)
                {
                    GL.BindVertexArray(meshes[i].vertexArrayObject);
                    GL.BindBuffer(BufferTarget.ElementArrayBuffer, meshes[i].elementBufferObject);
                }
                GL.BindTexture(TextureTarget.Texture2D, DataBase.SolidTextureIdGL);

                if (Globals.UseOldGL)
                {
                    GL.BindBuffer(BufferTarget.ArrayBuffer, meshes[i].vertexBufferObject);
                    GL.VertexPointer(3, VertexPointerType.Float, 12 * sizeof(float), 0);
                    GL.BindBuffer(BufferTarget.ArrayBuffer, meshes[i].vertexBufferObject);
                    GL.TexCoordPointer(2, TexCoordPointerType.Float, 12 * sizeof(float), 6 * sizeof(float));
                    GL.BindBuffer(BufferTarget.ElementArrayBuffer, meshes[i].elementBufferObject);
                }

                GL.DrawElements(PrimitiveType.Triangles, meshes[i].indices.Length, DrawElementsType.UnsignedInt, 0);
            }
            if (!Globals.UseOldGL) GL.BindVertexArray(0);
        }


        /// <summary>See SceneRay. Faces that are not shown (RenderOnlyFrontFace) do not count.</summary>
        internal void Raycast(Vector3 origin, Vector3 direction, ref float distance)
        {
            foreach (MeshData m in meshes)
            {
                float[] v = m.vertices;
                for (int j = 0; j + 2 < m.indices.Length; j += 3)
                {
                    long i1 = 12L * m.indices[j], i2 = 12L * m.indices[j + 1], i3 = 12L * m.indices[j + 2];
                    if (i1 + 2 >= v.Length || i2 + 2 >= v.Length || i3 + 2 >= v.Length) continue;
                    Vector3 a = new Vector3(v[i1], v[i1 + 1], v[i1 + 2]), b = new Vector3(v[i2], v[i2 + 1], v[i2 + 2]), c = new Vector3(v[i3], v[i3 + 1], v[i3 + 2]);
                    if (RenderOnlyFrontFace && m.faceCulling != SmxFaceCulling.FrontAndBack)
                    {
                        bool front = Vector3.Dot(Vector3.Cross(b - a, c - a), direction) < 0f;
                        if (front != (m.faceCulling == SmxFaceCulling.OnlyFront)) continue;
                    }
                    SceneRay.Triangle(origin, direction, a, b, c, ref distance);
                }
            }
        }

        #region DropToGround

        /// <summary>
        ///  retorna o novo Y (coloca o objeto rente ao chão mais proximo)
        /// </summary>
        /// <param name="pos">posição do objeto</param>
        /// <returns></returns>
        public float DropToGround(Vector3 pos)
        {
            List<float> found = new List<float>();

            for (int im = 0; im < meshes.Count; im++)
            {
                for (int j = 0; j < meshes[im].indices.Length; j += 3)
                {
                    tempTriangle temp;
                    uint index1 = 12 * meshes[im].indices[j];
                    uint index2 = 12 * meshes[im].indices[j + 1];
                    uint index3 = 12 * meshes[im].indices[j + 2];
                    int numVertices = meshes[im].vertices.Length;
                    if (index1 >= numVertices || index2 >= numVertices || index3 >= numVertices)
                    { continue; }
                    temp.a = new Vector3(meshes[im].vertices[index1] * 100f, meshes[im].vertices[index1 + 1] * 100f, meshes[im].vertices[index1 + 2] * 100f);
                    temp.b = new Vector3(meshes[im].vertices[index2] * 100f, meshes[im].vertices[index2 + 1] * 100f, meshes[im].vertices[index2 + 2] * 100f);
                    temp.c = new Vector3(meshes[im].vertices[index3] * 100f, meshes[im].vertices[index3 + 1] * 100f, meshes[im].vertices[index3 + 2] * 100f);
                    if (PointInTriangle(pos.Xz, temp.a.Xz, temp.b.Xz, temp.c.Xz))
                    {
                        found.Add(barryCentric(temp.a, temp.b, temp.c, pos));
                    }

                }
            }


            if (found.Count == 0)
               {return pos.Y; }

            int closest_index = 0;
            float closest_abs = 9999999.0f;
            // Console.WriteLine("Found " + found.Count + " triangles under position");
            for (int i = 0; i < found.Count; i++)
            {
                float abs = Math.Abs(pos.Y - found[i]);
                if (abs < closest_abs)
                {
                    closest_abs = abs;
                    closest_index = i;
                }
            }
            return found[closest_index];
        }

        private struct tempTriangle
        {
            public Vector3 a, b, c;
        }

        private static bool PointInTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            var s = p0.Y * p2.X - p0.X * p2.Y + (p2.Y - p0.Y) * p.X + (p0.X - p2.X) * p.Y;
            var t = p0.X * p1.Y - p0.Y * p1.X + (p0.Y - p1.Y) * p.X + (p1.X - p0.X) * p.Y;

            if ((s < 0) != (t < 0))
                return false;

            var A = -p1.Y * p2.X + p0.Y * (p2.X - p1.X) + p0.X * (p1.Y - p2.Y) + p1.X * p2.Y;
            if (A < 0.0)
            {
                s = -s;
                t = -t;
                A = -A;
            }
            return s > 0 && t > 0 && (s + t) <= A;
        }

        private static float barryCentric(Vector3 p1, Vector3 p2, Vector3 p3, Vector3 pos)
        {
            float det = (p2.Z - p3.Z) * (p1.X - p3.X) + (p3.X - p2.X) * (p1.Z - p3.Z);
            float l1 = ((p2.Z - p3.Z) * (pos.X - p3.X) + (p3.X - p2.X) * (pos.Z - p3.Z)) / det;
            float l2 = ((p3.Z - p1.Z) * (pos.X - p3.X) + (p1.X - p3.X) * (pos.Z - p3.Z)) / det;
            float l3 = 1.0f - l1 - l2;
            return l1 * p1.Y + l2 * p2.Y + l3 * p3.Y;
        }

        #endregion
    }


}

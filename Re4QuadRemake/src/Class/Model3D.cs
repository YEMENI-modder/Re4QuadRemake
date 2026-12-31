using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Re4QuadExtremeEditor.src.JSON;
using System.Drawing;
using System.IO;
using PMD_API;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using SHARED_UHD_BIN.EXTRACT;

namespace Re4QuadExtremeEditor.src.Class
{
    public class Model3D
    {
        public class MeshData
        {
            // etapa 1;
            public float[] vertices;
            public uint[] indices;
            public int firstVertex; // index in the source BIN of this mesh's first vertex (skinning)
            public string texturename;

            // etapa 2;
            public int vertexBufferObject; // vertices  VBO
            public int elementBufferObject; // indices  EBO
            public int vertexArrayObject; // VAO

            // In-game lighting (View > Light Options > Show In game): one normal (nx,ny,nz) per vertex, same order as vertices.
            // Kept in its own buffer so the pos3+uv2 layout used everywhere else (caches, bounds) does not change.
            public float[] normals;
            public int normalBufferObject;

            /// <summary>r, g, b, a of every vertex, or null (only the models of Edit Map Mode).</summary>
            public float[] colors;
            public int colorBufferObject;
        }

        Vector3 center = new Vector3(0, 0, 0);
        Vector3 upper = new Vector3(0, 0, 0);
        Vector3 lower = new Vector3(0, 0, 0);
        public Vector3 UpperBoundary { get { return upper; } }
        public Vector3 LowerBoundary { get { return lower; } }
        public Vector3 CenterBoundary { get { return center; } }


        public List<MeshData> meshes;

        public string ModelKey {get;}

        /// <summary>
        /// nome da textura, diretorio da propria
        /// </summary>     
        public Dictionary<string, string> TexturesNamesList;


        public bool EnableBlend { get; }
        public bool EnableAlphaTest { get; }
        public float AlphaValue { get; }


        internal static bool CanDrawMesh(MeshData mesh)
        {
            return mesh.indices != null && mesh.indices.Length != 0 && mesh.vertexBufferObject != 0 &&
                mesh.elementBufferObject != 0 && (Globals.UseOldGL || mesh.vertexArrayObject != 0);
        }

        /// <summary>Only the triangles, with the shader (and color) that is active: picking.</summary>
        public void DrawShape()
        {
            foreach (MeshData mesh in meshes)
            {
                if (!CanDrawMesh(mesh) || mesh.vertexArrayObject == 0) continue;
                GL.BindVertexArray(mesh.vertexArrayObject);
                GL.BindBuffer(BufferTarget.ElementArrayBuffer, mesh.elementBufferObject);
                GL.DrawElements(PrimitiveType.Triangles, mesh.indices.Length, DrawElementsType.UnsignedInt, 0);
            }
            GL.BindVertexArray(0);
        }

        private void calculateCenter()
        {
            float max_x = 0, min_x = 0, max_y = 0, min_y = 0, max_z = 0, min_z = 0;
            uint count = 0;
            
            foreach (MeshData md in meshes)
            {
                uint offset = 0;
                for (int i = 0; i < md.vertices.Length / 5; i++)
                {
                    Vector3 vec = new Vector3(md.vertices[offset+0], md.vertices[offset+1], md.vertices[offset+2]);
                    if (count == 0)
                    {
                        min_x = vec.X; max_x = vec.X;
                        min_y = vec.Y; max_y = vec.Y;
                        min_z = vec.Z; max_z = vec.Z;
                    }
                    else
                    {
                        if (vec.X < min_x)
                          { min_x = vec.X; }
                        if (vec.X > max_x)
                          { max_x = vec.X; }
                        if (vec.Y < min_y)
                          { min_y = vec.Y; }
                        if (vec.Y > max_y)
                          { max_y = vec.Y; }
                        if (vec.Z < min_z)
                          { min_z = vec.Z; }
                        if (vec.Z > max_z)
                          { max_z = vec.Z; }
                    }
                    count++;
                    offset += 5;
                }
            }
            center = new Vector3((max_x+min_x) / 2, (max_y + min_y) / 2, (max_z + min_z) / 2);
            upper = new Vector3(max_x, max_y, max_z);
            lower = new Vector3(min_x, min_y, min_z);
        }

        public Model3D(ModelJson modeljson, string BaseDiretory)
        {
            ModelKey = modeljson.Modelkey;
            EnableBlend = modeljson.EnableBlend;
            EnableAlphaTest = modeljson.EnableAlphaTest;
            AlphaValue = modeljson.AlphaValue;
            meshes = new List<MeshData>();
            TexturesNamesList = new Dictionary<string, string>();

            // arquivos pmds
            Dictionary<string, PMD> pmds = new Dictionary<string, PMD>();
            // diretorios dos arquivos
            Dictionary<string, string> pmdDiretory = new Dictionary<string, string>();

            // carrega os pmds
            foreach (var item in modeljson.PmdList)
            {

                // obtem o caminho completo do diretorio do arquivo PMD
                string PmdDiretory = BaseDiretory + item.Key;

                // verifica se o diretorio dos arquivos PMD existe
                if (Directory.Exists(PmdDiretory))
                {
                    
                    // obtem o caminho do arquivo
                    string PmdPath = PmdDiretory + item.Value;

                    if (File.Exists(PmdPath))
                    {
                        try
                        {
                            pmds.Add(item.Value, PmdDecoder.GetPMD(PmdPath));
                            pmdDiretory.Add(item.Value, item.Key);
                        }
                        catch (Exception)
                        {
                        }
                    }
                }

            }

            var PmdKeys = pmds.Keys.ToArray();

            // parte das texturas
            // diretory, texture name
            HashSet<KeyValuePair<string, string>> TGAs = new HashSet<KeyValuePair<string, string>>();
            for (int i = 0; i < PmdKeys.Length; i++)
            {
                for (int it = 0; it < pmds[PmdKeys[i]].TextureNames.Length; it++)
                {
                    if (!modeljson.BlackListTextures.Contains(pmds[PmdKeys[i]].TextureNames[it]) && pmds[PmdKeys[i]].TextureNames[it].Length != 0)
                    {
                        TGAs.Add(new KeyValuePair<string, string>(pmdDiretory[PmdKeys[i]], pmds[PmdKeys[i]].TextureNames[it]));
                    }
                }
            }

            var TGAnames = TGAs.ToArray();
            for (int i = 0; i < TGAnames.Length; i++)
            {
                string TgaPath = BaseDiretory + TGAnames[i].Key + TGAnames[i].Value;
                if (File.Exists(TgaPath) && !TexturesNamesList.ContainsKey(TGAnames[i].Value))
                {
                    TexturesNamesList.Add(TGAnames[i].Value, TGAnames[i].Key);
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

                if (modeljson.FixPmds.ContainsKey(Pmdname))
                {
                    fix = modeljson.FixPmds[Pmdname];
                    rx = Matrix4.CreateRotationX(fix.Rotation.X);
                    ry = Matrix4.CreateRotationY(fix.Rotation.Y);
                    rz = Matrix4.CreateRotationZ(fix.Rotation.Z);
                }

                for (int iN = 0; iN < pmds[Pmdname].Nodes.Length; iN++)
                {
                    for (int iM = 0; iM < pmds[Pmdname].Nodes[iN].Meshs.Length; iM++)
                    {
                        float[] vertices = new float[pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs.Length * 5];
                        uint[] indices = pmds[Pmdname].Nodes[iN].Meshs[iM].Orders;

                        int vOffset = 0;
                        float[] pmdNormals = new float[pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs.Length * 3];
                        int nOffset = 0;
                        int zeroNormalCount = 0;
                        for (int iv = 0; iv < pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs.Length; iv++)
                        {

                            var point = new Vector4(pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].x, pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].y, pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].z, 1);
                            point = point * ry * rx * rz;

                            int iS = pmds[Pmdname].Nodes[iN].SkeletonIndex;

                            vertices[vOffset + 0] = point.X
                                * pmds[Pmdname].Skeleton[iS][0]
                                * fix.Scale.X
                                + pmds[Pmdname].Skeleton[iS][7]
                                + fix.Position.X;
                            vertices[vOffset + 1] = point.Y
                                * pmds[Pmdname].Skeleton[iS][1]
                                * fix.Scale.Y
                                + pmds[Pmdname].Skeleton[iS][8]
                                + fix.Position.Y;
                            vertices[vOffset + 2] = point.Z
                                * pmds[Pmdname].Skeleton[iS][2]
                                * fix.Scale.Z
                                + pmds[Pmdname].Skeleton[iS][9]
                                + fix.Position.Z;
                            vertices[vOffset + 3] = pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].tu;
                            vertices[vOffset + 4] = pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].tv;
                            vOffset += 5;

                            // normal: same rotation as the position, then divided by the scale (inverse transpose of a scale)
                            var nrm = new Vector4(pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].nx, pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].ny, pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs[iv].nz, 0);
                            nrm = nrm * ry * rx * rz;
                            float nsx = pmds[Pmdname].Skeleton[iS][0] * fix.Scale.X;
                            float nsy = pmds[Pmdname].Skeleton[iS][1] * fix.Scale.Y;
                            float nsz = pmds[Pmdname].Skeleton[iS][2] * fix.Scale.Z;
                            float nvx = Math.Abs(nsx) > 1e-8f ? nrm.X / nsx : nrm.X;
                            float nvy = Math.Abs(nsy) > 1e-8f ? nrm.Y / nsy : nrm.Y;
                            float nvz = Math.Abs(nsz) > 1e-8f ? nrm.Z / nsz : nrm.Z;
                            float nlen = (float)Math.Sqrt(nvx * nvx + nvy * nvy + nvz * nvz);
                            if (nlen > 1e-6f)
                            {
                                pmdNormals[nOffset + 0] = nvx / nlen;
                                pmdNormals[nOffset + 1] = nvy / nlen;
                                pmdNormals[nOffset + 2] = nvz / nlen;
                            }
                            else
                            {
                                zeroNormalCount++;
                            }
                            nOffset += 3;
                        }

                        MeshData m = new MeshData();
                        m.vertices = vertices;
                        m.indices = indices;
                        // PMD without usable normals (more than half empty): fall back to the geometric ones
                        m.normals = (zeroNormalCount * 2 > pmds[Pmdname].Nodes[iN].Meshs[iM].Vertexs.Length) ? ComputeNormalsFromGeometry(vertices, indices) : pmdNormals;
                        m.texturename = null;
                        if (TexturesNamesList.ContainsKey(pmds[Pmdname].TextureNames[pmds[Pmdname].Nodes[iN].Meshs[iM].TextureIndex]))
                        {
                            m.texturename = pmds[Pmdname].TextureNames[pmds[Pmdname].Nodes[iN].Meshs[iM].TextureIndex];
                        }
                        if (modeljson.BlackListTextures.Contains(pmds[Pmdname].TextureNames[pmds[Pmdname].Nodes[iN].Meshs[iM].TextureIndex])
                            || pmds[Pmdname].TextureNames[pmds[Pmdname].Nodes[iN].Meshs[iM].TextureIndex].Length == 0)
                        {
                            m.texturename = Consts.TransparentTextureName;
                        }
                        meshes.Add(m);
                    }

                }
            }

            // fim da parte de converter

            // verifica o centro
            calculateCenter();

            //carrega para o GL
            int vertexLocation = DataBase.ShaderObjs.GetAttribLocation("aPosition");
            int texCoordLocation = DataBase.ShaderObjs.GetAttribLocation("aTexCoord");
            int normalLocation = DataBase.ShaderObjs.GetAttribLocation("aNormal");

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
                    GL.VertexAttribPointer(vertexLocation, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), 0);

                    //aTexCoord
                    GL.EnableVertexAttribArray(texCoordLocation);
                    GL.VertexAttribPointer(texCoordLocation, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), 3 * sizeof(float));
                    //aNormal (own buffer, used only by the in-game lighting)
                    UploadNormals(meshes[i], normalLocation);
                }

            }

            //int finish = 0;


        }


        /// <summary>
        /// GL texture id (per mesh, in the same order as "meshes") usado apenas pelos Model3D
        /// construidos a partir de um UhdBIN solto (feature EFF Option -> Change model EFF
        /// linked with Table 4). -1 quando o material não tem textura resolvida (usa
        /// DataBase.NoTextureIdGL como fallback, igual ao resto do programa).
        /// </summary>
        public List<int> meshTextureIdGL;

        /// <summary>
        /// Constroi um Model3D diretamente de um UhdBIN (geometria + textura, resolvida via TPL/Pack).
        /// Usado pela feature "EFF Option -> Change model EFF linked with Table 4".
        /// </summary>
        /// <param name="uhdBin">BIN já decodificado (N.bin da pasta "Effect Models").</param>
        /// <param name="ModelKey">Chave única do modelo (cache).</param>
        /// <param name="materialTextureIdGL">
        /// Textura GL (já carregada/uploaded) para cada índice de material de uhdBin.Materials,
        /// resolvida via diffuse_map -> TPL entry (PackID/TextureID) -> Pack. Passe null (ou um
        /// dicionário vazio) para construir sem textura (fallback antigo). A chave é o índice do
        /// material (mesmo "im" usado no loop abaixo), não o diffuse_map em si.
        /// </param>
        public Model3D(SHARED_UHD_BIN.EXTRACT.UhdBIN uhdBin, string ModelKey, Dictionary<int, int> materialTextureIdGL = null)
        {
            this.ModelKey = ModelKey;
            EnableBlend = false;
            EnableAlphaTest = false;
            AlphaValue = 0f;
            meshes = new List<MeshData>();
            TexturesNamesList = new Dictionary<string, string>();
            meshTextureIdGL = new List<int>();

            // Mesmo fator usado por RoomSmdLoader (PositionScale = 100f, "same as NewAge's
            // CONSTs.GLOBAL_POSITION_SCALE") para converter as posições cruas do .bin para o
            // espaço de mundo do editor. Sem essa divisão o modelo renderiza ~10x maior que o
            // esperado.
            const float PositionScale = 100f;

            // Mesmo esquema de NewAge's LoadUhdBinModel.PopulateTreatedModel (replicado aqui
            // igual a RoomSmdLoader.BuildBaseMeshes): os índices de face de cada material são
            // cumulativos — o material N só referencia vértices a partir de onde o material
            // N-1 parou (baseIndex) até o maior índice que ele usa (maxIndex). Copiar o
            // Vertex_Position_Array INTEIRO pra cada material (como esse constructor fazia
            // antes) desperdiça memória/CPU proporcionalmente ao número de materiais do item —
            // com vários materiais isso multiplicava o trabalho por item à toa.
            int baseIndex = 0;
            int maxIndex = 0;

            for (int im = 0; im < uhdBin.Materials.Length; im++)
            {
                var mat = uhdBin.Materials[im];

                if (mat.face_index_array == null || mat.face_index_array.Length == 0)
                {
                    continue;
                }

                int localMax = maxIndex;
                for (int f = 0; f < mat.face_index_array.Length; f++)
                {
                    var face = mat.face_index_array[f];
                    int tempI = face.i1;
                    if (face.i2 > tempI) { tempI = face.i2; }
                    if (face.i3 > tempI) { tempI = face.i3; }
                    if (tempI > localMax) { localMax = tempI; }
                }
                maxIndex = localMax;

                if (maxIndex >= uhdBin.Vertex_Position_Array.Length)
                {
                    // guarda contra dado malformado; pula esse material em vez de estourar.
                    baseIndex = maxIndex + 1;
                    continue;
                }

                int count = maxIndex - baseIndex + 1;
                if (count <= 0)
                {
                    baseIndex = maxIndex + 1;
                    continue;
                }

                float[] vertices = new float[count * 5];
                float[] binNormals = new float[count * 3];
                bool binHasNormals = uhdBin.Vertex_Normal_Array != null;
                int nOffset = 0;
                int vOffset = 0;
                for (int iv = baseIndex; iv <= maxIndex; iv++)
                {
                    vertices[vOffset + 0] = uhdBin.Vertex_Position_Array[iv].vx / PositionScale;
                    vertices[vOffset + 1] = uhdBin.Vertex_Position_Array[iv].vy / PositionScale;
                    vertices[vOffset + 2] = uhdBin.Vertex_Position_Array[iv].vz / PositionScale;

                    if (uhdBin.Vertex_UV_Array != null && iv < uhdBin.Vertex_UV_Array.Length)
                    {
                        vertices[vOffset + 3] = uhdBin.Vertex_UV_Array[iv].tu;
                        vertices[vOffset + 4] = uhdBin.Vertex_UV_Array[iv].tv;
                    }

                    vOffset += 5;

                    if (binHasNormals && iv < uhdBin.Vertex_Normal_Array.Length)
                    {
                        float bnx = uhdBin.Vertex_Normal_Array[iv].nx;
                        float bny = uhdBin.Vertex_Normal_Array[iv].ny;
                        float bnz = uhdBin.Vertex_Normal_Array[iv].nz;
                        float blen = (float)Math.Sqrt(bnx * bnx + bny * bny + bnz * bnz);
                        if (blen > 1e-6f)
                        {
                            binNormals[nOffset + 0] = bnx / blen;
                            binNormals[nOffset + 1] = bny / blen;
                            binNormals[nOffset + 2] = bnz / blen;
                        }
                    }
                    nOffset += 3;
                }

                uint[] indices = new uint[mat.face_index_array.Length * 3];
                int iOffset = 0;
                for (int ifc = 0; ifc < mat.face_index_array.Length; ifc++)
                {
                    indices[iOffset + 0] = (uint)(mat.face_index_array[ifc].i1 - baseIndex);
                    indices[iOffset + 1] = (uint)(mat.face_index_array[ifc].i2 - baseIndex);
                    indices[iOffset + 2] = (uint)(mat.face_index_array[ifc].i3 - baseIndex);
                    iOffset += 3;
                }

                MeshData m = new MeshData();
                m.vertices = vertices;
                m.indices = indices;
                m.firstVertex = baseIndex;
                m.normals = binHasNormals ? binNormals : null; // null = computed from the geometry when uploaded
                m.texturename = null; // este constructor não usa TexturesNamesList; ver meshTextureIdGL
                meshes.Add(m);

                int texId = -1;
                if (materialTextureIdGL == null || !materialTextureIdGL.TryGetValue(im, out texId))
                {
                    texId = -1;
                }
                meshTextureIdGL.Add(texId);

                baseIndex = maxIndex + 1;
            }

            calculateCenter();

            SetupGLBuffers();
        }

        /// <summary>Model3D from meshes that are ready (vertices pos3+uv2, indices, GL texture).</summary>
        /// <param name="meshesData">Uma entrada por mesh: (vertices no formato pos3+uv2 intercalado, indices, GL texture id ou -1).</param>
        public Model3D(string ModelKey, List<(float[] vertices, uint[] indices, int textureIdGL)> meshesData, List<float[]> normalsData = null, List<float[]> colorsData = null)
        {
            this.ModelKey = ModelKey;
            EnableBlend = false;
            EnableAlphaTest = false;
            AlphaValue = 0f;
            meshes = new List<MeshData>();
            TexturesNamesList = new Dictionary<string, string>();
            meshTextureIdGL = new List<int>();

            int meshIndex = 0;
            foreach (var meshData in meshesData)
            {
                MeshData m = new MeshData();
                m.vertices = meshData.vertices;
                m.indices = meshData.indices;
                if (normalsData != null && meshIndex < normalsData.Count && normalsData[meshIndex] != null
                    && normalsData[meshIndex].Length == (meshData.vertices.Length / 5) * 3)
                {
                    m.normals = normalsData[meshIndex];
                }
                if (colorsData != null) m.colors = colorsData[meshIndex];
                meshIndex++;
                m.texturename = null;
                meshes.Add(m);
                meshTextureIdGL.Add(meshData.textureIdGL);
            }

            calculateCenter();

            SetupGLBuffers();
        }

        /// <summary>
        /// Sobe cada mesh de "meshes" pro GL (VAO/VBO/EBO), assumindo o formato de vertex
        /// pos3+uv2 intercalado usado pelo constructor de UhdBIN.
        /// </summary>
        private void SetupGLBuffers()
        {
            int vertexLocation = DataBase.ShaderObjs.GetAttribLocation("aPosition");
            int texCoordLocation = DataBase.ShaderObjs.GetAttribLocation("aTexCoord");
            int normalLocation = DataBase.ShaderObjs.GetAttribLocation("aNormal");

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
                    GL.VertexAttribPointer(vertexLocation, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), 0);

                    //aTexCoord
                    GL.EnableVertexAttribArray(texCoordLocation);
                    GL.VertexAttribPointer(texCoordLocation, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), 3 * sizeof(float));
                    //aNormal (own buffer, used only by the in-game lighting)
                    UploadNormals(meshes[i], normalLocation);
                    int colorLocation = meshes[i].colors == null ? -1 : DataBase.ShaderObjs.GetAttribLocation("aColor");
                    if (colorLocation >= 0)
                    {
                        meshes[i].colorBufferObject = GL.GenBuffer();
                        GL.BindBuffer(BufferTarget.ArrayBuffer, meshes[i].colorBufferObject);
                        GL.BufferData(BufferTarget.ArrayBuffer, meshes[i].colors.Length * sizeof(float), meshes[i].colors, BufferUsageHint.StaticDraw);
                        GL.EnableVertexAttribArray(colorLocation);
                        GL.VertexAttribPointer(colorLocation, 4, VertexAttribPointerType.Float, false, 4 * sizeof(float), 0);
                    }
                }
            }
        }

        /// <summary>
        /// Uploads mesh.normals (computed from the geometry when the mesh has none) to attribute aNormal.
        /// The VAO of the mesh must be bound. Does nothing when the shader has no such attribute (old OpenGL path).
        /// </summary>
        private static void UploadNormals(MeshData mesh, int normalLocation)
        {
            if (normalLocation < 0)
            {
                return;
            }
            if (mesh.normals == null || mesh.normals.Length != (mesh.vertices.Length / 5) * 3)
            {
                mesh.normals = ComputeNormalsFromGeometry(mesh.vertices, mesh.indices);
            }
            mesh.normalBufferObject = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, mesh.normalBufferObject);
            GL.BufferData(BufferTarget.ArrayBuffer, mesh.normals.Length * sizeof(float), mesh.normals, BufferUsageHint.StaticDraw);
            GL.EnableVertexAttribArray(normalLocation);
            GL.VertexAttribPointer(normalLocation, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), 0);
        }

        /// <summary>
        /// Smooth vertex normals from the triangles (vertices = pos3+uv2 interleaved). Faces that share a vertex index are
        /// averaged, vertices duplicated by the model stay flat. Counter-clockwise triangles face outwards.
        /// </summary>
        public static float[] ComputeNormalsFromGeometry(float[] vertices, uint[] indices)
        {
            int count = vertices.Length / 5;
            float[] n = new float[count * 3];
            for (int i = 0; i + 2 < indices.Length; i += 3)
            {
                int a = (int)indices[i], b = (int)indices[i + 1], c = (int)indices[i + 2];
                if (a >= count || b >= count || c >= count) { continue; }
                float e1x = vertices[b * 5] - vertices[a * 5], e1y = vertices[b * 5 + 1] - vertices[a * 5 + 1], e1z = vertices[b * 5 + 2] - vertices[a * 5 + 2];
                float e2x = vertices[c * 5] - vertices[a * 5], e2y = vertices[c * 5 + 1] - vertices[a * 5 + 1], e2z = vertices[c * 5 + 2] - vertices[a * 5 + 2];
                float fx = e1y * e2z - e1z * e2y;
                float fy = e1z * e2x - e1x * e2z;
                float fz = e1x * e2y - e1y * e2x;
                n[a * 3] += fx; n[a * 3 + 1] += fy; n[a * 3 + 2] += fz;
                n[b * 3] += fx; n[b * 3 + 1] += fy; n[b * 3 + 2] += fz;
                n[c * 3] += fx; n[c * 3 + 1] += fy; n[c * 3 + 2] += fz;
            }
            for (int v = 0; v < count; v++)
            {
                float len = (float)Math.Sqrt(n[v * 3] * n[v * 3] + n[v * 3 + 1] * n[v * 3 + 1] + n[v * 3 + 2] * n[v * 3 + 2]);
                if (len > 1e-12f) { n[v * 3] /= len; n[v * 3 + 1] /= len; n[v * 3 + 2] /= len; }
            }
            return n;
        }

        public void ClearGL()
        {

            for (int i = 0; i < meshes.Count; i++)
            {
                if (!Globals.UseOldGL)
                {
                    GL.DeleteVertexArray(meshes[i].vertexArrayObject);
                }
             
                if (meshes[i].colorBufferObject != 0) { GL.DeleteBuffer(meshes[i].colorBufferObject); }
                GL.DeleteBuffer(meshes[i].vertexBufferObject);
                GL.DeleteBuffer(meshes[i].elementBufferObject);
                if (meshes[i].normalBufferObject != 0)
                {
                    GL.DeleteBuffer(meshes[i].normalBufferObject);
                }

            }

            meshes.Clear();
            TexturesNamesList.Clear();
            meshTextureIdGL?.Clear();
        }


        public override bool Equals(object obj)
        {
            return (obj is Model3D m && m.ModelKey == ModelKey);
        }
        public override int GetHashCode()
        {
            return ModelKey.GetHashCode();
        }
        public override string ToString()
        {
            return ModelKey;
        }
    }
}

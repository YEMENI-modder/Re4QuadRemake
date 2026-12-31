using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Drawing;
using System.IO;
using Re4QuadExtremeEditor.src.JSON;
using OpenTK;
using OpenTK.Graphics.OpenGL;


namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// The models of one list (data\...ModelsList.json). Only the small JSON files are read at the start, in the background;
    /// a model and its textures are loaded the first time something asks for it (ModelLoadBudget: not too many in one frame).
    /// </summary>
    public class ModelGroup
    {
        public string ModelGroupName { get; }

        /// <summary>By ModelKey. ContainsKey / TryGetValue load the model when needed: false = it does not exist, or not yet.</summary>
        public ModelTable Models { get; }

        private readonly Task<Dictionary<string, List<ModelJson>>> descriptions;
        private readonly string baseDirectory;
        private readonly bool always; // models of the editor itself: small and used everywhere, never left for the next frame
        private readonly Dictionary<string, int> texturesGL = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); // file -> GL id

        public ModelGroup(string ModelGroupName, string ModelsDiretory, string ModelListJsonPath, string BaseDiretory)
        {
            this.ModelGroupName = ModelGroupName;
            baseDirectory = BaseDiretory;
            always = ModelGroupName == Consts.InternalModelGroupName;
            Models = new ModelTable(Load);
            descriptions = Task.Run(() => ReadDescriptions(ModelsDiretory, ModelListJsonPath));
        }

        private static Dictionary<string, List<ModelJson>> ReadDescriptions(string folder, string listPath)
        {
            var result = new Dictionary<string, List<ModelJson>>();
            if (!File.Exists(listPath) || !Directory.Exists(folder)) return result;
            string[] list = new string[0];
            try { list = ModelListJsonFile.parseModelListJsonFile(listPath); } catch (Exception) { }
            foreach (string item in list)
            {
                ModelJson json = null;
                try { if (File.Exists(folder + item)) json = ModelJsonFile.parseModelJson(folder + item); } catch (Exception) { }
                if (json == null || json.Modelkey == null) continue;
                List<ModelJson> same;
                if (!result.TryGetValue(json.Modelkey, out same)) result[json.Modelkey] = same = new List<ModelJson>();
                same.Add(json);
            }
            return result;
        }

        /// <summary>wait = there is one, but not in this frame.</summary>
        private Model3D Load(string key, out bool wait)
        {
            wait = false;
            List<ModelJson> files;
            if (!descriptions.Result.TryGetValue(key, out files)) return null;
            if (!always && !ModelLoadBudget.TryStart()) { wait = true; return null; }
            try
            {
                foreach (ModelJson json in files) // the first one whose files are there
                {
                    var model = new Model3D(json, baseDirectory);
                    if (model.meshes.Count == 0) continue;
                    model.meshTextureIdGL = model.meshes.Select(m => TextureOf(model, m.texturename)).ToList();
                    return model;
                }
                return null;
            }
            finally { if (!always) ModelLoadBudget.Done(); }
        }

        private int TextureOf(Model3D model, string name)
        {
            if (name == Consts.TransparentTextureName) return DataBase.TransparentTextureIdGL;
            string folder;
            if (name == null || !model.TexturesNamesList.TryGetValue(name, out folder)) return -1;
            string file = baseDirectory + folder + name;
            int id;
            if (texturesGL.TryGetValue(file, out id)) return id;
            id = -1;
            try { using (Bitmap bitmap = new TGASharpLib.TGA(file).ToBitmap()) id = Texture.GetTextureIdGL(bitmap); }
            catch (Exception) { }
            return texturesGL[file] = id;
        }

        public void RenderModel(string ModelKey)
        {
            Model3D model;
            if (!Models.TryGetValue(ModelKey, out model)) return;
            if (model.EnableBlend)
            {
                GL.Enable(EnableCap.Blend);
                GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            }
            if (model.EnableAlphaTest)
            {
                GL.Enable(EnableCap.AlphaTest);
                GL.AlphaFunc(AlphaFunction.Gequal, model.AlphaValue); //Gequal
            }
            RenderModelDirect(model);
            GL.Disable(EnableCap.AlphaTest);
            GL.Disable(EnableCap.Blend);
        }

        /// <summary>
        /// Renderiza um Model3D diretamente, sem depender do dicionário Models desse ModelGroup
        /// (usado para os modelos BIN carregados dinamicamente pela feature EFF Option -> Change
        /// model EFF linked with Table 4). Usa a textura real de cada mesh (model.meshTextureIdGL,
        /// resolvida via TPL/Pack) quando disponível, e cai para DataBase.NoTextureIdGL como
        /// fallback (material sem textura resolvida, ou modelo sem meshTextureIdGL).
        /// </summary>
        public static void RenderModelDirect(Model3D model)
        {
            if (model == null)
            {
                return;
            }

            // in-game LIT lighting of ESL / ETS / ITA objects (does nothing unless TheRender set a context)
            Re4Lit.LitObjectLighting.ApplyForModel(model);

            GL.ActiveTexture(TextureUnit.Texture0);

            if (Globals.UseOldGL)
            {
                GL.EnableClientState(ArrayCap.VertexArray);
                GL.EnableClientState(ArrayCap.TextureCoordArray);
            }

            int currentTexture0 = -1;

            for (int i = 0; i < model.meshes.Count; i++)
            {
                if (!Model3D.CanDrawMesh(model.meshes[i])) continue;
                if (!Globals.UseOldGL)
                {
                    GL.BindVertexArray(model.meshes[i].vertexArrayObject);
                    GL.BindBuffer(BufferTarget.ElementArrayBuffer, model.meshes[i].elementBufferObject);
                }
                else
                {
                    GL.BindBuffer(BufferTarget.ArrayBuffer, model.meshes[i].vertexBufferObject);
                    GL.VertexPointer(3, VertexPointerType.Float, 5 * sizeof(float), 0);
                    GL.TexCoordPointer(2, TexCoordPointerType.Float, 5 * sizeof(float), 3 * sizeof(float));
                    GL.BindBuffer(BufferTarget.ElementArrayBuffer, model.meshes[i].elementBufferObject);
                }

                int texId = DataBase.NoTextureIdGL;
                if (model.meshTextureIdGL != null && i < model.meshTextureIdGL.Count && model.meshTextureIdGL[i] >= 0)
                {
                    texId = model.meshTextureIdGL[i];
                }

                if (texId != currentTexture0)
                {
                    GL.BindTexture(TextureTarget.Texture2D, texId);
                    currentTexture0 = texId;
                }

                GL.DrawElements(PrimitiveType.Triangles, model.meshes[i].indices.Length, DrawElementsType.UnsignedInt, 0);
            }

            if (Globals.UseOldGL)
            {
                GL.DisableClientState(ArrayCap.VertexArray);
                GL.DisableClientState(ArrayCap.TextureCoordArray);
            }
            else GL.BindVertexArray(0);
        }

        public void ClearGL()
        {
            foreach (int id in texturesGL.Values) if (id > 0) GL.DeleteTexture(id);
            texturesGL.Clear();
            Models.Clear();
        }

        public override bool Equals(object obj)
        {
            return (obj is ModelGroup mg && mg.ModelGroupName == ModelGroupName);
        }
        public override int GetHashCode()
        {
            return ModelGroupName.GetHashCode();
        }
        public override string ToString()
        {
            return ModelGroupName;
        }

    }

    /// <summary>Models by key that load themselves, used like a Dictionary.</summary>
    public class ModelTable
    {
        public delegate Model3D Loader(string key, out bool wait);

        private readonly Loader load;
        private readonly Dictionary<string, Model3D> models = new Dictionary<string, Model3D>(); // null = there is none

        public ModelTable(Loader load) { this.load = load; }

        public bool TryGetValue(string key, out Model3D model)
        {
            model = null;
            if (key == null) return false;
            if (!models.TryGetValue(key, out model))
            {
                bool wait;
                model = load(key, out wait);
                if (!wait) models[key] = model;
            }
            return model != null;
        }

        public bool ContainsKey(string key) { Model3D model; return TryGetValue(key, out model); }

        /// <summary>Only after ContainsKey.</summary>
        public Model3D this[string key]
        {
            get { Model3D model; if (!TryGetValue(key, out model)) throw new KeyNotFoundException(key); return model; }
            set { models[key] = value; }
        }

        public void Clear()
        {
            foreach (Model3D model in models.Values) if (model != null) model.ClearGL();
            models.Clear();
        }
    }
}

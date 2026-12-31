using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using System.Runtime.CompilerServices;
using OpenTK;
using OpenTK.Graphics;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class;
using Re4QuadExtremeEditor.src.Class.TreeNodeObj;
using Re4QuadExtremeEditor.src.Class.Enums;
using NewAgeTheRender;

namespace Re4QuadExtremeEditor.src
{
    /// <summary>
    /// Classe destinada a renderizar tudo no cenario (No ambiente GL);
    /// </summary>
    public static class TheRender
    {
        #region info
        /*
        Para rederização Normal usar:
        TheRender.Render(ref camMtx, ref ProjMatrix, float, Vector3);

        Para seleção de objeto usa-se a renderização "ToSelect":
        TheRender.RenderToSelect(ref camMtx, ref ProjMatrix);

        -------
        Referente a escala das coordenadas:
            Toda a escala do que esta sendo renderizado é 100 vezes menor que a escala de coordenadas dos arquivos AEV, ITA e ETS;

        Sendo para os arquivos PMD:
            * pmds de itens, inimigos e etcmodel, estão na scala 1 pra 1 no oque esta sendo renderizado,
            * os pmds dos cenarios são 10 vezes menor que os pmds citados acima.

        Para as coordenas do ESL:
            * os valores shorts das coordenadas devem ser multiplicado por 10 para estar na mesma escala que o AEV.

        Para outros arquivos:
            * caso na edição de novos arquivos, dividir as coordenadas por 100, pois estão na mesma escala que o AEV.

        -----
        Referente a renderização para a seleção:
        Todo o fundo é renderizado na cor branca (white) int: 0xFFFFFFFF
        Todo o model 3d do cenario (Room) é renderizado na cor preta (black) int: 0x000000FF

        Todos os objtos são rederizados por cores, nas quais são definidas pelo id e grupo do objeto, Sendo

        O primeiro e segundo byte da cor o ID (lineID) do objeto
        E o terceiro byte o Grupo do objeto
        E o quarto byte é 0xFF pois tem que ser uma cor solida.

        Nota: no openGL as cores vão de 0 a 1, então todos os valores devem ser divididos por 255;

        Os numeros dos grupos não podem ser 0 e 255, os outros valores podem ser usado, sendo os ja usados:
        1 = ESL
        2 = ETS
        3 = ITA
        4 = AEV
        5 = EXTRAS

        */
        #endregion


        /// <summary>
        /// "Enter Camera View" state (E shortcut in MainForm, see ToggleEnterCamView): renders
        /// the scene from the selected CAM keyframe's own eye/target/FOV instead of the free
        /// editor camera, like the Blender CAM addon's preview. Enabled/NodeId are set from
        /// MainForm; ActiveThisFrame is set here in Render() each frame and read by callers
        /// within this same frame to skip drawing the CAM camera models themselves (they'd be
        /// behind/irrelevant to the preview) and to draw the aim-line overlay instead.
        /// </summary>
        public static class CameraViewState
        {
            public static bool Enabled;
            public static ushort NodeId;
            public static bool ActiveThisFrame;
        }

        private static readonly Vector3 boundOff = new Vector3(1f, 1f, 1f);
        private static readonly Vector3 boundNoneEnemy = new Vector3(3f, 4f, 3f);
        private static readonly Vector3 boundNoneEtcModel = new Vector3(3f, 3f, 3f);
        private static readonly Vector3 boundNoneItem = new Vector3(1.5f, 1.5f, 1.5f);
        private static readonly Vector3 boundNoneEMI = new Vector3(1.0f, 1.0f, 1.0f);
        private static readonly Vector3 boundNoneRTP = new Vector3(1.15f);
        private static readonly Vector3 rtpMarkerPadding = new Vector3(0.35f);
        private static readonly Vector3 boundNoneESE = new Vector3(1.0f, 1.0f, 1.0f);
        private static readonly Vector3 boundNoneLIT = new Vector3(0.8f, 0.8f, 0.8f);
        private static readonly Vector3 boundNoneDSE = new Vector3(0.6f, 0.6f, 0.6f);
        private static readonly Vector3 boundNoneAVL = new Vector3(0.6f, 0.6f, 0.6f);
        private static readonly Vector3 boundNoneEFF_EffectGroup = new Vector3(1.0f, 1.0f, 1.0f);
        private static readonly Vector3 boundNoneEFF_EffectEntry = new Vector3(0.8f, 0.8f, 0.8f);
        private static readonly Vector3 boundNoneEFF_Table9 = new Vector3(0.6f, 0.6f, 0.6f);
        private static readonly Vector3 boundNoneExtras = new Vector3(2f, 2f, 2f);

        #region normal Render

        // Grid VAO/VBO cache: rebuilt only when the grid spacing (Globals.CamGridvalue)
        // actually changes, instead of re-issuing GL.Begin/GL.Vertex3/GL.End (immediate mode)
        // every single frame. Same VAO/VBO pattern used by Gizmo.cs (position-only, location 0).
        private static int gridVao = -1;
        private static int gridVbo = -1;
        private static int gridVertexCount = 0;
        private static int gridCachedSpacingValue = int.MinValue;

        // RTP route links: same dynamic VAO/VBO pattern as the grid, but rebuilt every
        // frame instead of cached - RTP files are small (255 nodes max, see
        // Consts.AmountLimitRTP) and links change often (add/remove/move node), so a
        // cache-invalidation check isn't worth the complexity here.
        private static int rtpLinksVao = -1;
        private static int smxBoxVao = -1;
        private static int smxBoxVbo = -1;
        private static int rtpLinksVbo = -1;

        private static void BuildGridBuffers()
        {
            float spaceBetweenTheLines = Globals.CamGridvalue / 10f;
            int lenght = 6560;
            int numberLines = (int)(lenght / spaceBetweenTheLines);
            int numberLines2 = numberLines / 2;
            float endPoint = (numberLines2 * spaceBetweenTheLines);

            List<float> verts = new List<float>((numberLines2 + 1) * 2 * 4 * 3);

            float positionX = 0;
            float positionZ = 0;
            for (int i = 0; i <= numberLines2; i++)
            {
                verts.Add(positionX); verts.Add(0); verts.Add(-endPoint);
                verts.Add(positionX); verts.Add(0); verts.Add(endPoint);

                verts.Add(-endPoint); verts.Add(0); verts.Add(positionZ);
                verts.Add(endPoint); verts.Add(0); verts.Add(positionZ);

                positionX -= spaceBetweenTheLines;
                positionZ -= spaceBetweenTheLines;
            }
            positionX = 0;
            positionZ = 0;
            for (int i = 0; i <= numberLines2; i++)
            {
                verts.Add(positionX); verts.Add(0); verts.Add(-endPoint);
                verts.Add(positionX); verts.Add(0); verts.Add(endPoint);

                verts.Add(-endPoint); verts.Add(0); verts.Add(positionZ);
                verts.Add(endPoint); verts.Add(0); verts.Add(positionZ);

                positionX += spaceBetweenTheLines;
                positionZ += spaceBetweenTheLines;
            }

            if (gridVao == -1)
            {
                gridVao = GL.GenVertexArray();
                gridVbo = GL.GenBuffer();
            }

            GL.BindVertexArray(gridVao);
            GL.BindBuffer(BufferTarget.ArrayBuffer, gridVbo);
            GL.BufferData(BufferTarget.ArrayBuffer, verts.Count * sizeof(float), verts.ToArray(), BufferUsageHint.DynamicDraw);

            int stride = 3 * sizeof(float);
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, 0);
            GL.EnableVertexAttribArray(0);

            GL.BindVertexArray(0);

            gridVertexCount = verts.Count / 3;
            gridCachedSpacingValue = Globals.CamGridvalue;
        }

        private static void drawGrid(float objY)
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
            DataBase.ShaderBoundingBox.SetVector3("mPosition", new Vector3(0, objY, 0));
            DataBase.ShaderBoundingBox.SetVector4("mColor", Globals.GL_ColorGrid);
            DataBase.ShaderBoundingBox.Start();
            GL.Disable(EnableCap.Blend);
            GL.Disable(EnableCap.Texture2D);
            GL.Disable(EnableCap.AlphaTest);
            if (Globals.CamGridvalue != 0)
            {
                if (gridVao == -1 || gridCachedSpacingValue != Globals.CamGridvalue)
                {
                    BuildGridBuffers();
                }

                GL.BindVertexArray(gridVao);
                GL.DrawArrays(PrimitiveType.Lines, 0, gridVertexCount);
                GL.BindVertexArray(0);
            }
            GL.Enable(EnableCap.Texture2D);
        }

        /// <summary>
        /// "Enter Camera View": replaces the editor camera with the selected CAM keyframe's own eye / target / roll and FOV, or with the
        /// moment of its animation that plays. The FOV is the vertical one of a 4:3 picture; the game shows its full width and cuts top and bottom. Used by the picture and by the picking
        /// pass, so a click hits what is on the screen. False = the editor camera stays.
        /// </summary>
        private static bool ApplyCameraView(ref Matrix4 camMtx, ref Matrix4 ProjMatrix, ref Vector3 cameraPosition)
        {
            if (CameraViewState.Enabled && DataBase.NodeCAM != null && DataBase.FileCAM != null)
            {
                Vector3 eye; Vector3 tgt; float fovDeg, roll;
                if (CamPlayer.TryGetView(out eye, out tgt, out fovDeg, out roll)
                    || DataBase.FileCAM.TryGetCamViewData(CameraViewState.NodeId, out eye, out tgt, out fovDeg, out roll))
                {
                    float aspect = ProjMatrix.M22 / ProjMatrix.M11;
                    if (float.IsNaN(aspect) || float.IsInfinity(aspect) || aspect <= 0.01f) { aspect = 16f / 9f; }

                    double halfFov = MathHelper.DegreesToRadians(Math.Max(1f, Math.Min(170f, fovDeg))) / 2.0;
                    float fovY = 2f * (float)Math.Atan(Math.Tan(halfFov) * (4.0 / 3.0) / aspect);
                    if (float.IsNaN(fovY) || fovY <= 0.001f || fovY >= (float)Math.PI) { fovY = MathHelper.DegreesToRadians(60f); }

                    float nearP = 0.1f; float farP = 10000f;
                    float a = ProjMatrix.M33; float b = ProjMatrix.M43;
                    if (!float.IsNaN(a) && !float.IsNaN(b) && Math.Abs(a - 1f) > 0.0001f)
                    {
                        float n = b / (a - 1f);
                        float f2 = n * (a - 1f) / (a + 1f);
                        if (!float.IsNaN(n) && !float.IsInfinity(n) && n > 0f
                          && !float.IsNaN(f2) && !float.IsInfinity(f2) && f2 > n)
                        {
                            nearP = n; farP = f2;
                        }
                    }

                    Vector3 fwd = tgt - eye;
                    float flen = fwd.Length;
                    if (flen < 0.0001f) { fwd = new Vector3(0f, 0f, 1f); }
                    else { fwd = fwd / flen; }
                    Vector3 upv = new Vector3(0f, 1f, 0f);
                    if (Math.Abs(Vector3.Dot(fwd, upv)) > 0.999f) { upv = new Vector3(0f, 0f, 1f); }
                    if (roll != 0f && !float.IsNaN(roll) && !float.IsInfinity(roll)) { upv = Vector3.Transform(upv, Quaternion.FromAxisAngle(-fwd, roll)); }

                    camMtx = Matrix4.LookAt(eye, eye + fwd, upv);
                    ProjMatrix = Matrix4.CreatePerspectiveFieldOfView(fovY, aspect, nearP, farP);
                    cameraPosition = eye;
                    return true;
                }
            }
            return false;
        }

        /// <summary>What every object of the picture expects. Without this a value left by the frame before hides whole models.</summary>
        private static void ResetState()
        {
            GL.Disable(EnableCap.CullFace);
            GL.CullFace(CullFaceMode.Back);
            GL.Enable(EnableCap.DepthTest);
            GL.DepthFunc(DepthFunction.Less);
            GL.DepthMask(true);
            GL.ColorMask(true, true, true, true);
            GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Fill);
            GL.Disable(EnableCap.Blend);
            GL.ActiveTexture(TextureUnit.Texture0);
            GL.BindVertexArray(0);
        }

        public static void Render(ref Matrix4 camMtx, ref Matrix4 ProjMatrix, float objY, Vector3 cameraPosition) 
        {
            ModelLoadBudget.BeginFrame();
            // the caller keeps these matrices between frames; since they come by ref, restore
            // the originals before returning so leaving Camera View brings the editor's own
            // FOV/orbit back untouched (see the restore just before this function returns).
            Matrix4 origCamMtx = camMtx;
            Matrix4 origProjMatrix = ProjMatrix;

            CameraViewState.ActiveThisFrame = ApplyCameraView(ref camMtx, ref ProjMatrix, ref cameraPosition);

            ResetState(); // the gizmo, the effects and the picking pass of before leave other values
            Class.Re4Eff.EnemyEffects.BeginFrame();

            GL.ClearColor(Room.InGameFogActive ? Room.InGameFogClearColor : Globals.SkyColor); // in-game fog fills the background with the fog colour
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            if (Globals.RenderRoom && DataBase.SelectedRoom != null)
            {
                DataBase.ShaderRoom.Use();
                DataBase.ShaderRoom.SetMatrix4("view", camMtx);
                DataBase.ShaderRoom.SetMatrix4("projection", ProjMatrix);
                DataBase.ShaderRoom.SetVector3("CameraPosition", cameraPosition);
                DataBase.ShaderRoom.Start();
                DataBase.SelectedRoom.Render();
                GL.Disable(EnableCap.CullFace);
            }

            DataBase.ShaderObjs.Use();
            DataBase.ShaderObjs.SetMatrix4("view", camMtx);
            DataBase.ShaderObjs.SetMatrix4("projection", ProjMatrix);
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetMatrix4("view", camMtx);
            DataBase.ShaderBoundingBox.SetMatrix4("projection", ProjMatrix);

            if (Globals.RenderEnemyESL)
            {
                RenderEnemyESL();
            }

            if (Globals.RenderExtraObjs)
            {
                RenderExtras();
            }

            if (Globals.RenderEventsAEV)
            {
                RenderAEV();
            }

            if (Globals.RenderItemsITA)
            {
                RenderITA();
            }

            if (Globals.RenderEtcmodelETS)
            {
                RenderEtcModelETS();
            }

            if (Globals.RenderFileFSE)
            {
                RenderFileFSE();
            }

            if (Globals.RenderFileSAR)
            {
                RenderFileSAR();
            }

            if (Globals.RenderFileEAR)
            {
                RenderFileEAR();
            }

            if (Globals.RenderFileEMI)
            {
                RenderFileEMI();
            }

            if (DataBase.FileSLD != null && Globals.RenderFileSLD)
            {
                SldPreview.RenderModel();
                RenderFileSLD();
            }

            if (DataBase.FileSMD != null && Globals.RenderFileSMD)
            {
                SmdEditor.RenderModels(camMtx);
                SmdEditor.RenderBoxes(false);
            }

            if (Globals.RenderFileSHD)
            {
                RenderFileSHD();
            }

            if (Globals.RenderFileBLK)
            {
                RenderFileBLK();
            }

            if (DataBase.FileSAT != null || DataBase.FileEAT != null)
            {
                CollisionRender.Render(camMtx, ProjMatrix, cameraPosition);
            }

            if (Globals.RenderFileAVL)
            {
                RenderFileAVL();
            }

            if (Globals.RenderFileRTP)
            {
                RenderFileRTP();
            }

            if (DataBase.NodeLeonSpawn != null && DataBase.NodeLeonSpawn.Data != null)
            {
                RenderLeonSpawn();
            }

            if (Globals.RenderFileESE)
            {
                RenderFileESE();
            }

            if (Globals.RenderFileLIT_Entrys)
            {
                RenderFileLIT_Entrys();
            }

            if (Globals.RenderFileLIT_Groups)
            {
                RenderFileLIT_Groups();
            }

            drawSmxSelectedBounds();

            if (Globals.RenderFileDSE)
            {
                RenderFileDSE();
            }

            // CAM render call will be re-added here in step 4 with the ported logic
            if (Globals.RenderFileCAM || Globals.RenderFileCAM_Zone)
            {
                CamZoneRender.SetupView(camMtx, ProjMatrix);
                DataBase.ShaderBoundingBox.Use();
                RenderFileCAM_Zone();
                if (!CameraViewState.ActiveThisFrame)
                {
                    RenderFileCAM_Cameras();
                }
                DataBase.ShaderBoundingBox.Use();
            }

            if (Globals.RenderFileEFFBLOB)
            {
                RenderFileEFF_EffectGroup(DataBase.NodeEFF_Table7_Effect_0);
            }

            if (Globals.RenderFileEFFBLOB)
            {
                RenderFileEFF_EffectGroup(DataBase.NodeEFF_Table8_Effect_1);
            }

            Class.Re4Eff.EffPlayback.Update();
            if (Globals.RenderFileEFFBLOB)
            {
                RenderFileEFF_EffectEntry();
            }

            if (Globals.RenderFileEFFBLOB)
            {
                RenderFileEFF_Table9();
            }

            if (((Globals.RenderFileEFFBLOB && Globals.EffShowInGame) || Globals.ItemAuraShowInGame || Globals.ShowEnemyEffects) && !Globals.UseOldGL)
            {
                Class.Re4Eff.EffInGame.Render(camMtx, ProjMatrix, cameraPosition);
            }

            Class.Re4Lit.LitScreenFilter.Render(ProjMatrix);

            // NOTE: DSE has no position data in the file format itself (confirmed against the
            // official NewAge reference implementation), so every DSE entry is drawn as a small
            // marker at the world origin (0,0,0) just to indicate its presence/amount - it is not
            // a real in-game location. LIT_Groups similarly has no spatial data and stays unrendered;
            // its Hide toggle remains wired for consistency but has no visual effect.

            if (Globals.CamGridEnable)
            {
                drawGrid(objY);
            }

            RenderBadLocks();
            RenderPosTriggerZoneBox();
            RenderTriggerZoneCorners(camMtx, ProjMatrix);
            RenderCollisionCorners(camMtx, ProjMatrix, cameraPosition);
            if (Class.Map.SmdParts.Active) Class.Map.SmdParts.Render(camMtx, ProjMatrix);

            // while inside the camera view keep the aim line and the small target marker
            // visible, so it is clear where the camera looks even though its own model isn't
            // drawn (see the RenderFileCAM_Cameras skip above). Drawn with the CURRENT (swapped-
            // in preview) camMtx/ProjMatrix, not the original editor ones - from inside the
            // preview itself, the line points straight out toward the target, which is exactly
            // the point.
            if (CameraViewState.ActiveThisFrame)
            {
                DrawCamViewAimOverlay();
            }

            // hand the untouched editor matrices back to the caller
            camMtx = origCamMtx;
            ProjMatrix = origProjMatrix;

            GL.Finish();
            ModelLoadBudget.EndFrame();
        }

        /// <summary>
        /// Small visual aid while Camera View is active: a line from the CAM keyframe's eye to
        /// its target, plus a small wireframe box marker at the target point, drawn with the
        /// editor's OWN camera/projection (origCamMtx/origProjMatrix - passed in from Render, not
        /// the swapped-in preview ones) since the preview view itself has no reason to show
        /// these (they'd just be centered dead in the middle of the screen).
        /// </summary>
        private static void DrawCamViewAimOverlay()
        {
            Vector3 eye; Vector3 tgt; float fovDeg, roll;
            if (CamPlayer.Playing || !DataBase.FileCAM.TryGetCamViewData(CameraViewState.NodeId, out eye, out tgt, out fovDeg, out roll))
            {
                return;
            }
            Vector4 c = new Vector4(1f, 0.85f, 0.1f, 1f);
            CamZoneRender.DrawLines(new float[]
            {
                eye.X, eye.Y, eye.Z,
                tgt.X, tgt.Y, tgt.Z,
            }, c);

            float s = 0.6f;
            float x0 = tgt.X - s; float x1 = tgt.X + s;
            float y0 = tgt.Y - s; float y1 = tgt.Y + s;
            float z0 = tgt.Z - s; float z1 = tgt.Z + s;
            List<float> box = new List<float>(24 * 3);
            Action<Vector3, Vector3> seg = delegate (Vector3 p, Vector3 q)
            {
                box.Add(p.X); box.Add(p.Y); box.Add(p.Z);
                box.Add(q.X); box.Add(q.Y); box.Add(q.Z);
            };
            Vector3 p000 = new Vector3(x0, y0, z0); Vector3 p100 = new Vector3(x1, y0, z0);
            Vector3 p010 = new Vector3(x0, y1, z0); Vector3 p110 = new Vector3(x1, y1, z0);
            Vector3 p001 = new Vector3(x0, y0, z1); Vector3 p101 = new Vector3(x1, y0, z1);
            Vector3 p011 = new Vector3(x0, y1, z1); Vector3 p111 = new Vector3(x1, y1, z1);
            seg(p000, p100); seg(p010, p110); seg(p001, p101); seg(p011, p111);
            seg(p000, p010); seg(p100, p110); seg(p001, p011); seg(p101, p111);
            seg(p000, p001); seg(p100, p101); seg(p010, p011); seg(p110, p111);
            CamZoneRender.DrawLines(box.ToArray(), c);
        }
       
        private static void RenderEnemyESL()
        {
            Vector4 mColor = Globals.GL_ColorESL;
            Vector4 mColorSelected = Globals.GL_ColorSelected;

            DataBase.ShaderObjs.Use();
            DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.Use();      
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);

            foreach (TreeNode item in DataBase.NodeESL.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;
                ushort EnemiesID = DataBase.NodeESL.MethodsForGL.GetEnemyModelID(ID);
                ushort EnemyRoom = DataBase.NodeESL.MethodsForGL.GetEnemyRoom(ID);
                byte EnableState = DataBase.NodeESL.MethodsForGL.GetEnableState(ID);

                if (Globals.RenderDisabledEnemy || !Utils.IsDelayedEslSpawn(EnableState))
                {
                    if (Globals.RenderDontShowOnlyDefinedRoom || EnemyRoom == Globals.RenderEnemyFromDefinedRoom)
                    {

                        DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.SetMatrix4("mRotation", DataBase.NodeESL.MethodsForGL.GetRotation(ID));
                        DataBase.ShaderBoundingBox.SetVector3("mScale", DataBase.NodeESL.MethodsForGL.GetPreviewScale(ID));
                        DataBase.ShaderBoundingBox.SetAltRotation(DataBase.NodeESL.MethodsForGL.GetOldRotation(ID));
                        DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeESL.MethodsForGL.GetPosition(ID));
                        DataBase.ShaderBoundingBox.SetVector4("mColor", !Utils.IsDelayedEslSpawn(EnableState) ? mColor : Globals.GL_ColorDisabled);
                        if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                        {
                            DataBase.ShaderBoundingBox.SetVector4("mColor", mColorSelected);
                        }

                        DataBase.ShaderObjs.Use();
                        DataBase.ShaderObjs.SetMatrix4("mRotation", DataBase.NodeESL.MethodsForGL.GetRotation(ID));
                        DataBase.ShaderObjs.SetVector3("mScale", DataBase.NodeESL.MethodsForGL.GetPreviewScale(ID));
                        DataBase.ShaderObjs.SetAltRotation(DataBase.NodeESL.MethodsForGL.GetOldRotation(ID));
                        DataBase.ShaderObjs.SetVector3("mPosition", DataBase.NodeESL.MethodsForGL.GetPosition(ID));
                        Class.Re4Lit.LitObjectLighting.SetContext(Class.Re4Lit.LitObjectKind.Enemy, DataBase.NodeESL.MethodsForGL.GetPosition(ID), DataBase.NodeESL.MethodsForGL.GetRotation(ID), DataBase.NodeESL.MethodsForGL.GetPreviewScale(ID), -1);

                        // "Master EM (BIN)": model from emXX.udas; falls back to the Xfile model below.
                        Class.EmModels.Enemy emModel = Globals.LoadModelEnemyBin ? Class.EmModels.GetOrLoad(EnemiesID, DataBase.NodeESL.MethodsForGL.GetEnemyFlags(ID), DataBase.NodeESL.MethodsForGL.GetEnemySet(ID)) : null;

                        if (!DataBase.EnemiesIDs.ContainsKey(EnemiesID))
                        {
                            string eId = EnemiesID.ToString("X4");
                            eId = eId[0].ToString() + eId[1].ToString() + "FF";
                            EnemiesID = ushort.Parse(eId, System.Globalization.NumberStyles.HexNumber);
                        }

                        if (emModel != null)
                        {
                            Class.Re4Eff.EnemyEffects.Add(emModel, DataBase.NodeESL.MethodsForGL.GetPosition(ID), DataBase.NodeESL.MethodsForGL.GetRotation(ID), DataBase.NodeESL.MethodsForGL.GetPreviewScale(ID));
                            DataBase.ShaderObjs.Start();
                            foreach (Class.Model3D part in emModel.Parts) { Class.ModelGroup.RenderModelDirect(part); }

                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw(emModel.Upper + boundOff, emModel.Lower - boundOff);
                        }
                        else if (DataBase.EnemiesIDs.ContainsKey(EnemiesID) && !DataBase.EnemiesIDs[EnemiesID].UseInternalModel && DataBase.EnemiesModels.Models.ContainsKey(DataBase.EnemiesIDs[EnemiesID].ModelKey))
                        {
                            DataBase.ShaderObjs.Start();
                            DataBase.EnemiesModels.RenderModel(DataBase.EnemiesIDs[EnemiesID].ModelKey);

                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw(DataBase.EnemiesModels.Models[DataBase.EnemiesIDs[EnemiesID].ModelKey].UpperBoundary + boundOff, DataBase.EnemiesModels.Models[DataBase.EnemiesIDs[EnemiesID].ModelKey].LowerBoundary - boundOff);
                        }
                        else if (DataBase.EnemiesIDs.ContainsKey(EnemiesID) && DataBase.EnemiesIDs[EnemiesID].UseInternalModel && DataBase.InternalModels.Models.ContainsKey(DataBase.EnemiesIDs[EnemiesID].ModelKey))
                        {
                            DataBase.ShaderObjs.Start();
                            DataBase.InternalModels.RenderModel(DataBase.EnemiesIDs[EnemiesID].ModelKey);

                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw(DataBase.InternalModels.Models[DataBase.EnemiesIDs[EnemiesID].ModelKey].UpperBoundary + boundOff, DataBase.InternalModels.Models[DataBase.EnemiesIDs[EnemiesID].ModelKey].LowerBoundary - boundOff);
                        }
                        else
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw(boundNoneEnemy, -boundNoneEnemy);
                        }


                    }
                }

            }

            Class.Re4Lit.LitObjectLighting.ClearContext();
            DataBase.ShaderObjs.Use();
            DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One); // do not leak an enemy scale into the next renderer
        }

        private static void RenderEtcModelETS()
        {         
            Vector4 mColor = Globals.GL_ColorETS;
            Vector4 mColorSelected = Globals.GL_ColorSelected;

            foreach (TreeNode item in DataBase.NodeETS.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                Vector3 boundOffFix = boundOff;
                Vector3 scale = DataBase.NodeETS.MethodsForGL.GetScale(ID);
                if (scale.X < 0) { boundOffFix.X *= -1; }
                if (scale.Y < 0) { boundOffFix.Y *= -1; }
                if (scale.Z < 0) { boundOffFix.Z *= -1; }

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", DataBase.NodeETS.MethodsForGL.GetAngle(ID));
                DataBase.ShaderBoundingBox.SetAltRotation(DataBase.NodeETS.MethodsForGL.GetOldRotation(ID));
                DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeETS.MethodsForGL.GetPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                {
                    DataBase.ShaderBoundingBox.SetVector4("mColor", mColorSelected);
                }

                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.SetVector3("mScale", DataBase.NodeETS.MethodsForGL.GetScale(ID));
                DataBase.ShaderObjs.SetMatrix4("mRotation", DataBase.NodeETS.MethodsForGL.GetAngle(ID));
                DataBase.ShaderObjs.SetAltRotation(DataBase.NodeETS.MethodsForGL.GetOldRotation(ID));
                DataBase.ShaderObjs.SetVector3("mPosition", DataBase.NodeETS.MethodsForGL.GetPosition(ID));
                Class.Re4Lit.LitObjectLighting.SetContext(Class.Re4Lit.LitObjectKind.EtcModel, DataBase.NodeETS.MethodsForGL.GetPosition(ID), DataBase.NodeETS.MethodsForGL.GetAngle(ID), DataBase.NodeETS.MethodsForGL.GetScale(ID),
                    DataBase.NodeETS.PropertyMethods != null && DataBase.NodeETS.PropertyMethods.ReturnETS_ID != null ? (int)DataBase.NodeETS.PropertyMethods.ReturnETS_ID(ID) : -1);

                ushort EtcModelID = DataBase.NodeETS.MethodsForGL.GetEtcModelID(ID);

                // "Master ETM (Data)": model from 0000.ETM; if it can't be loaded, falls back to the Xfile model below.
                Class.Model3D etmLinkedModel = null;
                if (Globals.LoadModelEts != Class.Enums.LoadModelEtsMode.Xfile
                    && DataBase.EtcModelIDs.ContainsKey(EtcModelID) && !DataBase.EtcModelIDs[EtcModelID].UseInternalModel)
                {
                    etmLinkedModel = Class.EtmModels.GetOrLoadModel(EtcModelID);
                }

                if (etmLinkedModel != null)
                {
                    DataBase.ShaderObjs.Start();
                    Class.ModelGroup.RenderModelDirect(etmLinkedModel);

                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw((etmLinkedModel.UpperBoundary * DataBase.NodeETS.MethodsForGL.GetScale(ID)) + boundOffFix, (etmLinkedModel.LowerBoundary * DataBase.NodeETS.MethodsForGL.GetScale(ID)) - boundOffFix);
                }
                else if (DataBase.EtcModelIDs.ContainsKey(EtcModelID) && !DataBase.EtcModelIDs[EtcModelID].UseInternalModel && DataBase.EtcModels.Models.ContainsKey(DataBase.EtcModelIDs[EtcModelID].ModelKey))
                {
                    DataBase.ShaderObjs.Start();
                    DataBase.EtcModels.RenderModel(DataBase.EtcModelIDs[EtcModelID].ModelKey);

                    //DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw((DataBase.EtcModels.Models[DataBase.EtcModelIDs[EtcModelID].ModelKey].UpperBoundary * DataBase.NodeETS.MethodsForGL.GetScale(ID)) + boundOffFix, (DataBase.EtcModels.Models[DataBase.EtcModelIDs[EtcModelID].ModelKey].LowerBoundary * DataBase.NodeETS.MethodsForGL.GetScale(ID)) - boundOffFix);
                }
                else if (DataBase.EtcModelIDs.ContainsKey(EtcModelID) && DataBase.EtcModelIDs[EtcModelID].UseInternalModel && DataBase.InternalModels.Models.ContainsKey(DataBase.EtcModelIDs[EtcModelID].ModelKey))
                {
                    DataBase.ShaderObjs.Start();
                    DataBase.InternalModels.RenderModel(DataBase.EtcModelIDs[EtcModelID].ModelKey);

                    //DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw((DataBase.InternalModels.Models[DataBase.EtcModelIDs[EtcModelID].ModelKey].UpperBoundary * DataBase.NodeETS.MethodsForGL.GetScale(ID)) + boundOffFix, (DataBase.InternalModels.Models[DataBase.EtcModelIDs[EtcModelID].ModelKey].LowerBoundary * DataBase.NodeETS.MethodsForGL.GetScale(ID)) - boundOffFix);
                }
                else
                {
                    //DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(boundNoneEtcModel, -boundNoneEtcModel);
                }

            }

            Class.Re4Lit.LitObjectLighting.ClearContext();
        }

        private static void RenderITA() 
        {
            foreach (TreeNode item in DataBase.NodeITA.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                RenderSpecial((Object3D)item, DataBase.NodeITA.MethodsForGL);
            }
        }

        private static void RenderFileFSE()
        {
            foreach (TreeNode item in DataBase.NodeFSE.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                RenderTriggerZoneOnlyGroup((Object3D)item, DataBase.NodeFSE.MethodsForGL, Globals.GL_ColorFSE);
            }
        }

        private static void RenderFileSAR()
        {
            foreach (TreeNode item in DataBase.NodeSAR.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                RenderTriggerZoneOnlyGroup((Object3D)item, DataBase.NodeSAR.MethodsForGL, Globals.GL_ColorSAR);
            }
        }

        private static void RenderFileEAR()
        {
            foreach (TreeNode item in DataBase.NodeEAR.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                RenderTriggerZoneOnlyGroup((Object3D)item, DataBase.NodeEAR.MethodsForGL, Globals.GL_ColorEAR);
            }
        }

        private static void RenderFileCAM_Zone()
        {
            if (!Globals.RenderFileCAM_Zone || DataBase.NodeCAM_Zone.MethodsForGL == null) { return; }
            foreach (TreeNode item in DataBase.NodeCAM_Zone.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                RenderTriggerZoneOnlyGroup((Object3D)item, DataBase.NodeCAM_Zone.MethodsForGL, Globals.GL_ColorCAM_ZONE);
            }
        }

        /// <summary>The CAM cameras: see CamModel for the shape.</summary>
        private static void RenderFileCAM_Cameras()
        {
            if (!Globals.RenderFileCAM || DataBase.NodeCAM.MethodsForGL == null) { return; }

            CamModel.Begin();
            foreach (TreeNode item in DataBase.NodeCAM.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                Object3D node = (Object3D)item;
                if (!DataBase.NodeCAM.MethodsForGL.GetHasData(node.ObjLineRef)) { continue; }
                CamModel.Add(CamShape(node.ObjLineRef), DataBase.SelectedNodes.ContainsKey(item.GetHashCode()), SubSelection.CamPartOf(node), Globals.GL_ColorSelected);
            }
            CamModel.Flush();
        }

        private static CamModel.Shape CamShape(ushort ID)
        {
            var methods = DataBase.NodeCAM.PropertyMethods;
            // the "zoom" value of a keyframe is the roll of the camera, in degrees
            return CamModel.Build(DataBase.NodeCAM.MethodsForGL.GetCameraPosition(ID), DataBase.NodeCAM.MethodsForGL.GetCameraTarget(ID),
                methods != null && methods.ReturnFov != null ? methods.ReturnFov(ID) : CamModel.DefaultFovDeg,
                methods != null && methods.ReturnZoom != null ? methods.ReturnZoom(ID) : 0f,
                DataBase.FileCAM?.HasDirection(ID) == true);
        }

        // ===== BadLock by Player7z (View > Special Options) =====

        private static readonly Vector3 BadLockBox = new Vector3(1f, 1.5f, 0.5f); // when there is no model

        private static IEnumerable<KeyValuePair<Object3D, BadLock.Placement>> BadLocks()
        {
            if (!BadLock.Visible || !Globals.RenderEventsAEV) yield break;
            foreach (TreeNode item in DataBase.NodeAEV.Nodes)
            {
                Object3D node = item as Object3D;
                BadLock.Placement place;
                if (node == null || DataBase.HiddenNodes.ContainsKey(item.GetHashCode()) || !BadLock.TryPlace(node.ObjLineRef, out place)) continue;
                yield return new KeyValuePair<Object3D, BadLock.Placement>(node, place);
            }
        }

        private static void RenderBadLocks()
        {
            foreach (var pair in BadLocks())
            {
                BadLock.Placement p = pair.Value;
                Matrix4 rotation = new Matrix4(p.Rotation);
                Vector3 angles = BadLock.ToAngles(p.Rotation);
                OldRotation old = new OldRotation(angles.X, angles.Y, angles.Z, ObjRotationOrder.RotationXYZ);
                Vector3 scale = new Vector3(p.Scale);
                Model3D model = BadLock.GetModel(p.Chain, p.Model);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", rotation);
                DataBase.ShaderBoundingBox.SetAltRotation(old);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", p.Position);
                DataBase.ShaderBoundingBox.SetVector4("mColor", DataBase.SelectedNodes.ContainsKey(pair.Key.GetHashCode()) ? Globals.GL_ColorSelected
                    : DataBase.NodeAEV.MethodsForGL.GetIsEnabled(pair.Key.ObjLineRef) ? Globals.GL_ColorAEV : Globals.GL_ColorDisabled);

                if (model != null)
                {
                    DataBase.ShaderObjs.Use();
                    DataBase.ShaderObjs.SetVector3("mScale", scale);
                    DataBase.ShaderObjs.SetMatrix4("mRotation", rotation);
                    DataBase.ShaderObjs.SetAltRotation(old);
                    DataBase.ShaderObjs.SetVector3("mPosition", p.Position);
                    Class.Re4Lit.LitObjectLighting.SetContext(Class.Re4Lit.LitObjectKind.EtcModel, p.Position, rotation, scale, -1);
                    DataBase.ShaderObjs.Start();
                    ModelGroup.RenderModelDirect(model);
                }

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.Start();
                Vector3 edge = new Vector3(0.05f);
                if (model != null) BoundingBox.draw(model.UpperBoundary * p.Scale + edge, model.LowerBoundary * p.Scale - edge);
                else BoundingBox.draw(BadLockBox * p.Scale, -BadLockBox * p.Scale);
            }
            Class.Re4Lit.LitObjectLighting.ClearContext();
            DataBase.ShaderBoundingBox.Use();
        }

        private static void RenderBadLocks_ToSelect(Matrix4 camMtx, Matrix4 ProjMatrix)
        {
            if (!BadLock.Visible) return;
            CamZoneRender.SetupView(camMtx, ProjMatrix);
            // a door is picked by its whole box and the lock is inside it
            GL.Disable(EnableCap.DepthTest);
            foreach (var pair in BadLocks())
            {
                Vector4 color = PickColor(pair.Key.ObjLineRef, SubSelection.PickBadLock);
                BadLock.Placement p = pair.Value;
                Model3D model = BadLock.GetModel(p.Chain, p.Model);
                if (p.Chain && model != null)
                {
                    CamZoneRender.DrawTrianglesOpaque(BadLock.WorldTriangles(model, p), color);
                    continue;
                }
                Vector3 upper = model != null ? model.UpperBoundary : BadLockBox, lower = model != null ? model.LowerBoundary : -BadLockBox;
                Vector3 half = (upper - lower) * (0.5f * p.Scale), middle = (upper + lower) * (0.5f * p.Scale);
                middle = p.Position + p.Rotation.Row0 * middle.X + p.Rotation.Row1 * middle.Y + p.Rotation.Row2 * middle.Z;
                CamZoneRender.DrawTrianglesOpaque(CamModel.BoxTriangles(middle, p.Rotation.Row0 * half.X, p.Rotation.Row1 * half.Y, p.Rotation.Row2 * half.Z), color);
            }
            GL.Enable(EnableCap.DepthTest);
            DataBase.ShaderBoundingBox.Use();
        }

        // ===== trigger zone corners (View > Special Options) =====

        private const float CornerHalfSize = 0.6f;
        private static readonly Vector4 CornerColor = Utils.ColorToVector4(Color.DimGray), CornerEdge = Utils.ColorToVector4(Color.LightGray),
            CornerSelected = Utils.ColorToVector4(Color.Orange), CornerSelectedEdge = Utils.ColorToVector4(Color.LightYellow), CornerSnapped = Utils.ColorToVector4(Color.LimeGreen);

        /// <summary>Lists whose zones are visible, with the number they have in the picking pass.</summary>
        private static IEnumerable<KeyValuePair<int, TreeNode>> ListsWithCorners()
        {
            if (Globals.RenderItemsITA) yield return new KeyValuePair<int, TreeNode>(3, DataBase.NodeITA);
            if (Globals.RenderEventsAEV) yield return new KeyValuePair<int, TreeNode>(4, DataBase.NodeAEV);
            if (Globals.RenderExtraObjs) yield return new KeyValuePair<int, TreeNode>(5, DataBase.NodeEXTRAS);
            if (Globals.RenderFileFSE) yield return new KeyValuePair<int, TreeNode>(13, DataBase.NodeFSE);
            if (Globals.RenderFileSAR) yield return new KeyValuePair<int, TreeNode>(14, DataBase.NodeSAR);
            if (Globals.RenderFileEAR) yield return new KeyValuePair<int, TreeNode>(15, DataBase.NodeEAR);
            if (Globals.RenderFileCAM_Zone) yield return new KeyValuePair<int, TreeNode>(20, DataBase.NodeCAM_Zone);
        }

        private static void ForEachCornerObject(Action<int, Object3D, Vector3[]> action)
        {
            foreach (var list in ListsWithCorners())
            {
                if (list.Value == null) continue;
                foreach (TreeNode item in list.Value.Nodes)
                {
                    Object3D node = item as Object3D;
                    if (node == null || DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                    var special = node.Parent as SpecialNodeGroup;
                    if (special != null && !(special.PropertyMethods.GetSpecialType(node.ObjLineRef) == SpecialType.T03_Items ? Globals.RenderItemTriggerZone : Globals.RenderSpecialTriggerZone)) continue;
                    Vector3[] corners = TriggerZonePoints.Of(node);
                    if (corners != null) action(list.Key, node, corners);
                }
            }
        }

        private static void RenderTriggerZoneCorners(Matrix4 camMtx, Matrix4 ProjMatrix)
        {
            if (!Globals.RenderTriggerZonePoints) return;
            CamZoneRender.SetupView(camMtx, ProjMatrix);
            CamModel.Begin();
            ForEachCornerObject((listId, node, corners) =>
            {
                int selected = SubSelection.CornersOf(node);
                for (int i = 0; i < 4; i++)
                {
                    bool on = (selected & (1 << i)) != 0;
                    CamModel.AddMarker(corners[i], CornerHalfSize, on ? CornerSelected : CornerColor, on ? CornerSelectedEdge : CornerEdge);
                }
            });
            CamModel.Flush();
            DataBase.ShaderBoundingBox.Use();
        }

        /// <summary>The corners of the selected SAT / EAT faces, always the same size on the screen and in front of the walls.</summary>
        private static void RenderCollisionCorners(Matrix4 camMtx, Matrix4 ProjMatrix, Vector3 cameraPosition)
        {
            var faces = CollisionCorners.Faces();
            if (faces.Count == 0) return;
            CamZoneRender.SetupView(camMtx, ProjMatrix);
            CamModel.Begin();
            Action<Vector3, bool, bool> add = (at, on, snapped) => CamModel.AddMarker(at, Math.Max(0.02f, (at - cameraPosition).Length * (snapped ? 0.012f : 0.0085f)),
                snapped ? CornerSnapped : on ? CornerSelected : CornerColor, on || snapped ? CornerSelectedEdge : CornerEdge);
            foreach (Object3D face in faces)
            {
                Vector3[] corners = CollisionCorners.Of(face);
                int selected = SubSelection.CornersOf(face);
                for (int i = 0; corners != null && i < 3; i++) add(corners[i], (selected & (1 << i)) != 0, false);
            }
            if (CollisionCorners.SnappedTo.HasValue) add(CollisionCorners.SnappedTo.Value, false, true);
            GL.Disable(EnableCap.DepthTest);
            CamModel.Flush();
            GL.Enable(EnableCap.DepthTest);
            DataBase.ShaderBoundingBox.Use();
        }

        private static Vector4 PickColor(ushort ID, int blue) { return new Vector4((ID & 0xFF) / 255f, (ID >> 8) / 255f, blue / 255f, 1f); }

        private static void RenderTriggerZoneCorners_ToSelect(Matrix4 camMtx, Matrix4 ProjMatrix)
        {
            if (!Globals.RenderTriggerZonePoints) return;
            CamZoneRender.SetupView(camMtx, ProjMatrix);
            ForEachCornerObject((listId, node, corners) =>
            {
                for (int i = 0; i < 4; i++)
                {
                    CamZoneRender.DrawTrianglesOpaque(CamModel.MarkerTriangles(corners[i], CornerHalfSize), PickColor(node.ObjLineRef, SubSelection.CornerPickId(listId, i)));
                }
            });
            DataBase.ShaderBoundingBox.Use();
        }

        /// <summary>
        /// Renders a trigger-zone-only group (FSE/SAR/EAR) as a filled zone outline, matching
        /// the same drawing primitives used for AEV/ITA trigger zones (BoundingBox.drawTriggerZone*).
        /// These types have no separate "object" model to render, only the zone itself.
        /// </summary>
        /// <summary>
        /// Draws the trigger zone for FSE/SAR/EAR matching AEV's exact look: an outline
        /// (drawTriggerZone/drawCircleTriggerZone) plus a very light transparent fill
        /// (alpha 0.1, same as AEV's RenderPosTriggerZoneBoxSubPart) drawn right after it —
        /// while keeping each type's own base color (LightCyan/Cyan/DodgerBlue) instead of
        /// AEV's green.
        /// </summary>
        private static void RenderTriggerZoneOnlyGroup(Object3D item, Class.ObjMethods.BaseTriggerZoneMethodsForGL MethodsForGL, Vector4 mColor)
        {
            ushort ID = item.ObjLineRef;

            if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
            {
                mColor = Globals.GL_ColorSelected;
            }

            TriggerZoneCategory category = MethodsForGL.GetZoneCategory(ID);

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
            DataBase.ShaderBoundingBox.SetVector3("mPosition", Vector3.Zero);

            // outline pass (solid color, alpha 1)
            DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
            DataBase.ShaderBoundingBox.Start();
            if (category == TriggerZoneCategory.Category01)
            {
                BoundingBox.drawTriggerZone(MethodsForGL.GetTriggerZone(ID));
            }
            else if (category == TriggerZoneCategory.Category02)
            {
                Vector2[] v = MethodsForGL.GetCircleTriggerZone(ID);
                BoundingBox.drawCircleTriggerZone(v[0], v[1], v[2].X);
            }

            // light transparent fill pass (alpha 0.1), same look as AEV
            Vector4 fillColor = mColor;
            fillColor.W = 0.1f;
            DataBase.ShaderBoundingBox.SetVector4("mColor", fillColor);
            DataBase.ShaderBoundingBox.Start();
            // Editor volumes are translucent and must not hide objects drawn behind them.
            GL.DepthMask(false);
            try
            {
                if (category == TriggerZoneCategory.Category01)
                {
                    BoundingBox.drawTriggerZone_TransparentSolid(MethodsForGL.GetTriggerZone(ID));
                }
                else if (category == TriggerZoneCategory.Category02)
                {
                    Vector2[] v = MethodsForGL.GetCircleTriggerZone(ID);
                    BoundingBox.drawCircleTriggerZone_TransparentSolid(v[0], v[1], v[2].X);
                }
            }
            finally { GL.DepthMask(true); }
        }

        // ===== SHD (static room objects): a box per entry with the entry's position / rotation / scale =====

        private static readonly Vector3 shdBox = new Vector3(1f, 1f, 1f);

        private static void RenderFileSHD()
        {
            if (DataBase.FileSHD == null) return;

            DataBase.ShaderBoundingBox.Use();
            foreach (TreeNode item in DataBase.NodeSHD.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;
                if (!DataBase.FileSHD.Lines.ContainsKey(ID)) continue;

                Vector4 mColor = Globals.GL_ColorSHD;
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode())) mColor = Globals.GL_ColorSelected;

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", DataBase.FileSHD.GetScale(ID));
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", DataBase.FileSHD.GetAngle(ID));
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.FileSHD.GetPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw(shdBox, -shdBox);
            }
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
        }

        // ===== SLD (Slide System): the BIN/TPL model is drawn by SldPreview; here the selectable marker box =====

        private static readonly Vector3 sldBox = new Vector3(0.35f, 0.35f, 0.35f);

        // selection volume = the model's own bounds (small marker box when no model is loaded)
        private static Vector3 SldUpper() { return SldPreview.Model != null ? SldPreview.Model.UpperBoundary : sldBox; }
        private static Vector3 SldLower() { return SldPreview.Model != null ? SldPreview.Model.LowerBoundary : -sldBox; }

        private static void RenderFileSLD()
        {
            if (DataBase.FileSLD == null) return;

            foreach (TreeNode item in DataBase.NodeSLD.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;
                if (!DataBase.FileSLD.Lines.ContainsKey(ID)) continue;
                Vector3 sldPosition;
                Matrix4 sldRotation;
                SldPreview.GetShownPose(DataBase.FileSLD, ID, out sldPosition, out sldRotation);

                Vector4 mColor = Globals.GL_ColorSLD;
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode())) mColor = Globals.GL_ColorSelected;

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", sldRotation);
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", sldPosition);
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw(SldUpper(), SldLower());
            }
        }

        private static void RenderFileSLD_ToSelect()
        {
            if (DataBase.FileSLD == null) return;

            foreach (TreeNode item in DataBase.NodeSLD.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;
                if (!DataBase.FileSLD.Lines.ContainsKey(ID)) continue;
                Vector3 sldPosition;
                Matrix4 sldRotation;
                SldPreview.GetShownPose(DataBase.FileSLD, ID, out sldPosition, out sldRotation);

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)25 / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", sldRotation);
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", sldPosition);
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw_solid(SldUpper(), SldLower());
            }
        }

        private static void RenderFileSHD_ToSelect()
        {
            if (DataBase.FileSHD == null) return;

            DataBase.ShaderBoundingBox.Use();
            foreach (TreeNode item in DataBase.NodeSHD.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;
                if (!DataBase.FileSHD.Lines.ContainsKey(ID)) continue;

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)23 / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", DataBase.FileSHD.GetScale(ID));
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", DataBase.FileSHD.GetAngle(ID));
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.FileSHD.GetPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw_solid(shdBox, -shdBox);
            }
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
        }

        // ===== BLK area volumes: drawn exactly like AEV trigger zones (same renderer), only another color =====

        private static void RenderFileBLK()
        {
            if (DataBase.FileBLK == null || DataBase.NodeBLKVolume.MethodsForGL == null) return;
            foreach (TreeNode item in DataBase.NodeBLKVolume.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;
                if (!DataBase.FileBLK.Volume.ContainsKey(ID)) continue;

                // disabled volumes (Flags bit0 = 0) are drawn gray
                Vector4 color = (DataBase.FileBLK.Volume[ID][0x34] & 1) == 0 ? new Vector4(0.5f, 0.5f, 0.5f, 1f) : Globals.GL_ColorBLK;
                RenderTriggerZoneOnlyGroup((Object3D)item, DataBase.NodeBLKVolume.MethodsForGL, color);
            }
        }

        private static void RenderFileBLK_ToSelect()
        {
            if (DataBase.FileBLK == null || DataBase.NodeBLKVolume.MethodsForGL == null) return;
            foreach (TreeNode item in DataBase.NodeBLKVolume.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                RenderTriggerZoneOnlyGroup_ToSelect((Object3D)item, DataBase.NodeBLKVolume.MethodsForGL, 24);
            }
        }

        private static void RenderFileFSE_ToSelect()
        {
            foreach (TreeNode item in DataBase.NodeFSE.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                RenderTriggerZoneOnlyGroup_ToSelect((Object3D)item, DataBase.NodeFSE.MethodsForGL, 13);
            }
        }

        private static void RenderFileSAR_ToSelect()
        {
            foreach (TreeNode item in DataBase.NodeSAR.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                RenderTriggerZoneOnlyGroup_ToSelect((Object3D)item, DataBase.NodeSAR.MethodsForGL, 14);
            }
        }

        private static void RenderFileEAR_ToSelect()
        {
            foreach (TreeNode item in DataBase.NodeEAR.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                RenderTriggerZoneOnlyGroup_ToSelect((Object3D)item, DataBase.NodeEAR.MethodsForGL, 15);
            }
        }

        private static void RenderFileCAM_Zone_ToSelect()
        {
            if (!Globals.RenderFileCAM_Zone || DataBase.NodeCAM_Zone.MethodsForGL == null) { return; }
            foreach (TreeNode item in DataBase.NodeCAM_Zone.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                RenderTriggerZoneOnlyGroup_ToSelect((Object3D)item, DataBase.NodeCAM_Zone.MethodsForGL, 20);
            }
        }

        /// <summary>
        /// Selection-pass counterpart to RenderTriggerZoneOnlyGroup: draws the same zone shape
        /// but fully opaque and color-coded by (LineID, LineID, listId) so it can be picked via
        /// GL.ReadPixels, matching the pattern used for every other pickable object type.
        /// </summary>
        private static void RenderTriggerZoneOnlyGroup_ToSelect(Object3D item, Class.ObjMethods.BaseTriggerZoneMethodsForGL MethodsForGL, int listId)
        {
            ushort ID = item.ObjLineRef;

            byte[] partColor = BitConverter.GetBytes(ID);
            Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)listId / 255, 1f);

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
            DataBase.ShaderBoundingBox.SetVector3("mPosition", Vector3.Zero);
            DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
            DataBase.ShaderBoundingBox.Start();

            TriggerZoneCategory category = MethodsForGL.GetZoneCategory(ID);
            if (category == TriggerZoneCategory.Category01)
            {
                BoundingBox.drawTriggerZone_solid(MethodsForGL.GetTriggerZone(ID));
            }
            else if (category == TriggerZoneCategory.Category02)
            {
                Vector2[] v = MethodsForGL.GetCircleTriggerZone(ID);
                BoundingBox.drawCircleTriggerZone_solid(v[0], v[1], v[2].X);
            }
        }

        private static void RenderFileEMI()
        {
            DataBase.ShaderObjs.Use();
            DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);

            foreach (TreeNode item in DataBase.NodeEMI.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                Vector4 mColor = Globals.GL_ColorEMI;
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                {
                    mColor = Globals.GL_ColorSelected;
                }

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", DataBase.NodeEMI.MethodsForGL.GetAngle(ID));
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeEMI.MethodsForGL.GetPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
                DataBase.ShaderObjs.SetMatrix4("mRotation", DataBase.NodeEMI.MethodsForGL.GetAngle(ID));
                DataBase.ShaderObjs.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderObjs.SetVector3("mPosition", DataBase.NodeEMI.MethodsForGL.GetPosition(ID));

                if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyEMIPoint))
                {
                    DataBase.ShaderObjs.Start();
                    DataBase.InternalModels.RenderModel(Consts.ModelKeyEMIPoint);

                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyEMIPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyEMIPoint].LowerBoundary - boundOff);
                }
                else
                {
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(boundNoneEMI, -boundNoneEMI);
                }
            }
        }

        /// <summary>
        /// RTP waypoints with a center marker and route links.
        /// </summary>
        private static void RenderFileRTP()
        {
            RtpMarkerBounds(out Vector3 upper, out Vector3 lower);
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);

            foreach (Object3D item in DataBase.NodeRTP.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort id = item.ObjLineRef;

                Vector4 color = DataBase.SelectedNodes.ContainsKey(item.GetHashCode()) ? Globals.GL_ColorSelected : Globals.GL_ColorRTP;
                DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeRTP.MethodsForGL.GetNodePosition(id));
                DataBase.ShaderBoundingBox.SetVector4("mColor", color);
                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw(upper, lower);

                // The arrow's tip is the waypoint's exact position.
                float height = upper.Y * 0.75f;
                GL.Disable(EnableCap.Texture2D);
                GL.Begin(PrimitiveType.Lines);
                GL.Vertex3(0f, height, 0f);
                GL.Vertex3(0f, 0f, 0f);
                GL.Vertex3(-height * 0.3f, height * 0.4f, 0f);
                GL.Vertex3(0f, 0f, 0f);
                GL.Vertex3(height * 0.3f, height * 0.4f, 0f);
                GL.Vertex3(0f, 0f, 0f);
                GL.Vertex3(0f, height * 0.4f, -height * 0.3f);
                GL.Vertex3(0f, 0f, 0f);
                GL.Vertex3(0f, height * 0.4f, height * 0.3f);
                GL.Vertex3(0f, 0f, 0f);
                GL.End();
                GL.Enable(EnableCap.Texture2D);
            }

            drawRtpLinks();
        }

        private static void RtpMarkerBounds(out Vector3 upper, out Vector3 lower)
        {
            MarkerBounds(Consts.ModelKeyRTPPoint, boundNoneRTP, out upper, out lower);
            upper = Vector3.ComponentMax(boundNoneRTP, upper + rtpMarkerPadding);
            lower = Vector3.ComponentMin(-boundNoneRTP, lower - rtpMarkerPadding);
        }

        /// <summary>
        /// Selected SMX records (Room Material): draws the bounding box of every room object that uses them, so the camera
        /// target (Orbit / Auto Move) can be seen, like the boxes of ETS / ITA. Rebuilt on every frame, it is only a few lines.
        /// </summary>
        private static void drawSmxSelectedBounds()
        {
            if (DataBase.FileSMX == null || DataBase.NodeSMX == null || DataBase.SelectedRoom == null) return;
            if (DataBase.SelectedNodes == null || DataBase.SelectedNodes.Count == 0) return;

            List<float> verts = new List<float>();
            HashSet<int> done = new HashSet<int>();
            foreach (System.Windows.Forms.TreeNode n in DataBase.SelectedNodes.Values)
            {
                Class.TreeNodeObj.Object3D o = n as Class.TreeNodeObj.Object3D;
                if (o == null || o.Parent != DataBase.NodeSMX || o.ObjLineRef >= DataBase.FileSMX.Entries.Count) continue;
                int smxId = DataBase.FileSMX.Entries[o.ObjLineRef].UseSMXID;
                if (done.Add(smxId)) DataBase.SelectedRoom.AppendSmxBoundsLines(smxId, verts);
            }
            if (verts.Count == 0) return;

            if (smxBoxVao == -1)
            {
                smxBoxVao = GL.GenVertexArray();
                smxBoxVbo = GL.GenBuffer();
            }

            GL.BindVertexArray(smxBoxVao);
            GL.BindBuffer(BufferTarget.ArrayBuffer, smxBoxVbo);
            GL.BufferData(BufferTarget.ArrayBuffer, verts.Count * sizeof(float), verts.ToArray(), BufferUsageHint.DynamicDraw);
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), 0);
            GL.EnableVertexAttribArray(0);
            GL.BindVertexArray(0);

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
            DataBase.ShaderBoundingBox.SetVector3("mPosition", Vector3.Zero);
            DataBase.ShaderBoundingBox.SetVector4("mColor", Globals.GL_ColorSMX_Box);
            DataBase.ShaderBoundingBox.Start();

            GL.Disable(EnableCap.Blend);
            GL.Disable(EnableCap.Texture2D);
            GL.Disable(EnableCap.AlphaTest);

            GL.BindVertexArray(smxBoxVao);
            GL.DrawArrays(PrimitiveType.Lines, 0, verts.Count / 3);
            GL.BindVertexArray(0);

            GL.Enable(EnableCap.Texture2D);
        }

        private static void drawRtpLinks()
        {
            if (DataBase.NodeRTP == null || DataBase.NodeRTP.MethodsForGL == null) return;
            if (!DataBase.NodeRTP.MethodsForGL.GetHasData(0)) return;

            var segments = DataBase.NodeRTP.MethodsForGL.GetLinkSegments();
            if (segments.Count == 0) return;

            var selected = new HashSet<ushort>(DataBase.SelectedNodes.Values.OfType<Object3D>()
                .Where(node => node.Parent == DataBase.NodeRTP)
                .Select(node => node.ObjLineRef));
            var verts = new List<float>(segments.Count * 6);
            var highlighted = new List<float>();
            foreach (var segment in segments)
            {
                var destination = selected.Contains(segment.From) && selected.Contains(segment.To) ? highlighted : verts;
                destination.Add(segment.Start.X);
                destination.Add(segment.Start.Y);
                destination.Add(segment.Start.Z);
                destination.Add(segment.End.X);
                destination.Add(segment.End.Y);
                destination.Add(segment.End.Z);
            }
            int normalVertexCount = verts.Count / 3;
            verts.AddRange(highlighted);

            if (rtpLinksVao == -1)
            {
                rtpLinksVao = GL.GenVertexArray();
                rtpLinksVbo = GL.GenBuffer();
            }

            GL.BindVertexArray(rtpLinksVao);
            GL.BindBuffer(BufferTarget.ArrayBuffer, rtpLinksVbo);
            GL.BufferData(BufferTarget.ArrayBuffer, verts.Count * sizeof(float), verts.ToArray(), BufferUsageHint.DynamicDraw);

            int stride = 3 * sizeof(float);
            GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, 0);
            GL.EnableVertexAttribArray(0);

            GL.BindVertexArray(0);

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
            DataBase.ShaderBoundingBox.SetVector3("mPosition", Vector3.Zero);
            DataBase.ShaderBoundingBox.SetVector4("mColor", Globals.GL_ColorRTP_Link);
            DataBase.ShaderBoundingBox.Start();

            GL.Disable(EnableCap.Blend);
            GL.Disable(EnableCap.Texture2D);
            GL.Disable(EnableCap.AlphaTest);

            GL.BindVertexArray(rtpLinksVao);
            GL.DrawArrays(PrimitiveType.Lines, 0, normalVertexCount);
            if (highlighted.Count != 0)
            {
                DataBase.ShaderBoundingBox.SetVector4("mColor", Globals.GL_ColorSelected);
                DataBase.ShaderBoundingBox.Start();
                GL.DrawArrays(PrimitiveType.Lines, normalVertexCount, highlighted.Count / 3);
            }
            GL.BindVertexArray(0);

            GL.Enable(EnableCap.Texture2D);
        }

        private static void RenderFileESE()
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);

            foreach (TreeNode item in DataBase.NodeESE.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                Vector4 mColor = Globals.GL_ColorESE;
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                {
                    mColor = Globals.GL_ColorSelected;
                }

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeESE.MethodsForGL.GetPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
                DataBase.ShaderObjs.SetMatrix4("mRotation", Matrix4.Identity);
                DataBase.ShaderObjs.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderObjs.SetVector3("mPosition", DataBase.NodeESE.MethodsForGL.GetPosition(ID));

                if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyESEPoint))
                {
                    DataBase.ShaderObjs.Start();
                    DataBase.InternalModels.RenderModel(Consts.ModelKeyESEPoint);

                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyESEPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyESEPoint].LowerBoundary - boundOff);
                }
                else
                {
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(boundNoneESE, -boundNoneESE);
                }
            }
        }

        /// <summary>
        /// Where a Light Entry is drawn / picked. Show In Game: where the light really is (a light attached to an ETS stands at
        /// the ETS), otherwise the position stored in the file.
        /// </summary>
        private static Vector3 GetLitEntryPosition(ushort ID)
        {
            Vector3 resolved;
            if (Globals.LightShowInGame && Class.Re4Lit.LitSceneBuilder.TryGetResolvedPosition(ID, out resolved))
            {
                return resolved;
            }
            return DataBase.NodeLIT_Entrys.MethodsForGL.GetPosition(ID);
        }

        private static void RenderFileLIT_Entrys()
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);

            foreach (TreeNode item in DataBase.NodeLIT_Entrys.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;
                if (Globals.LightShowInGame && !Class.Re4Lit.LitSceneBuilder.IsInActiveGroup(ID)) continue; // only the group that lights the room is shown in game mode

                Vector4 mColor = Globals.GL_ColorLIT;
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                {
                    mColor = Globals.GL_ColorSelected;
                }

                Vector3 litPosition = GetLitEntryPosition(ID);
                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", litPosition);
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
                DataBase.ShaderObjs.SetMatrix4("mRotation", Matrix4.Identity);
                DataBase.ShaderObjs.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderObjs.SetVector3("mPosition", litPosition);

                // View > Light Options > Show In game: draw the light as it behaves in the game (orb / cone / sky panel)
                // instead of the square marker and the range ring.
                bool drewInGame = Globals.LightShowInGame && Class.Re4Lit.LitGizmoRenderer.Draw(ID, DataBase.SelectedNodes.ContainsKey(item.GetHashCode()));

                if (drewInGame)
                {
                }
                else if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyLITPoint))
                {
                    DataBase.ShaderObjs.Start();
                    DataBase.InternalModels.RenderModel(Consts.ModelKeyLITPoint);

                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyLITPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyLITPoint].LowerBoundary - boundOff);
                }
                else
                {
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(boundNoneLIT, -boundNoneLIT);
                }

                if (Globals.RenderItemTriggerRadius && !drewInGame)
                {
                    float Radius = DataBase.NodeLIT_Entrys.MethodsForGL.GetRangeRadius(ID);
                    if (Radius != 0)
                    {
                        DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
                        DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                        DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeLIT_Entrys.MethodsForGL.GetPosition(ID));
                        DataBase.ShaderBoundingBox.SetVector4("mColor", Globals.GL_ColorLIT);
                        DataBase.ShaderBoundingBox.Start();
                        BoundingBox.drawItemTrigggerRadius(Radius);
                    }
                }
            }
        }

        private static void RenderFileDSE()
        {
            // DSE (door sound links) has no position data at all. Entries are laid out in a
            // small grid around the world origin - both so their presence/amount is visible,
            // and so each one occupies a distinct spot and can be individually right-click
            // selected (stacking them all at the exact same point would make picking always
            // resolve to a single entry).
            if (DataBase.NodeDSE.Nodes.Count == 0) { return; }

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);

            DataBase.ShaderObjs.Use();
            DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
            DataBase.ShaderObjs.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderObjs.SetAltRotation(OldRotation.Identity);

            int i = 0;
            foreach (TreeNode item in DataBase.NodeDSE.Nodes)
            {
                Vector3 gridPosition = GetDSEGridPosition(i);
                i++;
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;

                Vector4 mColor = Globals.GL_ColorDSE;
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                {
                    mColor = Globals.GL_ColorSelected;
                }
                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mPosition", gridPosition);
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.SetVector3("mPosition", gridPosition);

                if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyAshleyPoint))
                {
                    DataBase.ShaderObjs.Use();
                    DataBase.ShaderObjs.Start();
                    DataBase.InternalModels.RenderModel(Consts.ModelKeyAshleyPoint);

                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyAshleyPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyAshleyPoint].LowerBoundary - boundOff);
                }
                else
                {
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(boundNoneDSE, -boundNoneDSE);
                }
            }
        }

        /// <summary>
        /// DSE entries carry no position data, so this lays them out on a simple grid
        /// (spaced by boundNoneDSE*4 on X/Z) centered on the world origin, purely so each
        /// entry occupies a unique, individually pickable spot in the viewport.
        /// </summary>
        private static Vector3 GetDSEGridPosition(int index)
        {
            const int columns = 10;
            float spacing = boundNoneDSE.X * 4f;
            int row = index / columns;
            int col = index % columns;
            return new Vector3(col * spacing, 0f, row * spacing);
        }

        private static void RenderFileDSE_ToSelect()
        {
            if (DataBase.NodeDSE.Nodes.Count == 0) { return; }

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);

            int i = 0;
            foreach (TreeNode item in DataBase.NodeDSE.Nodes)
            {
                ushort ID = ((Object3D)item).ObjLineRef;
                Vector3 gridPosition = GetDSEGridPosition(i);
                i++;
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)16 / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mPosition", gridPosition);
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                DrawMarker_ToSelect(Consts.ModelKeyAshleyPoint, boundNoneDSE);
            }
        }

        /// <summary>
        /// AVL locks carry no position data (same reasoning as DSE) - unlike DSE,
        /// AVL is not laid out on a spread grid; every lock renders at the world
        /// origin (0,0,0), same as its actual coordinate-less nature.
        /// AVL Option (View menu) can change that display-only behaviour:
        /// - Place at AEV Location: the lock is drawn at the position of the AEV it is linked to;
        /// - Replace AVL Model with Item Model: the lock is drawn with the model of its Key ID item.
        /// </summary>
        private static void RenderFileAVL()
        {
            if (DataBase.NodeAVL.Nodes.Count == 0) { return; }

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);

            DataBase.ShaderObjs.Use();
            DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
            DataBase.ShaderObjs.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderObjs.SetAltRotation(OldRotation.Identity);

            int i = 0;
            foreach (TreeNode item in DataBase.NodeAVL.Nodes)
            {
                Vector3 gridPosition = GetAvlRenderPosition((Object3D)item);
                i++;
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;

                Vector4 mColor = Globals.GL_ColorAVL;
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                {
                    mColor = Globals.GL_ColorSelected;
                }
                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mPosition", gridPosition);
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.SetVector3("mPosition", gridPosition);

                if (Globals.RenderAvlWithItemModel && RenderAvlItemModel(GetAvlItemModelID((Object3D)item)))
                {
                    // drawn with the Key ID item model (orange edges = AVL color, set in mColor above)
                }
                else if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyAshleyPoint))
                {
                    DataBase.ShaderObjs.Use();
                    DataBase.ShaderObjs.Start();
                    DataBase.InternalModels.RenderModel(Consts.ModelKeyAshleyPoint);

                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyAshleyPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyAshleyPoint].LowerBoundary - boundOff);
                }
                else
                {
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(boundNoneAVL, -boundNoneAVL);
                }
            }
        }

        private static void RenderFileAVL_ToSelect()
        {
            if (DataBase.NodeAVL.Nodes.Count == 0) { return; }

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);

            int i = 0;
            foreach (TreeNode item in DataBase.NodeAVL.Nodes)
            {
                ushort ID = ((Object3D)item).ObjLineRef;
                Vector3 gridPosition = GetAvlRenderPosition((Object3D)item);
                i++;
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)18 / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mPosition", gridPosition);
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();

                Vector3 upperBound, lowerBound;
                MarkerBounds(Consts.ModelKeyAshleyPoint, boundNoneAVL, out upperBound, out lowerBound);
                if (Globals.RenderAvlWithItemModel)
                {
                    Vector3 itemUpper; Vector3 itemLower;
                    if (TryGetAvlItemModelBounds(GetAvlItemModelID((Object3D)item), out itemUpper, out itemLower))
                    {
                        upperBound = itemUpper + boundOff;
                        lowerBound = itemLower - boundOff;
                    }
                }
                BoundingBox.draw_solid(upperBound, lowerBound);
            }
        }

        /// <summary>
        /// Where an AVL lock is drawn. Default: world origin. With "Place at AEV Location" the
        /// lock follows the AEV event it is linked to (AevNumber = AEV line id), using the same
        /// position the editor uses to focus the camera on that AEV. If the AEV file isn't loaded
        /// or the AEV doesn't exist, the lock stays at the origin.
        /// </summary>
        private static Vector3 GetAvlRenderPosition(Object3D avlNode)
        {
            if (!Globals.RenderAvlAtAevLocation || DataBase.FileAVL == null) { return Vector3.Zero; }
            return DataBase.FileAVL.GetAevLocationForLock(avlNode.ObjLineRef);
        }

        /// <summary>Item id stored in the AVL lock's Key ID.</summary>
        private static ushort GetAvlItemModelID(Object3D avlNode)
        {
            var avlMethods = DataBase.NodeAVL != null ? DataBase.NodeAVL.PropertyMethods : null;
            if (avlMethods == null || avlMethods.ReturnKeyID == null) { return 0; }
            return avlMethods.ReturnKeyID(avlNode.ObjLineRef);
        }

        /// <summary>
        /// Draws the model of the given item (same lookup order as the ITA item render:
        /// ITM data, items models, internal models) plus its bounding box. The box color/position
        /// come from the ShaderBoundingBox state already set by the caller. Returns false, drawing
        /// nothing, when the item has no available model.
        /// </summary>
        private static bool RenderAvlItemModel(ushort item_ID)
        {
            if (DataBase.ItemsIDs == null || !DataBase.ItemsIDs.ContainsKey(item_ID)) { return false; }
            var info = DataBase.ItemsIDs[item_ID];

            Class.Model3D itmLinkedModel = null;
            if (Globals.LoadModelIta != Class.Enums.LoadModelItaMode.Xfile && !info.UseInternalModel)
            {
                itmLinkedModel = Class.ItmModels.GetOrLoadModel(item_ID);
            }

            if (itmLinkedModel != null)
            {
                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.Start();
                Class.ModelGroup.RenderModelDirect(itmLinkedModel);

                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw(itmLinkedModel.UpperBoundary + boundOff, itmLinkedModel.LowerBoundary - boundOff);
                return true;
            }
            else if (!info.UseInternalModel && DataBase.ItemsModels.Models.ContainsKey(info.ModelKey))
            {
                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.Start();
                DataBase.ItemsModels.RenderModel(info.ModelKey);

                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw(DataBase.ItemsModels.Models[info.ModelKey].UpperBoundary + boundOff, DataBase.ItemsModels.Models[info.ModelKey].LowerBoundary - boundOff);
                return true;
            }
            else if (info.UseInternalModel && DataBase.InternalModels.Models.ContainsKey(info.ModelKey))
            {
                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.Start();
                DataBase.InternalModels.RenderModel(info.ModelKey);

                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw(DataBase.InternalModels.Models[info.ModelKey].UpperBoundary + boundOff, DataBase.InternalModels.Models[info.ModelKey].LowerBoundary - boundOff);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Same model lookup as RenderAvlItemModel, but only returns the raw model bounds
        /// (no boundOff applied) so the selection pass can use the item model's real size.
        /// </summary>
        private static bool TryGetAvlItemModelBounds(ushort item_ID, out Vector3 upper, out Vector3 lower)
        {
            upper = Vector3.Zero;
            lower = Vector3.Zero;
            if (DataBase.ItemsIDs == null || !DataBase.ItemsIDs.ContainsKey(item_ID)) { return false; }
            var info = DataBase.ItemsIDs[item_ID];

            if (Globals.LoadModelIta != Class.Enums.LoadModelItaMode.Xfile && !info.UseInternalModel)
            {
                Class.Model3D itmLinkedModel = Class.ItmModels.GetOrLoadModel(item_ID);
                if (itmLinkedModel != null)
                {
                    upper = itmLinkedModel.UpperBoundary;
                    lower = itmLinkedModel.LowerBoundary;
                    return true;
                }
            }

            if (!info.UseInternalModel && DataBase.ItemsModels.Models.ContainsKey(info.ModelKey))
            {
                upper = DataBase.ItemsModels.Models[info.ModelKey].UpperBoundary;
                lower = DataBase.ItemsModels.Models[info.ModelKey].LowerBoundary;
                return true;
            }
            if (info.UseInternalModel && DataBase.InternalModels.Models.ContainsKey(info.ModelKey))
            {
                upper = DataBase.InternalModels.Models[info.ModelKey].UpperBoundary;
                lower = DataBase.InternalModels.Models[info.ModelKey].LowerBoundary;
                return true;
            }
            return false;
        }

        private static void RenderFileCAM_Cameras_ToSelect(Matrix4 camMtx, Matrix4 ProjMatrix, bool boxes)
        {
            if (!Globals.RenderFileCAM || DataBase.NodeCAM.MethodsForGL == null) { return; }

            CamZoneRender.SetupView(camMtx, ProjMatrix);
            foreach (TreeNode item in DataBase.NodeCAM.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;
                if (!DataBase.NodeCAM.MethodsForGL.GetHasData(ID)) { continue; }

                CamModel.Shape shape = CamShape(ID);
                if (!boxes)
                {
                    CamZoneRender.DrawTrianglesOpaque(CamModel.BodyTriangles(shape), PickColor(ID, 21));
                    continue;
                }
                CamZoneRender.DrawTrianglesOpaque(CamModel.BoxTriangles(shape, false), PickColor(ID, SubSelection.PickCamPosition));
                if (shape.HasTarget) CamZoneRender.DrawTrianglesOpaque(CamModel.BoxTriangles(shape, true), PickColor(ID, SubSelection.PickCamTarget));
            }
            DataBase.ShaderBoundingBox.Use();
        }


        private static void RenderFileEFF_EffectGroup(NewAge_EFF_EffectGroup_NodeGroup nodeGroup)
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);

            Vector4 baseColor = nodeGroup == DataBase.NodeEFF_Table7_Effect_0 ? Globals.GL_ColorEFF_Table7 : Globals.GL_ColorEFF_Table8;

            foreach (TreeNode item in nodeGroup.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                Vector4 mColor = baseColor;
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                {
                    mColor = Globals.GL_ColorSelected;
                }

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", nodeGroup.MethodsForGL.GetAngle(ID));
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", nodeGroup.MethodsForGL.GetPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
                DataBase.ShaderObjs.SetMatrix4("mRotation", nodeGroup.MethodsForGL.GetAngle(ID));
                DataBase.ShaderObjs.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderObjs.SetVector3("mPosition", nodeGroup.MethodsForGL.GetPosition(ID));

                if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyEffGroupPoint))
                {
                    DataBase.ShaderObjs.Start();
                    DataBase.InternalModels.RenderModel(Consts.ModelKeyEffGroupPoint);

                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyEffGroupPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyEffGroupPoint].LowerBoundary - boundOff);
                }
                else
                {
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(boundNoneEFF_EffectGroup, -boundNoneEFF_EffectGroup);
                }
            }
        }

        /// <summary>
        /// Show In Game draws the effect instead of the marker of the entry; only a selected one keeps its marker. The entries that are a
        /// model of Table 4 stay: they are the effect themselves.
        /// </summary>
        private static bool IsEffEntryReplacedByEffect(TreeNode item)
        {
            if (!Globals.EffShowInGame || Globals.UseOldGL || DataBase.SelectedNodes.ContainsKey(item.GetHashCode())) return false;
            ushort ID = ((Object3D)item).ObjLineRef;
            byte[] line = DataBase.FileEFF == null ? null : DataBase.FileEFF._TableEffectEntry.Methods.ReturnLine(ID);
            return line == null || !Class.Re4Eff.EffPlayback.IsModel(line) || GetEffEntryModel(ID) == null;
        }

        /// <summary>
        /// Where the entry is drawn. With Playback (View > EFF Options) it moves / turns like in the game; false = not started yet, or its
        /// life is over.
        /// </summary>
        private static bool TryGetEffEntryPose(ushort ID, out Vector3 position, out Matrix4 rotation)
        {
            position = DataBase.NodeEFF_EffectEntry.MethodsForGL.GetPosition(ID);
            rotation = DataBase.NodeEFF_EffectEntry.MethodsForGL.GetAngle(ID);
            if (DataBase.FileEFF == null || !Class.Re4Eff.EffPlayback.On) return true;

            var em = DataBase.FileEFF._TableEffectEntry.Methods;
            Vector3 playPos, playAng;
            if (!Class.Re4Eff.EffPlayback.Step(ID, em.ReturnLine(ID), out playPos, out playAng)) return false;
            position += playPos / 100f;
            rotation = Matrix4.CreateRotationX(MathHelper.DegreesToRadians(em.ReturnAngleX(ID) + playAng.X))
                     * Matrix4.CreateRotationY(MathHelper.DegreesToRadians(em.ReturnAngleY(ID) + playAng.Y))
                     * Matrix4.CreateRotationZ(MathHelper.DegreesToRadians(em.ReturnAngleZ(ID) + playAng.Z));
            return true;
        }

        /// <summary>The Table 4 model of the entry (View > EFF Options), null when it is shown as a marker.</summary>
        private static Class.Model3D GetEffEntryModel(ushort ID)
        {
            if (!Globals.EFF_ChangeModelLinkedWithTable4 || DataBase.FileEFF == null) return null;
            int order = Class.EffTable4LinkedModels.FindTable4OrderByModelID(DataBase.FileEFF._TableEffectEntry.Methods.ReturnTextureID(ID));
            return order >= 0 ? Class.EffTable4LinkedModels.GetOrLoadModel(order) : null;
        }

        private static void RenderFileEFF_EffectEntry()
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);

            foreach (TreeNode item in DataBase.NodeEFF_EffectEntry.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                if (IsEffEntryReplacedByEffect(item)) continue;

                Vector4 mColor = Globals.GL_ColorEFF_EffectEntry;
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                {
                    mColor = Globals.GL_ColorSelected;
                }

                Vector3 entryPosition;
                Matrix4 entryRotation;
                bool selected = DataBase.SelectedNodes.ContainsKey(item.GetHashCode());
                bool there = TryGetEffEntryPose(ID, out entryPosition, out entryRotation);
                if (!there && !selected) continue; // of a selected one the box stays, to find it

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", entryRotation);
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", entryPosition);
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
                DataBase.ShaderObjs.SetMatrix4("mRotation", entryRotation);
                DataBase.ShaderObjs.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderObjs.SetVector3("mPosition", entryPosition);

                Class.Model3D linkedModel = GetEffEntryModel(ID);

                if (linkedModel != null)
                {
                    if (there)
                    {
                        DataBase.ShaderObjs.Start();
                        Class.ModelGroup.RenderModelDirect(linkedModel);
                    }
                    if (Globals.EffShowInGame && !selected) continue; // like the game, without the box

                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(linkedModel.UpperBoundary + boundOff, linkedModel.LowerBoundary - boundOff);
                }
                else if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyEffEntryPoint))
                {
                    if (there)
                    {
                        DataBase.ShaderObjs.Start();
                        DataBase.InternalModels.RenderModel(Consts.ModelKeyEffEntryPoint);
                    }

                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyEffEntryPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyEffEntryPoint].LowerBoundary - boundOff);
                }
                else
                {
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(boundNoneEFF_EffectEntry, -boundNoneEFF_EffectEntry);
                }
            }
        }

        private static void RenderFileEFF_Table9()
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);

            foreach (TreeNode item in DataBase.NodeEFF_Table9.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                Vector4 mColor = Globals.GL_ColorEFF_Table9;
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                {
                    mColor = Globals.GL_ColorSelected;
                }

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeEFF_Table9.MethodsForGL.GetPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
                DataBase.ShaderObjs.SetMatrix4("mRotation", Matrix4.Identity);
                DataBase.ShaderObjs.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderObjs.SetVector3("mPosition", DataBase.NodeEFF_Table9.MethodsForGL.GetPosition(ID));

                if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyEffTable9Point))
                {
                    DataBase.ShaderObjs.Start();
                    DataBase.InternalModels.RenderModel(Consts.ModelKeyEffTable9Point);

                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyEffTable9Point].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyEffTable9Point].LowerBoundary - boundOff);
                }
                else
                {
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(boundNoneEFF_Table9, -boundNoneEFF_Table9);
                }
            }
        }

        private static void RenderAEV()
        {
            foreach (TreeNode item in DataBase.NodeAEV.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                RenderSpecial((Object3D)item, DataBase.NodeAEV.MethodsForGL);
            }
        }

        /// <summary>
        /// "Change Snake Model": the snake item (ItemNumber 0x1000) is shown as the enemy stored in it, with the same lookup as
        /// RenderEnemyESL. Null = keep the item's own model: option off, enemy id 0000, or no such model.
        /// </summary>
        private static SnakeModel GetSnakeModel(ushort ID, ushort itemId, Class.ObjMethods.SpecialMethodsForGL MethodsForGL)
        {
            if (itemId != 0x1000 || !Globals.RenderSnakeAsEnemyModel) return null;
            ushort enemyId = MethodsForGL.GetSnakeEnemyModelID(ID);
            if (enemyId == 0x0000) return null;

            // "Master EM (BIN)", with the weapons, the animation and the effects of the Enemy menu
            Class.EmModels.Enemy em = Globals.LoadModelEnemyBin ? Class.EmModels.GetOrLoad(enemyId, MethodsForGL.GetSnakeEnemyFlags(ID), MethodsForGL.GetSnakeEnemySet(ID)) : null;
            if (em != null) return new SnakeModel { Enemy = em, Parts = em.Parts, Upper = em.Upper, Lower = em.Lower };

            if (!DataBase.EnemiesIDs.ContainsKey(enemyId)) return null;
            var info = DataBase.EnemiesIDs[enemyId];
            Class.Model3D model;
            if (!(info.UseInternalModel ? DataBase.InternalModels : DataBase.EnemiesModels).Models.TryGetValue(info.ModelKey, out model)) return null;
            return new SnakeModel { Parts = new List<Class.Model3D> { model }, Upper = model.UpperBoundary, Lower = model.LowerBoundary };
        }

        private sealed class SnakeModel
        {
            public Class.EmModels.Enemy Enemy; // null = Xfile model
            public List<Class.Model3D> Parts;
            public Vector3 Upper, Lower;
        }

        private static void RenderSpecial(Object3D item, Class.ObjMethods.SpecialMethodsForGL MethodsForGL) 
        {
            Vector4 mColor = new Vector4(0, 0, 0, 1f);

            Class.AnmPlayer.TryAttachment(item, out Matrix4 followRotation, out Vector3 followOffset);
            ushort ID = item.ObjLineRef;
            GroupType Group = item.Group;

            if (Group == GroupType.ITA)
            {
                mColor = Globals.GL_ColorITA;
            }
            else if (Group == GroupType.AEV)
            {
                mColor = Globals.GL_ColorAEV;
            }

            if (Globals.UseMoreSpecialColors)
            {
                mColor = ReturnMoreSpecialColor(MethodsForGL.GetSpecialType(ID), mColor);
            }
            if (!MethodsForGL.GetIsEnabled(ID)) mColor = Globals.GL_ColorDisabled;

            if (MethodsForGL.GetSpecialType(ID) == SpecialType.T03_Items)
            {
                // do trigger zone
                if (Globals.RenderItemTriggerZone)
                {
                    DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                    DataBase.ShaderBoundingBox.SetMatrix4("mRotation", followRotation);
                    DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                    DataBase.ShaderBoundingBox.SetVector3("mPosition", followOffset);
                    Vector4 TriggerZoneColor = Globals.GL_ColorItemTriggerZone;
                    if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                    {
                        TriggerZoneColor = Globals.GL_ColorItemTriggerZoneSelected;
                    }
                    DataBase.ShaderBoundingBox.SetVector4("mColor", TriggerZoneColor);
                    DataBase.ShaderBoundingBox.Start();
                    if (MethodsForGL.GetZoneCategory(ID) == SpecialZoneCategory.Category01)
                    {
                        BoundingBox.drawTriggerZone(MethodsForGL.GetTriggerZone(ID));
                    }
                    else if (MethodsForGL.GetZoneCategory(ID) == SpecialZoneCategory.Category02)
                    {
                        Vector2[] v = MethodsForGL.GetCircleTriggerZone(ID);
                        BoundingBox.drawCircleTriggerZone(v[0], v[1], v[2].X);
                    }

                }


                // do objeto item
                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", MethodsForGL.GetItemRotation(ID) * followRotation);
                DataBase.ShaderBoundingBox.SetAltRotation(MethodsForGL.GetItemAltRotation(ID));
                DataBase.ShaderBoundingBox.SetVector3("mPosition", Vector3.TransformVector(MethodsForGL.GetItemPosition(ID), followRotation) + followOffset);
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                {
                    mColor = Globals.GL_ColorSelected;
                }
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);

                ushort item_ID = MethodsForGL.GetItemModelID(ID);

                SnakeModel snakeModel = GetSnakeModel(ID, item_ID, MethodsForGL);
                bool renderAsSnakeEnemy = snakeModel != null;

                if (renderAsSnakeEnemy)
                {
                    // Item rotation forces Matrix4.Identity whenever any single axis angle is 0
                    // (Globals.ItemDisableRotationIfXorYorZequalZero in GetItemRotation), which is
                    // exactly why the snake looked like it wasn't rotating - most placed snakes
                    // only use one or two axes. Enemy rotation (FileEnemyEslGroup.GetRotation) has
                    // no such guard and always applies all three axes, so use that same
                    // unconditional formula here instead of MethodsForGL.GetItemRotation.
                    Matrix4 snakeEnemyRotation = MethodsForGL.GetSnakeEnemyRotation(ID) * followRotation;

                    DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.SetMatrix4("mRotation", snakeEnemyRotation);
                    DataBase.ShaderBoundingBox.SetVector3("mScale", MethodsForGL.GetSnakeEnemyScale(ID));
                    DataBase.ShaderObjs.Use();
                    DataBase.ShaderObjs.SetVector3("mScale", MethodsForGL.GetSnakeEnemyScale(ID));
                    DataBase.ShaderObjs.SetMatrix4("mRotation", snakeEnemyRotation);
                }
                else
                {
                    DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.SetMatrix4("mRotation", MethodsForGL.GetItemRotation(ID) * followRotation);
                    DataBase.ShaderObjs.Use();
                    DataBase.ShaderObjs.SetMatrix4("mRotation", MethodsForGL.GetItemRotation(ID) * followRotation);
                }
                DataBase.ShaderObjs.SetAltRotation(MethodsForGL.GetItemAltRotation(ID));
                DataBase.ShaderObjs.SetVector3("mPosition", Vector3.TransformVector(MethodsForGL.GetItemPosition(ID), followRotation) + followOffset);
                Class.Re4Lit.LitObjectLighting.SetContext(renderAsSnakeEnemy ? Class.Re4Lit.LitObjectKind.Enemy : Class.Re4Lit.LitObjectKind.Item, Vector3.TransformVector(MethodsForGL.GetItemPosition(ID), followRotation) + followOffset,
                    renderAsSnakeEnemy ? MethodsForGL.GetSnakeEnemyRotation(ID) : MethodsForGL.GetItemRotation(ID), renderAsSnakeEnemy ? MethodsForGL.GetSnakeEnemyScale(ID) : Vector3.One, -1);

                Class.Model3D itmLinkedModel = null;
                if (!renderAsSnakeEnemy && Globals.LoadModelIta != Class.Enums.LoadModelItaMode.Xfile
                    && DataBase.ItemsIDs.ContainsKey(item_ID) && !DataBase.ItemsIDs[item_ID].UseInternalModel)
                {
                    itmLinkedModel = Class.ItmModels.GetOrLoadModel(item_ID);
                }

                if (renderAsSnakeEnemy)
                {
                    DataBase.ShaderObjs.Start();
                    foreach (Class.Model3D part in snakeModel.Parts) Class.ModelGroup.RenderModelDirect(part);
                    if (snakeModel.Enemy != null) Class.Re4Eff.EnemyEffects.Add(snakeModel.Enemy, Vector3.TransformVector(MethodsForGL.GetItemPosition(ID), followRotation) + followOffset, MethodsForGL.GetSnakeEnemyRotation(ID), MethodsForGL.GetSnakeEnemyScale(ID));

                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(snakeModel.Upper + boundOff, snakeModel.Lower - boundOff);
                }
                else if (itmLinkedModel != null)
                {
                    DataBase.ShaderObjs.Start();
                    Class.ModelGroup.RenderModelDirect(itmLinkedModel);

                    //DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(itmLinkedModel.UpperBoundary + boundOff, itmLinkedModel.LowerBoundary - boundOff);
                }
                else if (!renderAsSnakeEnemy && DataBase.ItemsIDs.ContainsKey(item_ID) && !DataBase.ItemsIDs[item_ID].UseInternalModel && DataBase.ItemsModels.Models.ContainsKey(DataBase.ItemsIDs[item_ID].ModelKey))
                {
                    DataBase.ShaderObjs.Start();
                    DataBase.ItemsModels.RenderModel(DataBase.ItemsIDs[item_ID].ModelKey);

                    //DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(DataBase.ItemsModels.Models[DataBase.ItemsIDs[item_ID].ModelKey].UpperBoundary + boundOff, DataBase.ItemsModels.Models[DataBase.ItemsIDs[item_ID].ModelKey].LowerBoundary - boundOff);
                }
                else if (!renderAsSnakeEnemy && DataBase.ItemsIDs.ContainsKey(item_ID) && DataBase.ItemsIDs[item_ID].UseInternalModel && DataBase.InternalModels.Models.ContainsKey(DataBase.ItemsIDs[item_ID].ModelKey))
                {
                    DataBase.ShaderObjs.Start();
                    DataBase.InternalModels.RenderModel(DataBase.ItemsIDs[item_ID].ModelKey);

                    //DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(DataBase.InternalModels.Models[DataBase.ItemsIDs[item_ID].ModelKey].UpperBoundary + boundOff, DataBase.InternalModels.Models[DataBase.ItemsIDs[item_ID].ModelKey].LowerBoundary - boundOff);
                }
                else
                {
                    //DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(boundNoneItem, -boundNoneItem);
                }
                Class.Re4Lit.LitObjectLighting.ClearContext();

                //RenderItemTriggerRadius
                float ItemTrigggerRadius = MethodsForGL.GetItemTrigggerRadius(ID);
                if (Globals.RenderItemTriggerRadius && ItemTrigggerRadius != 0)
                {
                    DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                    DataBase.ShaderBoundingBox.SetMatrix4("mRotation", followRotation);
                    DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                    DataBase.ShaderBoundingBox.SetVector3("mPosition", Vector3.TransformVector(MethodsForGL.GetItemPosition(ID), followRotation) + followOffset);
                    Vector4 RadiusColor = Globals.GL_ColorItemTrigggerRadius;
                    if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                    {
                        RadiusColor = Globals.GL_ColorItemTrigggerRadiusSelected;
                    }
                    DataBase.ShaderBoundingBox.SetVector4("mColor", RadiusColor);
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.drawItemTrigggerRadius(ItemTrigggerRadius);
                }

            }
            else
            {
                if (Globals.RenderSpecialTriggerZone)
                {
                    DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                    DataBase.ShaderBoundingBox.SetMatrix4("mRotation", followRotation);
                    DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                    DataBase.ShaderBoundingBox.SetVector3("mPosition", followOffset);
                    if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode())) { mColor = Globals.GL_ColorSelected; }
                    DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                    DataBase.ShaderBoundingBox.Start();
                    if (MethodsForGL.GetZoneCategory(ID) == SpecialZoneCategory.Category01)
                    {
                        BoundingBox.drawTriggerZone(MethodsForGL.GetTriggerZone(ID));
                    }
                    else if (MethodsForGL.GetZoneCategory(ID) == SpecialZoneCategory.Category02)
                    {
                        Vector2[] v = MethodsForGL.GetCircleTriggerZone(ID);
                        BoundingBox.drawCircleTriggerZone(v[0], v[1], v[2].X);
                    }
                }
            }
        }

        private static void RenderExtras() 
        {
            foreach (TreeNode item in DataBase.NodeEXTRAS.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;
                var association = DataBase.Extras.AssociationList[ID];
                if (association.FileFormat == SpecialFileFormat.AEV && Globals.RenderEventsAEV)
                {
                    RenderExtrasSubPart((Object3D)item, DataBase.FileAEV.ExtrasMethodsForGL, association.LineID, association.SubObjID, SpecialFileFormat.AEV);
                }
                else if (association.FileFormat == SpecialFileFormat.ITA && Globals.RenderItemsITA)
                {
                    RenderExtrasSubPart((Object3D)item, DataBase.FileITA.ExtrasMethodsForGL, association.LineID, association.SubObjID, SpecialFileFormat.ITA);
                }

            }
        }

        private static void RenderExtrasSubPart(Object3D item, Class.ObjMethods.ExtrasMethodsForGL MethodsForGL, ushort ID, byte SubId, SpecialFileFormat FileFormat) 
        {
            SpecialType specialType = MethodsForGL.GetSpecialType(ID);
            Vector4 mColor = Globals.GL_ColorEXTRAS;

            switch (specialType)
            {
                case SpecialType.T01_WarpDoor:
                    if (Globals.RenderExtraWarpDoor)
                    {
                        if (Globals.UseMoreSpecialColors)
                        {
                            mColor = Globals.GL_MoreColor_T01_DoorWarp;
                        }

                        DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                        DataBase.ShaderBoundingBox.SetMatrix4("mRotation", MethodsForGL.GetWarpRotation(ID));
                        DataBase.ShaderBoundingBox.SetAltRotation(MethodsForGL.GetWarpAltRotation(ID));
                        DataBase.ShaderBoundingBox.SetVector3("mPosition", MethodsForGL.GetFirtPosition(ID));
                        if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                        {
                            mColor = Globals.GL_ColorSelected;
                        }
                        DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                        DataBase.ShaderObjs.Use();
                        DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
                        DataBase.ShaderObjs.SetMatrix4("mRotation", MethodsForGL.GetWarpRotation(ID));
                        DataBase.ShaderObjs.SetAltRotation(MethodsForGL.GetWarpAltRotation(ID));
                        DataBase.ShaderObjs.SetVector3("mPosition", MethodsForGL.GetFirtPosition(ID));

                        if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyWarpPoint))
                        {
                            DataBase.ShaderObjs.Start();
                            DataBase.InternalModels.RenderModel(Consts.ModelKeyWarpPoint);

                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyWarpPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyWarpPoint].LowerBoundary - boundOff);
                        }
                        else
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw(boundNoneExtras, -boundNoneExtras);
                        }
                    }
                    break;
                case SpecialType.T13_LocalTeleportation:
                    if (!Globals.HideExtraExceptWarpDoor)
                    {
                        if (Globals.UseMoreSpecialColors)
                        {
                            mColor = Globals.GL_MoreColor_T13_LocalTeleportation;
                        }

                        DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                        DataBase.ShaderBoundingBox.SetMatrix4("mRotation", MethodsForGL.GetLocationAndLadderRotation(ID));
                        DataBase.ShaderBoundingBox.SetAltRotation(MethodsForGL.GetLocationAndLadderAltRotation(ID));
                        DataBase.ShaderBoundingBox.SetVector3("mPosition", MethodsForGL.GetFirtPosition(ID));
                        if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                        {
                            mColor = Globals.GL_ColorSelected;
                        }
                        DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                        DataBase.ShaderObjs.Use();
                        DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
                        DataBase.ShaderObjs.SetMatrix4("mRotation", MethodsForGL.GetLocationAndLadderRotation(ID));
                        DataBase.ShaderObjs.SetAltRotation(MethodsForGL.GetLocationAndLadderAltRotation(ID));
                        DataBase.ShaderObjs.SetVector3("mPosition", MethodsForGL.GetFirtPosition(ID));

                        if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyLocalTeleportationPoint))
                        {
                            DataBase.ShaderObjs.Start();
                            DataBase.InternalModels.RenderModel(Consts.ModelKeyLocalTeleportationPoint);

                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyLocalTeleportationPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyLocalTeleportationPoint].LowerBoundary - boundOff);
                        }
                        else
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw(boundNoneExtras, -boundNoneExtras);
                        }
                    }
                    break;
                case SpecialType.T10_FixedLadderClimbUp:
                    if (!Globals.HideExtraExceptWarpDoor)
                    {
                        if (Globals.UseMoreSpecialColors)
                        {
                            mColor = Globals.GL_MoreColor_T10_FixedLadderClimbUp;
                        }

                        DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                        DataBase.ShaderBoundingBox.SetMatrix4("mRotation", MethodsForGL.GetLocationAndLadderRotation(ID));
                        DataBase.ShaderBoundingBox.SetAltRotation(MethodsForGL.GetLocationAndLadderAltRotation(ID));
                        DataBase.ShaderBoundingBox.SetVector3("mPosition", MethodsForGL.GetFirtPosition(ID));
                        if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                        {
                            mColor = Globals.GL_ColorSelected;
                        }
                        DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                        DataBase.ShaderObjs.Use();
                        DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
                        DataBase.ShaderObjs.SetMatrix4("mRotation", MethodsForGL.GetLocationAndLadderRotation(ID));
                        DataBase.ShaderObjs.SetAltRotation(MethodsForGL.GetLocationAndLadderAltRotation(ID));
                        DataBase.ShaderObjs.SetVector3("mPosition", MethodsForGL.GetFirtPosition(ID));

                        if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyLadderPoint)
                         && DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyLadderObj))
                        {
                            //DataBase.ShaderObjs.Use();
                            DataBase.ShaderObjs.Start();
                            DataBase.InternalModels.RenderModel(Consts.ModelKeyLadderPoint);

                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyLadderPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyLadderPoint].LowerBoundary - boundOff);

                            sbyte stepCount = MethodsForGL.GetLadderStepCount(ID);
                            if (stepCount >= 2)
                            {
                                float maxHeight = DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.Y;
                                //DataBase.ShaderObjs.Use();
                                DataBase.ShaderObjs.Start();
                                DataBase.InternalModels.RenderModel(Consts.ModelKeyLadderObj);

                                for (int i = 1; i < stepCount; i++)
                                {
                                    Vector3 position = new Vector3(MethodsForGL.GetFirtPosition(ID).X,
                                        MethodsForGL.GetFirtPosition(ID).Y + maxHeight,
                                        MethodsForGL.GetFirtPosition(ID).Z);

                                    DataBase.ShaderObjs.Use();
                                    DataBase.ShaderObjs.SetVector3("mPosition", position);
                                    DataBase.ShaderObjs.Start();
                                    DataBase.InternalModels.RenderModel(Consts.ModelKeyLadderObj);

                                    maxHeight += DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.Y;
                                }

                                Vector3 UpperBoundary = new Vector3(DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.X,
                                   maxHeight,
                                   DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.Z);

                                //DataBase.ShaderBoundingBox.Use();
                                DataBase.ShaderBoundingBox.Start();
                                BoundingBox.draw(UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].LowerBoundary - boundOff);
                            }
                            else if (stepCount <= -2)
                            {
                                float minHeight = DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.Y;
                                Vector3 position1 = new Vector3(
                                      MethodsForGL.GetFirtPosition(ID).X,
                                      MethodsForGL.GetFirtPosition(ID).Y - minHeight,
                                      MethodsForGL.GetFirtPosition(ID).Z);

                                DataBase.ShaderObjs.Use();
                                DataBase.ShaderObjs.SetVector3("mPosition", position1);
                                DataBase.ShaderObjs.Start();
                                DataBase.InternalModels.RenderModel(Consts.ModelKeyLadderObj);

                                for (int i = 1; i < -stepCount; i++)
                                {
                                    minHeight += DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.Y;

                                    Vector3 position = new Vector3(
                                        MethodsForGL.GetFirtPosition(ID).X,
                                        MethodsForGL.GetFirtPosition(ID).Y - minHeight,
                                        MethodsForGL.GetFirtPosition(ID).Z);

                                    DataBase.ShaderObjs.Use();
                                    DataBase.ShaderObjs.SetVector3("mPosition", position);
                                    DataBase.ShaderObjs.Start();
                                    DataBase.InternalModels.RenderModel(Consts.ModelKeyLadderObj);
                                }

                                Vector3 UpperBoundary = new Vector3(
                                    DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.X,
                               DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].LowerBoundary.Y,
                               DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.Z);

                                Vector3 LowerBoundary = new Vector3(
                                    DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].LowerBoundary.X,
                                   -minHeight,
                                   DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].LowerBoundary.Z);

                                //DataBase.ShaderBoundingBox.Use();
                                DataBase.ShaderBoundingBox.Start();
                                BoundingBox.draw(UpperBoundary + boundOff, LowerBoundary - boundOff);
                            }
                            else 
                            {
                                if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyLadderError))
                                {
                                    //DataBase.ShaderObjs.Use();
                                    DataBase.ShaderObjs.Start();
                                    DataBase.InternalModels.RenderModel(Consts.ModelKeyLadderError);

                                    //DataBase.ShaderBoundingBox.Use();
                                    DataBase.ShaderBoundingBox.Start();
                                    BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyLadderError].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyLadderError].LowerBoundary - boundOff);
                                }
                            
                            }
                        }
                        else
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw(boundNoneExtras, -boundNoneExtras);
                        }
                    }
                    break;
                case SpecialType.T12_AshleyHideCommand:
                    if (!Globals.HideExtraExceptWarpDoor)
                    {
                        if (Globals.UseMoreSpecialColors)
                        {
                            mColor = Globals.GL_MoreColor_T12_AshleyHideCommand;
                        }

                        DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                        DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
                        DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                        DataBase.ShaderBoundingBox.SetVector3("mPosition", MethodsForGL.GetAshleyPoint(ID));
                        if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                        {
                            mColor = Globals.GL_ColorSelected;
                        }
                        DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                        DataBase.ShaderObjs.Use();
                        DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
                        DataBase.ShaderObjs.SetMatrix4("mRotation", Matrix4.Identity);
                        DataBase.ShaderObjs.SetAltRotation(OldRotation.Identity);
                        DataBase.ShaderObjs.SetVector3("mPosition", MethodsForGL.GetAshleyPoint(ID));

                        if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyAshleyPoint))
                        {
                            DataBase.ShaderObjs.Start();
                            DataBase.InternalModels.RenderModel(Consts.ModelKeyAshleyPoint);

                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyAshleyPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyAshleyPoint].LowerBoundary - boundOff);
                        }
                        else
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw(boundNoneExtras, -boundNoneExtras);
                        }

                        DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.SetVector3("mPosition", Vector3.Zero);
                        DataBase.ShaderBoundingBox.Start();
                        BoundingBox.drawTriggerZone(MethodsForGL.GetAshleyHidingZoneCorner(ID));
                    }
                    break;
                case SpecialType.T15_AdaGrappleGun:
                    if (!Globals.HideExtraExceptWarpDoor)
                    {
                        if (SubId == 0)
                        {
                            RenderGrappleGun(item, MethodsForGL, ID, SubId, FileFormat, MethodsForGL.GetFirtPosition(ID));
                        }
                        else if (SubId == 1)
                        {
                            RenderGrappleGun(item, MethodsForGL, ID, SubId, FileFormat, MethodsForGL.GetGrappleGunEndPosition(ID));
                        }
                        else if (SubId == 2 && MethodsForGL.GetGrappleGunParameter3(ID) != 0)
                        {
                            RenderGrappleGun(item, MethodsForGL, ID, SubId, FileFormat, MethodsForGL.GetGrappleGunThirdPosition(ID));
                        }
                    }
                    break;
                default:
                    break;
            }
        }

        private static void RenderGrappleGun(Object3D item, Class.ObjMethods.ExtrasMethodsForGL MethodsForGL, ushort ID, byte SubId, SpecialFileFormat FileFormat, Vector3 position) 
        {
            Vector4 mColor = Globals.GL_ColorEXTRAS;
            if (Globals.UseMoreSpecialColors)
            {
                mColor = Globals.GL_MoreColor_T15_AdaGrappleGun;
            }

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", MethodsForGL.GetGrappleGunFacingAngleRotation(ID));
            DataBase.ShaderBoundingBox.SetAltRotation(MethodsForGL.GetGrappleGunFacingAngleAltRotation(ID));
            DataBase.ShaderBoundingBox.SetVector3("mPosition", position);
            if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
            {
                mColor = Globals.GL_ColorSelected;
            }
            DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

            DataBase.ShaderObjs.Use();
            DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
            DataBase.ShaderObjs.SetMatrix4("mRotation", MethodsForGL.GetGrappleGunFacingAngleRotation(ID));
            DataBase.ShaderObjs.SetAltRotation(MethodsForGL.GetGrappleGunFacingAngleAltRotation(ID));
            DataBase.ShaderObjs.SetVector3("mPosition", position);

            if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyGrappleGunPoint))
            {
                DataBase.ShaderObjs.Start();
                DataBase.InternalModels.RenderModel(Consts.ModelKeyGrappleGunPoint);

                //DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyGrappleGunPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyGrappleGunPoint].LowerBoundary - boundOff);
            }
            else
            {
                //DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw(boundNoneExtras, -boundNoneExtras);
            }


        }

        private static void RenderPosTriggerZoneBox()
        {
            if (Globals.RenderItemsITA)
            {
                foreach (TreeNode item in DataBase.NodeITA.Nodes)
                {
                    if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                    RenderPosTriggerZoneBoxSubPart((Object3D)item, DataBase.NodeITA.MethodsForGL);
                }
            }

            if (Globals.RenderEventsAEV)
            {
                foreach (TreeNode item in DataBase.NodeAEV.Nodes)
                {
                    if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                    RenderPosTriggerZoneBoxSubPart((Object3D)item, DataBase.NodeAEV.MethodsForGL);
                }
            }
        }

        private static void RenderPosTriggerZoneBoxSubPart(Object3D item, Class.ObjMethods.SpecialMethodsForGL MethodsForGL) 
        {
            Vector4 mColor = new Vector4(0, 0, 0, 0);

            ushort ID = item.ObjLineRef;
            GroupType Group = item.Group;

            if (Group == GroupType.ITA)
            {
                mColor = Globals.GL_ColorITA;
            }
            else if (Group == GroupType.AEV)
            {
                mColor = Globals.GL_ColorAEV;
            }

            if (Globals.UseMoreSpecialColors)
            {
                mColor = ReturnMoreSpecialColor(MethodsForGL.GetSpecialType(ID), mColor);
            }
            if (!MethodsForGL.GetIsEnabled(ID)) mColor = Globals.GL_ColorDisabled;

            if (MethodsForGL.GetSpecialType(ID) != SpecialType.T03_Items && Globals.RenderSpecialTriggerZone)
            {
                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", Vector3.Zero);
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode())) { mColor = Globals.GL_ColorSelected; }
                mColor.W = 0.1f;
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                if (MethodsForGL.GetZoneCategory(ID) == SpecialZoneCategory.Category01)
                {
                    BoundingBox.drawTriggerZone_TransparentSolid(MethodsForGL.GetTriggerZone(ID));
                }
                else if (MethodsForGL.GetZoneCategory(ID) == SpecialZoneCategory.Category02)
                {
                    Vector2[] v = MethodsForGL.GetCircleTriggerZone(ID);
                    BoundingBox.drawCircleTriggerZone_TransparentSolid(v[0], v[1], v[2].X);
                }
            }
        }

        private static Vector4 ReturnMoreSpecialColor(SpecialType specialType, Vector4 color) 
        {
            switch (specialType)
            {
                case SpecialType.T00_GeneralPurpose: return Globals.GL_MoreColor_T00_GeneralPurpose;
                case SpecialType.T01_WarpDoor: return Globals.GL_MoreColor_T01_DoorWarp;
                case SpecialType.T02_CutSceneEvents: return Globals.GL_MoreColor_T02_CutSceneEvents;
                case SpecialType.T06_MulitTriggerZone: return Globals.GL_MoreColor_T06_MulitTriggerZone;
                case SpecialType.T04_GroupedEnemyTrigger: return Globals.GL_MoreColor_T04_GroupedEnemyTrigger;
                case SpecialType.T05_Message: return Globals.GL_MoreColor_T05_Message;
                case SpecialType.T08_TypeWriter: return Globals.GL_MoreColor_T08_TypeWriter;
                case SpecialType.T0A_DamagesThePlayer: return Globals.GL_MoreColor_T0A_DamagesThePlayer;
                case SpecialType.T0B_FalseCollision: return Globals.GL_MoreColor_T0B_FalseCollision;
                case SpecialType.T0D_Unknown: return Globals.GL_MoreColor_T0D_Unknown;
                case SpecialType.T0E_Crouch: return Globals.GL_MoreColor_T0E_Crouch;
                case SpecialType.T10_FixedLadderClimbUp: return Globals.GL_MoreColor_T10_FixedLadderClimbUp;
                case SpecialType.T11_ItemDependentEvents: return Globals.GL_MoreColor_T11_ItemDependentEvents;
                case SpecialType.T12_AshleyHideCommand: return Globals.GL_MoreColor_T12_AshleyHideCommand;
                case SpecialType.T13_LocalTeleportation: return Globals.GL_MoreColor_T13_LocalTeleportation;
                case SpecialType.T14_UsedForElevators: return Globals.GL_MoreColor_T14_UsedForElevators;
                case SpecialType.T15_AdaGrappleGun: return Globals.GL_MoreColor_T15_AdaGrappleGun;
            }
            return color;
        }

        #endregion


        #region Select mode Render
        /// <summary>
        /// Paints every clickable thing with its id as the color. Three layers, each one over the one before, all of them hidden
        /// behind the walls of the room:
        ///   1. surfaces and volumes: room objects of the SMX, SMD, SAT / EAT, trigger zones, big effect particles;
        ///   2. shapes that are only lines or see-through: effects, lights in game mode, bodies of the cameras;
        ///   3. objects.
        /// So an enemy or item inside a trigger zone can be clicked although the front of the zone is nearer.
        /// What is painted has to match what Render() shows: use the same helpers for position and size.
        /// </summary>
        public static void RenderToSelect(ref Matrix4 camMtx, ref Matrix4 ProjMatrix)
        {
            Matrix4 view = camMtx, projection = ProjMatrix;
            Vector3 eye = Vector3.Zero;
            bool cameraView = ApplyCameraView(ref view, ref projection, ref eye);

            GL.Enable(EnableCap.DepthTest);
            GL.DepthFunc(DepthFunction.Less);
            GL.DepthMask(true);
            GL.Disable(EnableCap.CullFace); // the zone quads have no fixed winding
            GL.Disable(EnableCap.Blend);
            GL.Disable(EnableCap.Dither);   // the exact color is the id
            GL.Disable(EnableCap.Multisample);
            GL.ClearColor(System.Drawing.Color.White);
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            // ----- 1
            RenderPickSurfaces(view, projection);
            if (DataBase.FileSAT != null || DataBase.FileEAT != null) CollisionRender.RenderToSelect(view, projection);
            if (Globals.RenderEventsAEV) RenderSpecialList_ToSelect(DataBase.NodeAEV, DataBase.NodeAEV.MethodsForGL, true);
            if (Globals.RenderItemsITA) RenderSpecialList_ToSelect(DataBase.NodeITA, DataBase.NodeITA.MethodsForGL, true);
            if (Globals.RenderExtraObjs) RenderExtras_ToSelect(true);
            if (Globals.RenderFileBLK) RenderFileBLK_ToSelect();
            if (Globals.RenderFileCAM_Zone) RenderFileCAM_Zone_ToSelect();
            if (Globals.RenderFileFSE) RenderFileFSE_ToSelect();
            if (Globals.RenderFileSAR) RenderFileSAR_ToSelect();
            if (Globals.RenderFileEAR) RenderFileEAR_ToSelect();
            Class.Re4Eff.EffInGame.RenderPickProxies(true);

            // ----- 2
            NextPickLayer(view, projection);
            Class.Re4Eff.EffInGame.RenderPickProxies(false);
            if (Globals.RenderFileLIT_Entrys && Globals.LightShowInGame) RenderLightShapes_ToSelect();
            if (Globals.RenderFileCAM && !cameraView) RenderFileCAM_Cameras_ToSelect(view, projection, false);
            if (Globals.RenderEventsAEV) RenderItemAreas_ToSelect(DataBase.NodeAEV, DataBase.NodeAEV.MethodsForGL, 4);
            if (Globals.RenderItemsITA) RenderItemAreas_ToSelect(DataBase.NodeITA, DataBase.NodeITA.MethodsForGL, 3);

            // ----- 3
            NextPickLayer(view, projection);
            if (Globals.RenderEnemyESL) RenderEnemyESL_ToSelect();
            if (Globals.RenderExtraObjs) RenderExtras_ToSelect(false);
            if (Globals.RenderEventsAEV) RenderSpecialList_ToSelect(DataBase.NodeAEV, DataBase.NodeAEV.MethodsForGL, false);
            if (Globals.RenderItemsITA) RenderSpecialList_ToSelect(DataBase.NodeITA, DataBase.NodeITA.MethodsForGL, false);
            if (Globals.RenderEtcmodelETS) RenderEtcModelETS_ToSelect();
            if (Globals.RenderFileEMI) RenderFileEMI_ToSelect();
            if (DataBase.FileSLD != null && Globals.RenderFileSLD) RenderFileSLD_ToSelect();
            if (Globals.RenderFileSHD) RenderFileSHD_ToSelect();
            if (Globals.RenderFileAVL) RenderFileAVL_ToSelect();
            if (Globals.RenderFileRTP) RenderFileRTP_ToSelect();
            if (DataBase.NodeLeonSpawn != null && DataBase.NodeLeonSpawn.Data != null) RenderLeonSpawn_ToSelect();
            if (Globals.RenderFileESE) RenderFileESE_ToSelect();
            if (Globals.RenderFileLIT_Entrys) RenderFileLIT_Entrys_ToSelect();
            if (Globals.RenderFileLIT_Groups) RenderFileLIT_Groups_ToSelect();
            if (Globals.RenderFileEFFBLOB)
            {
                RenderFileEFF_EffectGroup_ToSelect(DataBase.NodeEFF_Table7_Effect_0, 9);
                RenderFileEFF_EffectGroup_ToSelect(DataBase.NodeEFF_Table8_Effect_1, 10);
                RenderFileEFF_EffectEntry_ToSelect();
                RenderFileEFF_Table9_ToSelect();
            }
            if (Globals.RenderFileDSE) RenderFileDSE_ToSelect();
            if (Globals.RenderFileCAM && !cameraView) RenderFileCAM_Cameras_ToSelect(view, projection, true);
            RenderBadLocks_ToSelect(view, projection);
            RenderTriggerZoneCorners_ToSelect(view, projection);

            GL.Enable(EnableCap.Dither);
            GL.Enable(EnableCap.Multisample);
        }

        /// <summary>The same walls again, but only their depth: what follows covers the ids painted so far.</summary>
        private static void NextPickLayer(Matrix4 view, Matrix4 projection)
        {
            GL.Clear(ClearBufferMask.DepthBufferBit);
            GL.ColorMask(false, false, false, false);
            RenderPickSurfaces(view, projection);
            GL.ColorMask(true, true, true, true);
        }

        /// <summary>The room (black, or the id of its SMX record) and the SMD objects.</summary>
        private static void RenderPickSurfaces(Matrix4 view, Matrix4 projection)
        {
            bool room = Globals.RenderRoom && DataBase.SelectedRoom != null;
            if (room && Globals.UseOldGL)
            {
                DataBase.ShaderRoom.Use();
                DataBase.ShaderRoom.SetMatrix4("view", view);
                DataBase.ShaderRoom.SetMatrix4("projection", projection);
                DataBase.ShaderRoom.Start();
                DataBase.SelectedRoom.Render_Solid();
            }

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetMatrix4("view", view);
            DataBase.ShaderBoundingBox.SetMatrix4("projection", projection);
            if (room && !Globals.UseOldGL)
            {
                var colors = new Dictionary<int, Vector4>();
                if (DataBase.FileSMX != null && DataBase.NodeSMX != null)
                {
                    foreach (TreeNode item in DataBase.NodeSMX.Nodes)
                    {
                        Object3D node = item as Object3D;
                        if (node == null || DataBase.HiddenNodes.ContainsKey(item.GetHashCode()) || node.ObjLineRef >= DataBase.FileSMX.Entries.Count) continue;
                        int smxId = DataBase.FileSMX.Entries[node.ObjLineRef].UseSMXID;
                        if (!colors.ContainsKey(smxId)) colors[smxId] = PickColor(node.ObjLineRef, 29);
                    }
                }
                DataBase.SelectedRoom.RenderPick(colors);
            }
            if (DataBase.FileSMD != null && Globals.RenderFileSMD) SmdEditor.RenderBoxes(true);
        }

        private static void RenderSpecialList_ToSelect(TreeNode list, Class.ObjMethods.SpecialMethodsForGL methods, bool zones)
        {
            foreach (TreeNode item in list.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                RenderSpecial_ToSelect((Object3D)item, methods, zones);
            }
        }

        /// <summary>The circle of an item that is shown inside an enemy or ETS: around their box it is the only way to click the item.</summary>
        private static void RenderItemAreas_ToSelect(TreeNode list, Class.ObjMethods.SpecialMethodsForGL methods, int number)
        {
            if (!Globals.RenderItemTriggerRadius) return;
            foreach (Object3D item in list.Nodes.OfType<Object3D>())
            {
                ushort ID = item.ObjLineRef;
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode()) || methods.GetSpecialType(ID) != SpecialType.T03_Items || !methods.GetIsAtOtherObject(ID)) continue;
                Class.AnmPlayer.TryAttachment(item, out Matrix4 followRotation, out Vector3 followOffset);
                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", followRotation);
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", Vector3.TransformVector(methods.GetItemPosition(ID), followRotation) + followOffset);
                DataBase.ShaderBoundingBox.SetVector4("mColor", PickColor(ID, number));
                DataBase.ShaderBoundingBox.Start();
                BoundingBox.drawCircleTriggerZone_solid(Vector2.Zero, new Vector2(-0.5f, 1f), methods.GetItemTrigggerRadius(ID)); // a little height, or the floor hides it
            }
        }

        /// <summary>In game mode a light is a cone or a panel instead of a box: its lines are clickable too.</summary>
        private static void RenderLightShapes_ToSelect()
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
            foreach (TreeNode item in DataBase.NodeLIT_Entrys.Nodes)
            {
                ushort ID = ((Object3D)item).ObjLineRef;
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode()) || !Class.Re4Lit.LitSceneBuilder.IsInActiveGroup(ID)) continue;
                DataBase.ShaderBoundingBox.SetVector3("mPosition", GetLitEntryPosition(ID));
                Class.Re4Lit.LitGizmoRenderer.Draw(ID, false, PickColor(ID, 8));
            }
        }

        /// <summary>Size of an object that is only a marker: its internal model, or a plain box without one.</summary>
        private static void MarkerBounds(string modelKey, Vector3 none, out Vector3 upper, out Vector3 lower)
        {
            Class.Model3D model;
            bool found = DataBase.InternalModels.Models.TryGetValue(modelKey, out model);
            upper = found ? model.UpperBoundary + boundOff : none;
            lower = found ? model.LowerBoundary - boundOff : -none;
        }

        private static void DrawMarker_ToSelect(string modelKey, Vector3 none)
        {
            Vector3 upper, lower;
            MarkerBounds(modelKey, none, out upper, out lower);
            BoundingBox.draw_solid(upper, lower);
        }

        private static void RenderEnemyESL_ToSelect()
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);

            foreach (TreeNode item in DataBase.NodeESL.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;
                ushort EnemiesID = DataBase.NodeESL.MethodsForGL.GetEnemyModelID(ID);
                ushort EnemyRoom = DataBase.NodeESL.MethodsForGL.GetEnemyRoom(ID);
                byte EnableState = DataBase.NodeESL.MethodsForGL.GetEnableState(ID);

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)1 / 255, 1f);

                if (Globals.RenderDisabledEnemy || !Utils.IsDelayedEslSpawn(EnableState))
                {
                    if (Globals.RenderDontShowOnlyDefinedRoom || EnemyRoom == Globals.RenderEnemyFromDefinedRoom)
                    {

                        DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.SetMatrix4("mRotation", DataBase.NodeESL.MethodsForGL.GetRotation(ID));
                        DataBase.ShaderBoundingBox.SetVector3("mScale", DataBase.NodeESL.MethodsForGL.GetPreviewScale(ID));
                        DataBase.ShaderBoundingBox.SetAltRotation(DataBase.NodeESL.MethodsForGL.GetOldRotation(ID));
                        DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeESL.MethodsForGL.GetPosition(ID));
                        DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                        // same model as the visible pass, so the clickable box matches it
                        Class.EmModels.Enemy emModel = Globals.LoadModelEnemyBin ? Class.EmModels.GetOrLoad(EnemiesID, DataBase.NodeESL.MethodsForGL.GetEnemyFlags(ID), DataBase.NodeESL.MethodsForGL.GetEnemySet(ID)) : null;

                        if (!DataBase.EnemiesIDs.ContainsKey(EnemiesID))
                        {
                            string eId = EnemiesID.ToString("X4");
                            eId = eId[0].ToString() + eId[1].ToString() + "FF";
                            EnemiesID = ushort.Parse(eId, System.Globalization.NumberStyles.HexNumber);
                        }

                        //DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.Start();
                        if (emModel != null)
                        {
                            BoundingBox.draw_solid(emModel.Upper + boundOff, emModel.Lower - boundOff);
                        }
                        else if (DataBase.EnemiesIDs.ContainsKey(EnemiesID) && !DataBase.EnemiesIDs[EnemiesID].UseInternalModel && DataBase.EnemiesModels.Models.ContainsKey(DataBase.EnemiesIDs[EnemiesID].ModelKey))
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            BoundingBox.draw_solid(DataBase.EnemiesModels.Models[DataBase.EnemiesIDs[EnemiesID].ModelKey].UpperBoundary + boundOff, DataBase.EnemiesModels.Models[DataBase.EnemiesIDs[EnemiesID].ModelKey].LowerBoundary - boundOff);
                        }
                        else if (DataBase.EnemiesIDs.ContainsKey(EnemiesID) && DataBase.EnemiesIDs[EnemiesID].UseInternalModel && DataBase.InternalModels.Models.ContainsKey(DataBase.EnemiesIDs[EnemiesID].ModelKey))
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            BoundingBox.draw_solid(DataBase.InternalModels.Models[DataBase.EnemiesIDs[EnemiesID].ModelKey].UpperBoundary + boundOff, DataBase.InternalModels.Models[DataBase.EnemiesIDs[EnemiesID].ModelKey].LowerBoundary - boundOff);
                        }
                        else
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            BoundingBox.draw_solid(boundNoneEnemy, -boundNoneEnemy);
                        }

                    }
                }

            }

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One); // do not leak an enemy scale into the next renderer
        }

        private static void RenderEtcModelETS_ToSelect()
        {
            foreach (TreeNode item in DataBase.NodeETS.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)2 / 255, 1f);

                Vector3 boundOffFix = boundOff;
                Vector3 scale = DataBase.NodeETS.MethodsForGL.GetScale(ID);
                if (scale.X < 0) { boundOffFix.X *= -1; }
                if (scale.Y < 0) { boundOffFix.Y *= -1; }
                if (scale.Z < 0) { boundOffFix.Z *= -1; }

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", DataBase.NodeETS.MethodsForGL.GetAngle(ID));
                DataBase.ShaderBoundingBox.SetAltRotation(DataBase.NodeETS.MethodsForGL.GetOldRotation(ID));
                DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeETS.MethodsForGL.GetPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                ushort EtcModelID = DataBase.NodeETS.MethodsForGL.GetEtcModelID(ID);

                //DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.Start();
                Class.Model3D etmLinkedModelSelect = null;
                if (Globals.LoadModelEts != Class.Enums.LoadModelEtsMode.Xfile
                    && DataBase.EtcModelIDs.ContainsKey(EtcModelID) && !DataBase.EtcModelIDs[EtcModelID].UseInternalModel)
                {
                    etmLinkedModelSelect = Class.EtmModels.GetOrLoadModel(EtcModelID);
                }

                if (etmLinkedModelSelect != null)
                {
                    BoundingBox.draw_solid((etmLinkedModelSelect.UpperBoundary * DataBase.NodeETS.MethodsForGL.GetScale(ID)) + boundOffFix, (etmLinkedModelSelect.LowerBoundary * DataBase.NodeETS.MethodsForGL.GetScale(ID)) - boundOffFix);
                }
                else if (DataBase.EtcModelIDs.ContainsKey(EtcModelID) && !DataBase.EtcModelIDs[EtcModelID].UseInternalModel && DataBase.EtcModels.Models.ContainsKey(DataBase.EtcModelIDs[EtcModelID].ModelKey))
                {
                    //DataBase.ShaderBoundingBox.Use();
                    BoundingBox.draw_solid((DataBase.EtcModels.Models[DataBase.EtcModelIDs[EtcModelID].ModelKey].UpperBoundary * DataBase.NodeETS.MethodsForGL.GetScale(ID)) + boundOffFix, (DataBase.EtcModels.Models[DataBase.EtcModelIDs[EtcModelID].ModelKey].LowerBoundary * DataBase.NodeETS.MethodsForGL.GetScale(ID)) - boundOffFix);
                }
                else if (DataBase.EtcModelIDs.ContainsKey(EtcModelID) && DataBase.EtcModelIDs[EtcModelID].UseInternalModel && DataBase.InternalModels.Models.ContainsKey(DataBase.EtcModelIDs[EtcModelID].ModelKey))
                {
                    //DataBase.ShaderBoundingBox.Use();
                    BoundingBox.draw_solid((DataBase.InternalModels.Models[DataBase.EtcModelIDs[EtcModelID].ModelKey].UpperBoundary * DataBase.NodeETS.MethodsForGL.GetScale(ID)) + boundOffFix, (DataBase.InternalModels.Models[DataBase.EtcModelIDs[EtcModelID].ModelKey].LowerBoundary * DataBase.NodeETS.MethodsForGL.GetScale(ID)) - boundOffFix);
                }
                else
                {
                    //DataBase.ShaderBoundingBox.Use();
                    BoundingBox.draw_solid(boundNoneEtcModel, -boundNoneEtcModel);
                }

            }

        }

        private static void RenderFileEMI_ToSelect()
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);

            foreach (TreeNode item in DataBase.NodeEMI.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)6 / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", DataBase.NodeEMI.MethodsForGL.GetAngle(ID));
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeEMI.MethodsForGL.GetPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                DrawMarker_ToSelect(Consts.ModelKeyEMIPoint, boundNoneEMI);
            }
        }

        /// <summary>
        /// Leon's first-map spawn: drawn like the AEV Warp Door destination (arrow model, or a
        /// box when the model is missing) at the position/angle read from bio4.exe.
        /// </summary>
        private static void RenderLeonSpawn()
        {
            var data = DataBase.NodeLeonSpawn.Data;
            foreach (TreeNode item in DataBase.NodeLeonSpawn.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;

                Vector4 mColor = Globals.GL_ColorEXTRAS;
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                {
                    mColor = Globals.GL_ColorSelected;
                }

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", data.GetRotationGL());
                DataBase.ShaderBoundingBox.SetAltRotation(data.GetAltRotationGL());
                DataBase.ShaderBoundingBox.SetVector3("mPosition", data.GetPositionGL());
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                DataBase.ShaderObjs.Use();
                DataBase.ShaderObjs.SetVector3("mScale", Vector3.One);
                DataBase.ShaderObjs.SetMatrix4("mRotation", data.GetRotationGL());
                DataBase.ShaderObjs.SetAltRotation(data.GetAltRotationGL());
                DataBase.ShaderObjs.SetVector3("mPosition", data.GetPositionGL());

                if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyWarpPoint))
                {
                    DataBase.ShaderObjs.Start();
                    DataBase.InternalModels.RenderModel(Consts.ModelKeyWarpPoint);

                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(DataBase.InternalModels.Models[Consts.ModelKeyWarpPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyWarpPoint].LowerBoundary - boundOff);
                }
                else
                {
                    DataBase.ShaderBoundingBox.Start();
                    BoundingBox.draw(boundNoneExtras, -boundNoneExtras);
                }
            }
        }

        private static void RenderLeonSpawn_ToSelect()
        {
            var data = DataBase.NodeLeonSpawn.Data;
            foreach (TreeNode item in DataBase.NodeLeonSpawn.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)22 / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", data.GetRotationGL());
                DataBase.ShaderBoundingBox.SetAltRotation(data.GetAltRotationGL());
                DataBase.ShaderBoundingBox.SetVector3("mPosition", data.GetPositionGL());
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyWarpPoint))
                {
                    BoundingBox.draw_solid(DataBase.InternalModels.Models[Consts.ModelKeyWarpPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyWarpPoint].LowerBoundary - boundOff);
                }
                else
                {
                    BoundingBox.draw_solid(boundNoneExtras, -boundNoneExtras);
                }
            }
        }

        private static void RenderFileRTP_ToSelect()
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);

            RtpMarkerBounds(out Vector3 upper, out Vector3 lower);
            var pickPadding = new Vector3(0.3f);

            foreach (TreeNode item in DataBase.NodeRTP.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)19 / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeRTP.MethodsForGL.GetNodePosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw_solid(upper + pickPadding, lower - pickPadding);
            }
        }

        private static void RenderFileESE_ToSelect()
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);

            foreach (TreeNode item in DataBase.NodeESE.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)7 / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeESE.MethodsForGL.GetPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                DrawMarker_ToSelect(Consts.ModelKeyESEPoint, boundNoneESE);
            }
        }

        private static void RenderFileLIT_Entrys_ToSelect()
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);

            foreach (TreeNode item in DataBase.NodeLIT_Entrys.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;
                if (Globals.LightShowInGame && !Class.Re4Lit.LitSceneBuilder.IsInActiveGroup(ID)) continue; // hidden in game mode, so not clickable

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)8 / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", GetLitEntryPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                if (Globals.LightShowInGame) BoundingBox.draw_solid(boundNoneLIT, -boundNoneLIT); // the point
                else DrawMarker_ToSelect(Consts.ModelKeyLITPoint, boundNoneLIT);
            }
        }

        /// <summary>
        /// LIT Groups have no position data of their own (they only reference how many LIT
        /// Entrys belong to the group). Like DSE, entries are laid out on a simple grid around
        /// the world origin purely so each one is visible and individually pickable.
        /// </summary>
        private static Vector3 GetLITGroupGridPosition(int index)
        {
            const int columns = 10;
            float spacing = boundNoneLIT.X * 4f;
            int row = index / columns;
            int col = index % columns;
            return new Vector3(col * spacing, boundNoneLIT.Y * 6f, row * spacing);
        }

        private static void RenderFileLIT_Groups()
        {
            if (DataBase.NodeLIT_Groups.Nodes.Count == 0) { return; }

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);

            int i = 0;
            foreach (TreeNode item in DataBase.NodeLIT_Groups.Nodes)
            {
                Vector3 gridPosition = GetLITGroupGridPosition(i);
                i++;
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;

                Vector4 mColor = Globals.GL_ColorLIT;
                if (DataBase.SelectedNodes.ContainsKey(item.GetHashCode()))
                {
                    mColor = Globals.GL_ColorSelected;
                }
                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mPosition", gridPosition);
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw(boundNoneLIT, -boundNoneLIT);
            }
        }

        private static void RenderFileLIT_Groups_ToSelect()
        {
            if (DataBase.NodeLIT_Groups.Nodes.Count == 0) { return; }

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);

            int i = 0;
            foreach (TreeNode item in DataBase.NodeLIT_Groups.Nodes)
            {
                ushort ID = ((Object3D)item).ObjLineRef;
                Vector3 gridPosition = GetLITGroupGridPosition(i);
                i++;
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)17 / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mPosition", gridPosition);
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                BoundingBox.draw_solid(boundNoneLIT, -boundNoneLIT);
            }
        }

        private static void RenderFileEFF_EffectGroup_ToSelect(NewAge_EFF_EffectGroup_NodeGroup nodeGroup, int listId)
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);

            foreach (TreeNode item in nodeGroup.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)listId / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", nodeGroup.MethodsForGL.GetAngle(ID));
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", nodeGroup.MethodsForGL.GetPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                DrawMarker_ToSelect(Consts.ModelKeyEffGroupPoint, boundNoneEFF_EffectGroup);
            }
        }

        private static void RenderFileEFF_EffectEntry_ToSelect()
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);

            foreach (TreeNode item in DataBase.NodeEFF_EffectEntry.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                if (IsEffEntryReplacedByEffect(item)) continue; // the effect itself picks its group
                ushort ID = ((Object3D)item).ObjLineRef;
                Vector3 entryPosition;
                Matrix4 entryRotation;
                if (!TryGetEffEntryPose(ID, out entryPosition, out entryRotation)) continue;

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)11 / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", entryRotation);
                DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                DataBase.ShaderBoundingBox.SetVector3("mPosition", entryPosition);
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                Class.Model3D linkedModel = GetEffEntryModel(ID);
                if (linkedModel != null && Globals.EffShowInGame) linkedModel.DrawShape(); // no box is shown there
                else if (linkedModel != null) BoundingBox.draw_solid(linkedModel.UpperBoundary + boundOff, linkedModel.LowerBoundary - boundOff);
                else DrawMarker_ToSelect(Consts.ModelKeyEffEntryPoint, boundNoneEFF_EffectEntry);
            }
        }

        private static void RenderFileEFF_Table9_ToSelect()
        {
            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
            DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);

            foreach (TreeNode item in DataBase.NodeEFF_Table9.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;

                byte[] partColor = BitConverter.GetBytes(ID);
                Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)12 / 255, 1f);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mPosition", DataBase.NodeEFF_Table9.MethodsForGL.GetPosition(ID));
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                DataBase.ShaderBoundingBox.Start();
                DrawMarker_ToSelect(Consts.ModelKeyEffTable9Point, boundNoneEFF_Table9);
            }
        }

        private static void RenderSpecial_ToSelect(Object3D item, Class.ObjMethods.SpecialMethodsForGL MethodsForGL, bool zones)
        {
            Class.AnmPlayer.TryAttachment(item, out Matrix4 followRotation, out Vector3 followOffset);
            ushort ID = item.ObjLineRef;
            GroupType Group = item.Group;

            byte[] partColor = BitConverter.GetBytes(ID);

            Vector4 mColor = new Vector4(0, 0, 0, 1f);

            if (Group == GroupType.ITA)
            {
                mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)3 / 255, 1f);
            }
            else if (Group == GroupType.AEV)
            {
                mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)4 / 255, 1f);
            }

            if (MethodsForGL.GetSpecialType(ID) == SpecialType.T03_Items)
            {
                // do trigger zone
                if (zones && Globals.RenderItemTriggerZone)
                {
                    DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                    DataBase.ShaderBoundingBox.SetMatrix4("mRotation", followRotation);
                    DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                    DataBase.ShaderBoundingBox.SetVector3("mPosition", followOffset);
                    DataBase.ShaderBoundingBox.SetVector4("mColor", PickColor(ID, Group == GroupType.ITA ? SubSelection.PickItemZone : SubSelection.PickEventItemZone));
                    DataBase.ShaderBoundingBox.Start();
                    if (MethodsForGL.GetZoneCategory(ID) == SpecialZoneCategory.Category01)
                    {
                        BoundingBox.drawTriggerZone_solid(MethodsForGL.GetTriggerZone(ID));
                    }
                    else if (MethodsForGL.GetZoneCategory(ID) == SpecialZoneCategory.Category02)
                    {
                        Vector2[] v = MethodsForGL.GetCircleTriggerZone(ID);
                        BoundingBox.drawCircleTriggerZone_solid(v[0], v[1], v[2].X);
                    }

                }

                if (zones) return;

                // do objeto item
                ushort item_ID = MethodsForGL.GetItemModelID(ID);

                SnakeModel snakePickModel = GetSnakeModel(ID, item_ID, MethodsForGL);

                DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.SetVector3("mScale", snakePickModel != null ? MethodsForGL.GetSnakeEnemyScale(ID) : Vector3.One);
                DataBase.ShaderBoundingBox.SetMatrix4("mRotation", (snakePickModel != null ? MethodsForGL.GetSnakeEnemyRotation(ID) : MethodsForGL.GetItemRotation(ID)) * followRotation);
                DataBase.ShaderBoundingBox.SetAltRotation(MethodsForGL.GetItemAltRotation(ID));
                DataBase.ShaderBoundingBox.SetVector3("mPosition", Vector3.TransformVector(MethodsForGL.GetItemPosition(ID), followRotation) + followOffset);
                DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                //DataBase.ShaderBoundingBox.Use();
                DataBase.ShaderBoundingBox.Start();
                Class.Model3D itmLinkedModelSelect = null;
                if (snakePickModel == null && Globals.LoadModelIta != Class.Enums.LoadModelItaMode.Xfile
                    && DataBase.ItemsIDs.ContainsKey(item_ID) && !DataBase.ItemsIDs[item_ID].UseInternalModel)
                {
                    itmLinkedModelSelect = Class.ItmModels.GetOrLoadModel(item_ID);
                }

                if (snakePickModel != null)
                {
                    BoundingBox.draw_solid(snakePickModel.Upper + boundOff, snakePickModel.Lower - boundOff);
                }
                else if (itmLinkedModelSelect != null)
                {
                    BoundingBox.draw_solid(itmLinkedModelSelect.UpperBoundary + boundOff, itmLinkedModelSelect.LowerBoundary - boundOff);
                }
                else if (DataBase.ItemsIDs.ContainsKey(item_ID) && !DataBase.ItemsIDs[item_ID].UseInternalModel && DataBase.ItemsModels.Models.ContainsKey(DataBase.ItemsIDs[item_ID].ModelKey))
                {
                    //DataBase.ShaderBoundingBox.Use();
                    BoundingBox.draw_solid(DataBase.ItemsModels.Models[DataBase.ItemsIDs[item_ID].ModelKey].UpperBoundary + boundOff, DataBase.ItemsModels.Models[DataBase.ItemsIDs[item_ID].ModelKey].LowerBoundary - boundOff);
                }
                else if (DataBase.ItemsIDs.ContainsKey(item_ID) && DataBase.ItemsIDs[item_ID].UseInternalModel && DataBase.InternalModels.Models.ContainsKey(DataBase.ItemsIDs[item_ID].ModelKey))
                {
                    //DataBase.ShaderBoundingBox.Use();
                    BoundingBox.draw_solid(DataBase.InternalModels.Models[DataBase.ItemsIDs[item_ID].ModelKey].UpperBoundary + boundOff, DataBase.InternalModels.Models[DataBase.ItemsIDs[item_ID].ModelKey].LowerBoundary - boundOff);
                }
                else
                {
                    //DataBase.ShaderBoundingBox.Use();
                    BoundingBox.draw_solid(boundNoneItem, -boundNoneItem);
                }


            }
            else
            {
                if (zones && Globals.RenderSpecialTriggerZone)
                {
                    DataBase.ShaderBoundingBox.Use();
                    DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                    DataBase.ShaderBoundingBox.SetMatrix4("mRotation", followRotation);
                    DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                    DataBase.ShaderBoundingBox.SetVector3("mPosition", followOffset);
                    DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);
                    DataBase.ShaderBoundingBox.Start();
                    if (MethodsForGL.GetZoneCategory(ID) == SpecialZoneCategory.Category01)
                    {
                        BoundingBox.drawTriggerZone_solid(MethodsForGL.GetTriggerZone(ID));
                    }
                    else if (MethodsForGL.GetZoneCategory(ID) == SpecialZoneCategory.Category02)
                    {
                        Vector2[] v = MethodsForGL.GetCircleTriggerZone(ID);
                        BoundingBox.drawCircleTriggerZone_solid(v[0], v[1], v[2].X);
                    }

                }
            }
        }

        private static void RenderExtras_ToSelect(bool zones)
        {
            foreach (TreeNode item in DataBase.NodeEXTRAS.Nodes)
            {
                if (DataBase.HiddenNodes.ContainsKey(item.GetHashCode())) continue;
                ushort ID = ((Object3D)item).ObjLineRef;
                var association = DataBase.Extras.AssociationList[ID];
                if (association.FileFormat == SpecialFileFormat.AEV && Globals.RenderEventsAEV)
                {
                    RenderExtrasSubPart_ToSelect((Object3D)item, DataBase.FileAEV.ExtrasMethodsForGL, association.LineID, association.SubObjID, SpecialFileFormat.AEV, zones);
                }
                else if (association.FileFormat == SpecialFileFormat.ITA && Globals.RenderItemsITA)
                {
                    RenderExtrasSubPart_ToSelect((Object3D)item, DataBase.FileITA.ExtrasMethodsForGL, association.LineID, association.SubObjID, SpecialFileFormat.ITA, zones);
                }

            }
        }

        private static void RenderExtrasSubPart_ToSelect(Object3D item, Class.ObjMethods.ExtrasMethodsForGL MethodsForGL, ushort ID, byte SubId, SpecialFileFormat FileFormat, bool zones)
        {
            SpecialType specialType = MethodsForGL.GetSpecialType(ID);
            if (zones && specialType != SpecialType.T12_AshleyHideCommand) return; // the only one with a zone

            ushort ExtraID = item.ObjLineRef;

            byte[] partColor = BitConverter.GetBytes(ExtraID);

            Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)5 / 255, 1f);

            switch (specialType)
            {
                case SpecialType.T01_WarpDoor:
                    if (Globals.RenderExtraWarpDoor)
                    {
                        DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                        DataBase.ShaderBoundingBox.SetMatrix4("mRotation", MethodsForGL.GetWarpRotation(ID));
                        DataBase.ShaderBoundingBox.SetAltRotation(MethodsForGL.GetWarpAltRotation(ID));
                        DataBase.ShaderBoundingBox.SetVector3("mPosition", MethodsForGL.GetFirtPosition(ID));
                        DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                        DataBase.ShaderBoundingBox.Start();
                        if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyWarpPoint))
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            BoundingBox.draw_solid(DataBase.InternalModels.Models[Consts.ModelKeyWarpPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyWarpPoint].LowerBoundary - boundOff);
                        }
                        else
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            BoundingBox.draw_solid(boundNoneExtras, -boundNoneExtras);
                        }


                    }
                    break;
                case SpecialType.T13_LocalTeleportation:
                    if (!Globals.HideExtraExceptWarpDoor)
                    {
                        DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                        DataBase.ShaderBoundingBox.SetMatrix4("mRotation", MethodsForGL.GetLocationAndLadderRotation(ID));
                        DataBase.ShaderBoundingBox.SetAltRotation(MethodsForGL.GetLocationAndLadderAltRotation(ID));
                        DataBase.ShaderBoundingBox.SetVector3("mPosition", MethodsForGL.GetFirtPosition(ID));
                        DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                        DataBase.ShaderBoundingBox.Start();
                        if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyLocalTeleportationPoint))
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            BoundingBox.draw_solid(DataBase.InternalModels.Models[Consts.ModelKeyLocalTeleportationPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyLocalTeleportationPoint].LowerBoundary - boundOff);
                        }
                        else
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            BoundingBox.draw_solid(boundNoneExtras, -boundNoneExtras);
                        }

                    }
                    break;
                case SpecialType.T10_FixedLadderClimbUp:
                    if (!Globals.HideExtraExceptWarpDoor)
                    {
                        DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                        DataBase.ShaderBoundingBox.SetMatrix4("mRotation", MethodsForGL.GetLocationAndLadderRotation(ID));
                        DataBase.ShaderBoundingBox.SetAltRotation(MethodsForGL.GetLocationAndLadderAltRotation(ID));
                        DataBase.ShaderBoundingBox.SetVector3("mPosition", MethodsForGL.GetFirtPosition(ID));
                        DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                        if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyLadderPoint)
                         && DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyLadderObj))
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw_solid(DataBase.InternalModels.Models[Consts.ModelKeyLadderPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyLadderPoint].LowerBoundary - boundOff);

                            sbyte stepCount = MethodsForGL.GetLadderStepCount(ID);

                            if (stepCount >= 2)
                            {
                                float maxHeight = DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.Y * stepCount;
                                Vector3 UpperBoundary = new Vector3(DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.X,
                                   maxHeight,
                                   DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.Z);

                                //DataBase.ShaderBoundingBox.Use();
                                DataBase.ShaderBoundingBox.Start();
                                BoundingBox.draw_solid(UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].LowerBoundary - boundOff);
                            }
                            else if (stepCount <= -2)
                            {
                                Vector3 UpperBoundary = new Vector3(
                                   DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.X,
                                   DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].LowerBoundary.Y,
                                   DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.Z);


                                float minHeight = DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].UpperBoundary.Y * (-stepCount);
                                Vector3 LowerBoundary = new Vector3(
                                    DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].LowerBoundary.X,
                                   (-minHeight),
                                   DataBase.InternalModels.Models[Consts.ModelKeyLadderObj].LowerBoundary.Z);

                                //DataBase.ShaderBoundingBox.Use();
                                DataBase.ShaderBoundingBox.Start();
                                BoundingBox.draw_solid(UpperBoundary + boundOff, LowerBoundary - boundOff);
                            }
                            else 
                            {
                                if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyLadderError))
                                {
                                    //DataBase.ShaderBoundingBox.Use();
                                    DataBase.ShaderBoundingBox.Start();
                                    BoundingBox.draw_solid(DataBase.InternalModels.Models[Consts.ModelKeyLadderError].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyLadderError].LowerBoundary - boundOff);
                                }

                            }
                        }
                        else
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            DataBase.ShaderBoundingBox.Start();
                            BoundingBox.draw_solid(boundNoneExtras, -boundNoneExtras);
                        }
                    }
                    break;
                case SpecialType.T12_AshleyHideCommand:
                    if (!Globals.HideExtraExceptWarpDoor)
                    {
                        DataBase.ShaderBoundingBox.Use();
                        DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
                        DataBase.ShaderBoundingBox.SetMatrix4("mRotation", Matrix4.Identity);
                        DataBase.ShaderBoundingBox.SetAltRotation(OldRotation.Identity);
                        DataBase.ShaderBoundingBox.SetVector3("mPosition", MethodsForGL.GetAshleyPoint(ID));
                        DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

                        DataBase.ShaderBoundingBox.Start();
                        if (zones)
                        {
                            DataBase.ShaderBoundingBox.SetVector3("mPosition", Vector3.Zero);
                            BoundingBox.drawTriggerZone_solid(MethodsForGL.GetAshleyHidingZoneCorner(ID));
                        }
                        else if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyAshleyPoint))
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            BoundingBox.draw_solid(DataBase.InternalModels.Models[Consts.ModelKeyAshleyPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyAshleyPoint].LowerBoundary - boundOff);
                        }
                        else
                        {
                            //DataBase.ShaderBoundingBox.Use();
                            BoundingBox.draw_solid(boundNoneExtras, -boundNoneExtras);
                        }
                    }
                    break;
                case SpecialType.T15_AdaGrappleGun:
                    if (!Globals.HideExtraExceptWarpDoor)
                    {
                        if (SubId == 0)
                        {
                            RenderGrappleGun_ToSelect(item, MethodsForGL, ID, SubId, FileFormat, MethodsForGL.GetFirtPosition(ID));
                        }
                        else if (SubId == 1)
                        {
                            RenderGrappleGun_ToSelect(item, MethodsForGL, ID, SubId, FileFormat, MethodsForGL.GetGrappleGunEndPosition(ID));
                        }
                        else if (SubId == 2 && MethodsForGL.GetGrappleGunParameter3(ID) != 0)
                        {
                            RenderGrappleGun_ToSelect(item, MethodsForGL, ID, SubId, FileFormat, MethodsForGL.GetGrappleGunThirdPosition(ID));
                        }
                    }
                    break;
                default:
                    break;
            }
        }

        private static void RenderGrappleGun_ToSelect(Object3D item, Class.ObjMethods.ExtrasMethodsForGL MethodsForGL, ushort ID, byte SubId, SpecialFileFormat FileFormat, Vector3 position)
        {
            ushort ExtraID = item.ObjLineRef;

            byte[] partColor = BitConverter.GetBytes(ExtraID);

            Vector4 mColor = new Vector4((float)partColor[0] / 255, (float)partColor[1] / 255, (float)5 / 255, 1f);

            DataBase.ShaderBoundingBox.Use();
            DataBase.ShaderBoundingBox.SetVector3("mScale", Vector3.One);
            DataBase.ShaderBoundingBox.SetMatrix4("mRotation", MethodsForGL.GetGrappleGunFacingAngleRotation(ID));
            DataBase.ShaderBoundingBox.SetAltRotation(MethodsForGL.GetGrappleGunFacingAngleAltRotation(ID));
            DataBase.ShaderBoundingBox.SetVector3("mPosition", position);
            DataBase.ShaderBoundingBox.SetVector4("mColor", mColor);

            DataBase.ShaderBoundingBox.Start();
            if (DataBase.InternalModels.Models.ContainsKey(Consts.ModelKeyGrappleGunPoint))
            {
                //DataBase.ShaderBoundingBox.Use();
                BoundingBox.draw_solid(DataBase.InternalModels.Models[Consts.ModelKeyGrappleGunPoint].UpperBoundary + boundOff, DataBase.InternalModels.Models[Consts.ModelKeyGrappleGunPoint].LowerBoundary - boundOff);
            }
            else
            {
                //DataBase.ShaderBoundingBox.Use();
                BoundingBox.draw_solid(boundNoneExtras, -boundNoneExtras);
            }

        }


        #endregion

    }
}

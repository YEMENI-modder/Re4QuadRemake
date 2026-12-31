using System;
using System.Collections.Generic;
using OpenTK;
using OpenTK.Graphics.OpenGL;
using Re4QuadExtremeEditor.src.Class.Shaders;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// The move / rotate / scale handles of the 3D view. The look and the drag math follow ImGuizmo (MIT, Cedric Guillemet),
    /// the gizmo of RE4QuadUltimateEditor (MIT, JADERLINK): the mouse ray is cut with a plane through the object, so the
    /// handle stays under the cursor at any distance.
    /// Everything is projected on the CPU and drawn as flat triangles: no GL line widths and no picking pass, both unreliable
    /// under Wine / Winlator. This class knows nothing about the files; GizmoTool applies the result to the objects.
    /// </summary>
    public class Gizmo
    {
        public enum GizmoAxis { None, X, Y, Z, PlaneYZ, PlaneXZ, PlaneXY, Free, ScaleUniform, Screen }
        public enum GizmoMode { Move, Scale, Rotate }
        /// <summary>Local: rings follow the object and arrows turn to the camera. Global: always the world axes.</summary>
        public enum GizmoOrientationMode { Local, Global }

        public GizmoOrientationMode OrientationMode { get; set; } = GizmoOrientationMode.Local;
        public GizmoMode Mode { get; set; }
        public Vector3 Position { get; set; }

        /// <summary>Direction of the X / Y / Z handle (for rings: the axis they turn around).</summary>
        public readonly Vector3[] Axes = { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ };
        /// <summary>Handles the object can use, e.g. only Y for a trigger zone ring.</summary>
        public readonly bool[] Enabled = { true, true, true };
        /// <summary>The white outer ring that turns the object around the view direction.</summary>
        public bool ScreenRing { get; set; }

        /// <summary>"Auto Size": same size on the screen at any distance.</summary>
        public bool AutoSize { get; private set; } = true;
        public void SetDistanceScaling(bool enabled) { AutoSize = enabled; }
        public const float FixedScale = 19f;

        public const int DefaultSizePercent = 100, MinSizePercent = 25, MaxSizePercent = 400;
        /// <summary>Size of the handles chosen in Options, for both Auto Size and the fixed size.</summary>
        public static int SizePercent = DefaultSizePercent;
        public static int LimitSize(int percent) { return Math.Max(MinSizePercent, Math.Min(MaxSizePercent, percent)); }

        private const float ScreenLength = 92f;    // pixels, Auto Size
        private const float PlaneMin = 0.42f, PlaneMax = 0.72f;
        private const float RingRadius = 1f, ScreenRingRadius = 1.22f;
        private const int Segments = 64;
        private const float GrabDistance = 9f;     // pixels

        private static readonly Vector4[] Colors =
        {
            new Vector4(0.90f, 0.20f, 0.24f, 1f), new Vector4(0.36f, 0.78f, 0.16f, 1f), new Vector4(0.20f, 0.45f, 0.98f, 1f)
        };
        private static readonly Vector4 White = new Vector4(0.95f, 0.95f, 0.95f, 1f);
        private static readonly Vector4 Hot = new Vector4(1f, 0.62f, 0.10f, 1f);

        // ---------------------------------------------------------------- view

        private Matrix4 view, proj;
        private int width, height;
        private Vector3 eye, camRight, camUp, camBack;
        private float size = FixedScale;
        private bool visible;

        /// <summary>Call before Render, HitTest and the drag methods, after Position / Mode / Axes are set.</summary>
        public void SetView(Matrix4 viewMatrix, Matrix4 projection, int viewWidth, int viewHeight)
        {
            view = viewMatrix;
            proj = projection;
            width = Math.Max(1, viewWidth);
            height = Math.Max(1, viewHeight);
            camRight = new Vector3(view.Row0.X, view.Row1.X, view.Row2.X);
            camUp = new Vector3(view.Row0.Y, view.Row1.Y, view.Row2.Y);
            camBack = new Vector3(view.Row0.Z, view.Row1.Z, view.Row2.Z);
            eye = -(camRight * view.Row3.X + camUp * view.Row3.Y + camBack * view.Row3.Z);

            float depth = Vector3.Dot(eye - Position, camBack);
            visible = depth > 0.05f && Math.Abs(proj.Row1.Y) > 1e-6f;
            size = AutoSize && visible ? ScreenLength * 2f * depth / (height * proj.Row1.Y) : FixedScale;
            size *= SizePercent / 100f;
        }

        public Vector3 Eye { get { return eye; } }

        /// <summary>World position to pixels; false behind the camera.</summary>
        public bool Project(Vector3 p, out Vector2 pixel)
        {
            Vector4 c = Vector4.Transform(Vector4.Transform(new Vector4(p, 1f), view), proj);
            pixel = Vector2.Zero;
            if (c.W < 1e-3f) return false;
            pixel = new Vector2((c.X / c.W + 1f) * 0.5f * width, (1f - c.Y / c.W) * 0.5f * height);
            return true;
        }

        /// <summary>Goes to another place of the same view.</summary>
        internal void MoveView(Vector3 position)
        {
            Position = position;
            SetView(view, proj, width, height);
        }

        /// <summary>
        /// Ray through a pixel, read from the same matrices the view is drawn with (row-vector convention: the columns of the
        /// upper 3x3 are right / up / back).
        /// </summary>
        public bool BuildRay(float mx, float my, out Vector3 origin, out Vector3 direction)
        {
            origin = eye;
            direction = camRight * ((2f * mx / width - 1f) / proj.Row0.X) + camUp * ((1f - 2f * my / height) / proj.Row1.Y) - camBack;
            if (direction.LengthSquared < 1e-10f) return false;
            direction.Normalize();
            return true;
        }

        private bool PlaneHit(float mx, float my, Vector3 point, Vector3 normal, out Vector3 hit)
        {
            Vector3 ro, rd;
            hit = Vector3.Zero;
            if (!BuildRay(mx, my, out ro, out rd)) return false;
            float denominator = Vector3.Dot(normal, rd);
            if (Math.Abs(denominator) < 1e-4f) return false;
            float t = Vector3.Dot(point - ro, normal) / denominator;
            if (t <= 0f) return false;
            hit = ro + rd * t;
            return true;
        }

        // ---------------------------------------------------------------- handles

        private Vector3 ToEye { get { Vector3 v = eye - Position; return v.LengthSquared < 1e-12f ? camBack : v.Normalized(); } }

        /// <summary>The arrow as it is drawn: in Local it points to the side of the camera.</summary>
        private Vector3 Handle(int axis)
        {
            bool flip = Mode != GizmoMode.Rotate && !dragging && OrientationMode == GizmoOrientationMode.Local && Vector3.Dot(ToEye, Axes[axis]) < 0f;
            if (Mode != GizmoMode.Rotate && dragging) return startHandles[axis];
            return flip ? -Axes[axis] : Axes[axis];
        }

        /// <summary>An arrow that points straight at the camera is only a dot: it cannot be dragged, so it is hidden.</summary>
        internal bool DragHandleIsPositive(int axis) => Vector3.Dot(startHandles[axis], Axes[axis]) >= 0f;

        private bool HandleUsable(int axis)
        {
            Vector2 a, b;
            return Enabled[axis] && Project(Position, out a) && Project(Position + Handle(axis) * size, out b) && (b - a).Length > ScreenPixels * 0.16f;
        }

        private float ScreenPixels
        {
            get
            {
                Vector2 a, b;
                return Project(Position, out a) && Project(Position + camRight * size, out b) ? (b - a).Length : ScreenLength;
            }
        }

        /// <summary>Corners of the square between two arrows (normal = axis), null when it is seen from the side.</summary>
        private Vector2[] PlaneQuad(int normal)
        {
            int a = (normal + 1) % 3, b = (normal + 2) % 3;
            if (!Enabled[a] || !Enabled[b] || Math.Abs(Vector3.Dot(ToEye, Axes[normal])) < 0.12f) return null;
            Vector3 u = Handle(a) * size, v = Handle(b) * size;
            var quad = new Vector2[4];
            if (!Project(Position + u * PlaneMin + v * PlaneMin, out quad[0]) || !Project(Position + u * PlaneMax + v * PlaneMin, out quad[1])
                || !Project(Position + u * PlaneMax + v * PlaneMax, out quad[2]) || !Project(Position + u * PlaneMin + v * PlaneMax, out quad[3])) return null;
            return quad;
        }

        /// <summary>The visible (front) half of a ring; the whole ring when it faces the camera.</summary>
        private List<Vector2> Ring(int axis)
        {
            Vector3 n = Axes[axis], u, v;
            Basis(n, out u, out v);
            Vector3 c = ToEye;
            bool full = Math.Abs(Vector3.Dot(n, c)) > 0.97f;
            double middle = Math.Atan2(Vector3.Dot(v, c), Vector3.Dot(u, c));
            double from = full ? 0 : middle - Math.PI / 2, span = full ? Math.PI * 2 : Math.PI;
            return Arc(u, v, from, span, RingRadius);
        }

        private List<Vector2> Arc(Vector3 u, Vector3 v, double from, double span, float radius)
        {
            var points = new List<Vector2>(Segments + 1);
            for (int i = 0; i <= Segments; i++)
            {
                double t = from + span * i / Segments;
                Vector2 p;
                if (Project(Position + (u * (float)Math.Cos(t) + v * (float)Math.Sin(t)) * (radius * size), out p)) points.Add(p);
            }
            return points;
        }

        private static void Basis(Vector3 n, out Vector3 u, out Vector3 v)
        {
            u = Vector3.Cross(Math.Abs(n.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY, n).Normalized();
            v = Vector3.Cross(n, u);
        }

        public GizmoAxis HitTest(float mx, float my)
        {
            Vector2 center, mouse = new Vector2(mx, my);
            if (!visible || !Project(Position, out center)) return GizmoAxis.None;
            GizmoAxis best = GizmoAxis.None;
            float distance = GrabDistance;

            if (Mode == GizmoMode.Rotate)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (!Enabled[i]) continue;
                    float d = DistanceToPath(mouse, Ring(i));
                    if (d < distance) { distance = d; best = GizmoAxis.X + i; }
                }
                if (ScreenRing && best == GizmoAxis.None && Math.Abs((mouse - center).Length - ScreenPixels * ScreenRingRadius) < GrabDistance) best = GizmoAxis.Screen;
                return best;
            }

            if ((mouse - center).Length < 10f) return Mode == GizmoMode.Move ? GizmoAxis.Free : GizmoAxis.ScaleUniform;
            for (int i = 0; i < 3; i++)
            {
                Vector2 tip;
                if (!HandleUsable(i) || !Project(Position + Handle(i) * (size * 1.08f), out tip)) continue;
                float d = DistanceToSegment(mouse, center, tip);
                if (d < distance) { distance = d; best = GizmoAxis.X + i; }
            }
            if (best == GizmoAxis.None && Mode == GizmoMode.Move)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector2[] quad = PlaneQuad(i);
                    if (quad != null && Inside(mouse, quad)) return GizmoAxis.PlaneYZ + i;
                }
            }
            return best;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float t = d.LengthSquared < 1e-6f ? 0f : Math.Max(0f, Math.Min(1f, Vector2.Dot(p - a, d) / d.LengthSquared));
            return (p - (a + d * t)).Length;
        }

        private static float DistanceToPath(Vector2 p, List<Vector2> path)
        {
            float best = float.MaxValue;
            for (int i = 1; i < path.Count; i++) best = Math.Min(best, DistanceToSegment(p, path[i - 1], path[i]));
            return best;
        }

        private static bool Inside(Vector2 p, Vector2[] quad)
        {
            bool positive = false, negative = false;
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = quad[i], b = quad[(i + 1) % 4];
                float cross = (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
                if (cross > 0) positive = true; else if (cross < 0) negative = true;
            }
            return !(positive && negative);
        }

        // ---------------------------------------------------------------- dragging

        private bool dragging;
        private GizmoAxis dragAxis;
        private Vector3 startPosition, planeNormal, startHit, dragDirection;
        private readonly Vector3[] startHandles = new Vector3[3];
        private Vector2 startMouse, ringTangent;
        private bool ringEdgeOn;
        private float lastAngle, ringPixels;

        /// <summary>Move: how far from where the drag began.</summary>
        public Vector3 Translation { get; private set; }
        /// <summary>Rotate: radians around RotationAxis, more than one turn is possible.</summary>
        public float Angle { get; private set; }
        public Vector3 RotationAxis { get; private set; }
        /// <summary>Scale: factor of each handle direction.</summary>
        public Vector3 Ratio { get; private set; }

        public bool BeginDrag(GizmoAxis axis, float mx, float my)
        {
            if (axis == GizmoAxis.None || !visible) return false;
            for (int i = 0; i < 3; i++) startHandles[i] = Handle(i);
            startPosition = Position;
            startMouse = new Vector2(mx, my);
            Translation = Vector3.Zero;
            Ratio = Vector3.One;
            Angle = lastAngle = 0f;
            Vector3 toEye = ToEye;

            if (Mode == GizmoMode.Rotate)
            {
                RotationAxis = axis == GizmoAxis.Screen ? toEye : Axes[axis - GizmoAxis.X];
                planeNormal = RotationAxis;
                ringEdgeOn = Math.Abs(Vector3.Dot(planeNormal, toEye)) < 0.18f;
                if (ringEdgeOn) SetupEdgeOnRing(mx, my);
                else if (!PlaneHit(mx, my, startPosition, planeNormal, out startHit)) return false;
            }
            else if (axis == GizmoAxis.Free) planeNormal = camBack;
            else if (axis >= GizmoAxis.PlaneYZ && axis <= GizmoAxis.PlaneXY) planeNormal = Axes[axis - GizmoAxis.PlaneYZ];
            else if (axis != GizmoAxis.ScaleUniform)
            {
                // of all the planes that contain the axis, the one that faces the camera most
                dragDirection = Axes[axis - GizmoAxis.X];
                planeNormal = Vector3.Cross(dragDirection, Vector3.Cross(toEye, dragDirection));
                if (planeNormal.LengthSquared < 1e-8f) return false;
                planeNormal.Normalize();
            }

            if (Mode != GizmoMode.Rotate && axis != GizmoAxis.ScaleUniform && !PlaneHit(mx, my, startPosition, planeNormal, out startHit)) return false;
            dragAxis = axis;
            dragging = true;
            return true;
        }

        /// <summary>A ring seen from its edge is a line: there the mouse movement along that line turns it.</summary>
        private void SetupEdgeOnRing(float mx, float my)
        {
            Vector2 a, b;
            Vector3 along = Vector3.Cross(RotationAxis, ToEye).Normalized();
            ringTangent = Project(startPosition, out a) && Project(startPosition + along * size, out b) && (b - a).Length > 1e-3f ? (b - a).Normalized() : Vector2.UnitX;
            ringPixels = Math.Max(20f, ScreenPixels);
        }

        /// <summary>Updates Translation / Angle / Ratio. False when this mouse position gives no result (keep the last one).</summary>
        public bool UpdateDrag(float mx, float my)
        {
            if (!dragging) return false;
            Vector3 hit;

            if (Mode == GizmoMode.Rotate)
            {
                if (ringEdgeOn)
                {
                    Angle = Vector2.Dot(new Vector2(mx, my) - startMouse, ringTangent) / ringPixels;
                    return true;
                }
                if (!PlaneHit(mx, my, startPosition, planeNormal, out hit)) return false;
                Vector3 from = startHit - startPosition, to = hit - startPosition;
                if (from.LengthSquared < 1e-10f || to.LengthSquared < 1e-10f) return false;
                float raw = (float)Math.Atan2(Vector3.Dot(Vector3.Cross(from, to), RotationAxis), Vector3.Dot(from, to));
                float step = raw - lastAngle;
                if (step > Math.PI) step -= MathHelper.TwoPi;
                else if (step < -Math.PI) step += MathHelper.TwoPi;
                Angle += step;
                lastAngle = raw;
                return true;
            }

            if (dragAxis == GizmoAxis.ScaleUniform)
            {
                Ratio = new Vector3(Math.Max(0.01f, 1f + (mx - startMouse.X - (my - startMouse.Y)) * 0.01f));
                return true;
            }

            if (!PlaneHit(mx, my, startPosition, planeNormal, out hit)) return false;
            // near the horizon of the plane one pixel is an enormous distance
            if ((hit - eye).Length > 60f * Math.Max(1f, (startHit - eye).Length)) return false;
            Vector3 delta = hit - startHit;

            if (Mode == GizmoMode.Scale)
            {
                float start = Vector3.Dot(startHit - startPosition, dragDirection);
                float minimum = size * 0.15f;
                if (Math.Abs(start) < minimum) start = start < 0f ? -minimum : minimum;
                float ratio = Math.Max(0.01f, 1f + Vector3.Dot(delta, dragDirection) / start);
                Vector3 r = Vector3.One;
                r[dragAxis - GizmoAxis.X] = ratio;
                Ratio = r;
                return true;
            }

            if (dragAxis <= GizmoAxis.Z) Translation = dragDirection * Vector3.Dot(delta, dragDirection);
            else if (dragAxis == GizmoAxis.Free) Translation = delta;
            else Translation = delta - planeNormal * Vector3.Dot(delta, planeNormal);
            return true;
        }

        public void EndDrag() { dragging = false; dragAxis = GizmoAxis.None; }

        // ---------------------------------------------------------------- drawing

        private Shader shader;
        private int vao, vbo, capacity;
        private readonly List<float> vertices = new List<float>();

        private void EnsureInitialized()
        {
            if (shader != null) return;
            shader = new Shader(@"#version 330 core
layout (location = 0) in vec2 aPosition;
layout (location = 1) in vec4 aColor;
out vec4 vColor;
void main() { vColor = aColor; gl_Position = vec4(aPosition, 0.0, 1.0); }",
                @"#version 330 core
in vec4 vColor;
out vec4 FragColor;
void main() { FragColor = vColor; }");
            vao = GL.GenVertexArray();
            vbo = GL.GenBuffer();
            GL.BindVertexArray(vao);
            GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
            GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 24, 0);
            GL.EnableVertexAttribArray(0);
            GL.VertexAttribPointer(1, 4, VertexAttribPointerType.Float, false, 24, 8);
            GL.EnableVertexAttribArray(1);
            GL.BindVertexArray(0);
            GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
        }

        /// <summary>Builds the triangles (x, y in -1..1, then r g b a). Separate from Render so it needs no GL context.</summary>
        public List<float> Build(GizmoAxis hover)
        {
            vertices.Clear();
            Vector2 center;
            if (!visible || !Project(Position, out center)) return vertices;
            GizmoAxis hot = dragging ? dragAxis : hover;

            if (Mode == GizmoMode.Rotate) BuildRings(center, hot);
            else BuildArrows(center, hot);
            return vertices;
        }

        private Vector4 ColorOf(int axis, GizmoAxis hot) { return hot == GizmoAxis.X + axis ? Hot : Colors[axis]; }

        private void BuildArrows(Vector2 center, GizmoAxis hot)
        {
            // while dragging only the used handle stays, with a long guide line
            if (dragging && dragAxis >= GizmoAxis.X && dragAxis <= GizmoAxis.Z)
            {
                Vector2 a, b;
                Vector4 guide = Colors[dragAxis - GizmoAxis.X];
                guide.W = 0.55f;
                if (GuideLine(Axes[dragAxis - GizmoAxis.X], out a, out b)) Line(a, b, 1.6f, guide);
            }

            if (Mode == GizmoMode.Move)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (dragging && dragAxis != GizmoAxis.PlaneYZ + i) continue;
                    Vector2[] quad = PlaneQuad(i);
                    if (quad == null) continue;
                    Vector4 color = hot == GizmoAxis.PlaneYZ + i ? Hot : Colors[i];
                    Vector4 fill = color;
                    fill.W = hot == GizmoAxis.PlaneYZ + i ? 0.6f : 0.38f;
                    Triangle(quad[0], quad[1], quad[2], fill);
                    Triangle(quad[0], quad[2], quad[3], fill);
                    for (int k = 0; k < 4; k++) Line(quad[k], quad[(k + 1) % 4], 1.5f, color);
                }
            }

            for (int i = 0; i < 3; i++)
            {
                if (dragging && dragAxis >= GizmoAxis.X && dragAxis <= GizmoAxis.Z && dragAxis != GizmoAxis.X + i) continue;
                Vector2 tip;
                float length = dragging && Mode == GizmoMode.Scale ? size * Math.Min(4f, Ratio[i]) : size;
                if (!HandleUsable(i) || !Project(Position + Handle(i) * length, out tip)) continue;
                Vector2 direction = (tip - center).Normalized();
                Vector4 color = ColorOf(i, hot);
                Line(center + direction * 9f, tip, 3.4f, color);
                if (Mode == GizmoMode.Move)
                {
                    Vector2 side = new Vector2(-direction.Y, direction.X) * 6.5f;
                    SmoothTriangle(tip + direction * 15f, tip + side, tip - side, color);
                }
                else Box(tip, direction, 5.5f, color);
            }

            bool centerHot = hot == GizmoAxis.Free || hot == GizmoAxis.ScaleUniform;
            Disc(center, 6f, centerHot ? Hot : White);
        }

        private void BuildRings(Vector2 center, GizmoAxis hot)
        {
            if (dragging)
            {
                Vector4 color = dragAxis == GizmoAxis.Screen ? White : Colors[dragAxis - GizmoAxis.X];
                Vector3 u, v;
                Basis(RotationAxis, out u, out v);
                Path(Arc(u, v, 0, Math.PI * 2, dragAxis == GizmoAxis.Screen ? ScreenRingRadius : RingRadius), 2.6f, color, true);
                if (!ringEdgeOn) BuildWedge(center);
                DrawAngle(center);
                return;
            }
            if (ScreenRing) Circle(center, ScreenPixels * ScreenRingRadius, 2f, hot == GizmoAxis.Screen ? Hot : White);
            for (int i = 0; i < 3; i++)
            {
                if (Enabled[i]) Path(Ring(i), hot == GizmoAxis.X + i ? 4f : 3f, ColorOf(i, hot), false);
            }
        }

        /// <summary>The filled slice from the angle where the drag began to the current one.</summary>
        private void BuildWedge(Vector2 center)
        {
            Vector3 u = startHit - startPosition;
            if (u.LengthSquared < 1e-10f) return;
            u.Normalize();
            Vector3 v = Vector3.Cross(RotationAxis, u);
            float radius = dragAxis == GizmoAxis.Screen ? ScreenRingRadius : RingRadius;
            double shown = Math.Max(-Math.PI * 2, Math.Min(Math.PI * 2, Angle));
            List<Vector2> arc = Arc(u, v, 0, shown, radius);
            Vector4 fill = Hot;
            fill.W = 0.38f;
            for (int i = 1; i < arc.Count; i++) Triangle(center, arc[i - 1], arc[i], fill);
            if (arc.Count > 1)
            {
                Line(center, arc[0], 2f, Hot);
                Line(center, arc[arc.Count - 1], 2f, Hot);
            }
        }

        private bool GuideLine(Vector3 direction, out Vector2 a, out Vector2 b)
        {
            // cut at the camera, a point behind it has no place on the screen
            Vector3 p0 = Position - direction * 3000f, p1 = Position + direction * 3000f;
            float d0 = Vector3.Dot(eye - p0, camBack), d1 = Vector3.Dot(eye - p1, camBack);
            const float near = 0.5f;
            if (d0 < near && d1 < near) { a = b = Vector2.Zero; return false; }
            if (d0 < near) p0 = p1 + (p0 - p1) * ((d1 - near) / (d1 - d0));
            else if (d1 < near) p1 = p0 + (p1 - p0) * ((d0 - near) / (d0 - d1));
            b = Vector2.Zero;
            return Project(p0, out a) && Project(p1, out b);
        }

        // --- 2D primitives, in pixels. The outer pixel fades out, so edges are smooth without multisampling.

        private void Vertex(Vector2 p, Vector4 c)
        {
            vertices.Add(p.X / width * 2f - 1f);
            vertices.Add(1f - p.Y / height * 2f);
            vertices.Add(c.X); vertices.Add(c.Y); vertices.Add(c.Z); vertices.Add(c.W);
        }

        private void Triangle(Vector2 a, Vector2 b, Vector2 c, Vector4 color) { Vertex(a, color); Vertex(b, color); Vertex(c, color); }

        private void Fade(Vector2 a, Vector2 b, Vector2 outward, Vector4 color)
        {
            Vector4 clear = color;
            clear.W = 0f;
            Vertex(a, color); Vertex(b, color); Vertex(b + outward, clear);
            Vertex(a, color); Vertex(b + outward, clear); Vertex(a + outward, clear);
        }

        private void Line(Vector2 a, Vector2 b, float thickness, Vector4 color)
        {
            Vector2 d = b - a;
            if (d.LengthSquared < 1e-6f) return;
            Vector2 n = new Vector2(-d.Y, d.X).Normalized();
            Vector2 half = n * (thickness * 0.5f);
            Triangle(a + half, b + half, b - half, color);
            Triangle(a + half, b - half, a - half, color);
            Fade(a + half, b + half, n, color);
            Fade(a - half, b - half, -n, color);
        }

        /// <summary>Joined lines: neighbours share their edge, so a transparent border does not overlap itself.</summary>
        private void Path(List<Vector2> points, float thickness, Vector4 color, bool closed)
        {
            int n = points.Count;
            if (n < 2) return;
            var normals = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 before = i > 0 ? points[i - 1] : closed ? points[n - 2] : points[0];
                Vector2 after = i < n - 1 ? points[i + 1] : closed ? points[1] : points[n - 1];
                Vector2 d = after - before;
                normals[i] = d.LengthSquared < 1e-8f ? (i > 0 ? normals[i - 1] : Vector2.UnitY) : new Vector2(-d.Y, d.X).Normalized();
            }
            Vector4 clear = color;
            clear.W = 0f;
            for (int i = 1; i < n; i++)
            {
                Vector2 h0 = normals[i - 1] * (thickness * 0.5f), h1 = normals[i] * (thickness * 0.5f);
                Vector2 a = points[i - 1], b = points[i];
                Triangle(a + h0, b + h1, b - h1, color);
                Triangle(a + h0, b - h1, a - h0, color);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector2 ia = a + h0 * s, ib = b + h1 * s, oa = ia + normals[i - 1] * s, ob = ib + normals[i] * s;
                    Vertex(ia, color); Vertex(ib, color); Vertex(ob, clear);
                    Vertex(ia, color); Vertex(ob, clear); Vertex(oa, clear);
                }
            }
        }

        private static List<Vector2> CirclePoints(Vector2 center, float radius, int segments)
        {
            var points = new List<Vector2>(segments + 1);
            for (int i = 0; i <= segments; i++)
            {
                double t = Math.PI * 2 * i / segments;
                points.Add(center + new Vector2((float)Math.Cos(t), (float)Math.Sin(t)) * radius);
            }
            return points;
        }

        private void Circle(Vector2 center, float radius, float thickness, Vector4 color) { Path(CirclePoints(center, radius, 72), thickness, color, true); }

        private void Disc(Vector2 center, float radius, Vector4 color)
        {
            List<Vector2> points = CirclePoints(center, radius, 20);
            for (int i = 1; i < points.Count; i++) Triangle(center, points[i - 1], points[i], color);
            Path(points, 0.5f, color, true);
        }

        private void SmoothTriangle(Vector2 a, Vector2 b, Vector2 c, Vector4 color)
        {
            Triangle(a, b, c, color);
            Vector2 middle = (a + b + c) / 3f;
            Vector2[] p = { a, b, c };
            for (int i = 0; i < 3; i++)
            {
                Vector2 q = p[(i + 1) % 3], d = q - p[i], n = new Vector2(-d.Y, d.X).Normalized();
                if (Vector2.Dot(n, p[i] - middle) < 0f) n = -n;
                Fade(p[i], q, n, color);
            }
        }

        private void Box(Vector2 center, Vector2 direction, float half, Vector4 color)
        {
            Line(center - direction * half, center + direction * half, half * 2f, color);
        }

        // --- the angle, written with seven segment digits (no text renderer in the 3D view)

        private static readonly byte[] Digits = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };

        private void DrawAngle(Vector2 center)
        {
            string text = MathHelper.RadiansToDegrees(Angle).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            Vector2 at = center + new Vector2(16f, 18f);
            Vector4 back = new Vector4(0f, 0f, 0f, 0.55f);
            float width = 6f;
            foreach (char c in text) width += c == '.' ? 5f : 12f;
            Line(new Vector2(at.X - 5f, at.Y + 7f), new Vector2(at.X + width + 5f, at.Y + 7f), 22f, back);
            foreach (char c in text)
            {
                if (c == '.') { Box(at + new Vector2(1f, 13.4f), Vector2.UnitX, 0.9f, White); at.X += 5f; continue; }
                int bits = c == '-' ? 0x40 : Digits[c - '0'];
                const float w = 7.5f, h = 7f;
                Vector2[,] segments =
                {
                    { new Vector2(0, 0), new Vector2(w, 0) }, { new Vector2(w, 0), new Vector2(w, h) }, { new Vector2(w, h), new Vector2(w, 2 * h) },
                    { new Vector2(0, 2 * h), new Vector2(w, 2 * h) }, { new Vector2(0, h), new Vector2(0, 2 * h) }, { new Vector2(0, 0), new Vector2(0, h) },
                    { new Vector2(0, h), new Vector2(w, h) }
                };
                for (int s = 0; s < 7; s++) if ((bits & (1 << s)) != 0) Line(at + segments[s, 0], at + segments[s, 1], 1.4f, White);
                at.X += 12f;
            }
            Circle(at + new Vector2(1.5f, 1.5f), 2f, 1f, White);
        }

        public void Render(GizmoAxis hover)
        {
            Build(hover);
            if (vertices.Count == 0) return;
            EnsureInitialized();
            float[] data = vertices.ToArray();
            try
            {
                GL.Disable(EnableCap.DepthTest);
                GL.Disable(EnableCap.CullFace);
                GL.Enable(EnableCap.Blend);
                GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
                GL.PolygonMode(MaterialFace.FrontAndBack, PolygonMode.Fill);
                shader.Use();
                GL.BindVertexArray(vao);
                GL.BindBuffer(BufferTarget.ArrayBuffer, vbo);
                if (data.Length > capacity)
                {
                    capacity = data.Length * 2;
                    GL.BufferData(BufferTarget.ArrayBuffer, capacity * sizeof(float), IntPtr.Zero, BufferUsageHint.StreamDraw);
                }
                GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero, data.Length * sizeof(float), data);
                GL.DrawArrays(PrimitiveType.Triangles, 0, data.Length / 6);
            }
            finally
            {
                GL.BindVertexArray(0);
                GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
                GL.Disable(EnableCap.Blend);
                GL.Enable(EnableCap.DepthTest);
            }
        }
    }
}

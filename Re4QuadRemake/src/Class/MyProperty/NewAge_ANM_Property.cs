using System;
using System.ComponentModel;
using System.Drawing.Design;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Enums;
using Re4QuadExtremeEditor.src.Class.Files;
using Re4QuadExtremeEditor.src.Class.ObjMethods;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter;
using Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    /// <summary>Property grid of one record of an ANM file (SMD animations by Player7z). Rows the current choices do not use are hidden.</summary>
    [DefaultProperty(nameof(ANM_AnimationID))]
    public class NewAge_ANM_Property : NewFormatPropertyBase
    {
        public override Type GetClassType() { return typeof(NewAge_ANM_Property); }
        protected override System.Collections.Generic.Dictionary<ushort, byte[]> Table { get { return DataBase.FileANM?.Lines; } }
        protected override GroupType Group { get { return GroupType.ANM; } }

        // the attachment the rows of the grid show; a record can have 32 + 128 of them
        private int aevEntry, itaEntry;

        public NewAge_ANM_Property(ushort InternalID, UpdateMethods updateMethods) : base()
        {
            Init(InternalID, updateMethods);
            ChangePropertyName(nameof(Line), Lang.GetAttributeText(aLang.NewAge_LineArrayDisplayName).Replace("<<Lenght>>", File_ANM_Group.RecordSize.ToString()));
            ApplyVisibility();
        }

        protected override void SetFloatType(bool IsHex) { }

        private ushort U16(int off) { byte[] r = Raw; return r == null ? (ushort)0 : File_ANM_Group.U16(r, off); }
        private void SetU16(int off, ushort v) { byte[] r = Raw; if (r != null) File_ANM_Group.Set16(r, off, v); }
        private void SetFlag(uint flag, bool on) { uint flags = U(File_ANM_Group.Flags); SetU(File_ANM_Group.Flags, on ? flags | flag : flags & ~flag); }

        // Blender (X, Y, Z) = game (100 X, 100 Z, -100 Y)
        private float GetStart(int axis)
        {
            if (!ANM_Blender) return F(File_ANM_Group.Closed + 4 * axis);
            float game = F(File_ANM_Group.Closed + 4 * (axis == 0 ? 0 : 3 - axis)) / 100f;
            return axis == 1 ? -game : game;
        }

        private void SetStart(int axis, float value)
        {
            if (!ANM_Blender) { SetF(File_ANM_Group.Closed + 4 * axis, value); return; }
            SetF(File_ANM_Group.Closed + 4 * (axis == 0 ? 0 : 3 - axis), value * (axis == 1 ? -100f : 100f));
        }

        /// <summary>New rows get the first index nothing else uses, removed ones are cleared: the game refuses leftovers.</summary>
        private void SetCount(bool ita, int countOffset, int listOffset, int count)
        {
            byte[] r = Raw;
            if (r == null) return;
            count = Math.Min(count, ita ? File_ANM_Group.MaxItaAttachments : File_ANM_Group.MaxAevAttachments);
            int old = U16(countOffset);
            for (int i = old; i < count; i++)
            {
                var used = Enumerable.Range(0, i).Select(k => (int)U16(listOffset + 4 * k)).ToList();
                SetU16(listOffset + 4 * i, (ushort)Enumerable.Range(0, 256).First(x => !used.Contains(x)));
                SetU16(listOffset + 4 * i + 2, 2); // TRANSFORM
            }
            for (int i = count; i < old; i++) { SetU(listOffset + 4 * i, 0); }
            SetU16(countOffset, (ushort)count);
            if (ita) itaEntry = Math.Max(0, count - 1); else aevEntry = Math.Max(0, count - 1);
        }

        private void Changed()
        {
            ApplyVisibility();
            updateMethods.UpdateTreeViewObjs();
            updateMethods.UpdatePropertyGrid();
            updateMethods.UpdateGL();
        }

        private void Show(bool show, params string[] names) { foreach (string name in names) ChangePropertyIsBrowsable(name, show); }

        private void ApplyVisibility()
        {
            aevEntry = Math.Max(0, Math.Min(aevEntry, U16(File_ANM_Group.AevCount) - 1));
            itaEntry = Math.Max(0, Math.Min(itaEntry, U16(File_ANM_Group.ItaCount) - 1));

            foreach (string axis in new[] { "X", "Y", "Z" })
            {
                Show(ANM_MotionType == 1, "ANM_SwingMove" + axis, "ANM_SwingRotate" + axis, "ANM_SwingPeriod" + axis, "ANM_SwingPhase" + axis);
                Show(ANM_ClosedPose, "ANM_Closed" + axis, "ANM_ClosedRotate" + axis);
            }
            Show(ANM_ClosedPose, nameof(ANM_Blender));
            Show(ANM_SpeedCurve == 0, nameof(ANM_Smooth));
            Show(ANM_SpeedCurve != 0, nameof(ANM_CurveStrength));
            Show(ANM_LoopMode != 0, nameof(ANM_LoopStart), nameof(ANM_LoopCount), nameof(ANM_LoopDelay));
            Show(U16(File_ANM_Group.AevCount) > 0, nameof(ANM_AevEntry), nameof(ANM_AevIndex), nameof(ANM_AevMode), nameof(ANM_AevPivot));
            Show(U16(File_ANM_Group.ItaCount) > 0, nameof(ANM_ItaEntry), nameof(ANM_ItaIndex), nameof(ANM_ItaMode));
        }

        [CustomCategory(aLang.NewAge_LineArrayCategory)]
        [CustomDisplayName(aLang.NewAge_LineArrayDisplayName)]
        [CustomDescription(aLang.ANM_Line_Description)]
        [TypeConverter(typeof(ByteArrayTypeConverter))]
        [Editor(typeof(NoneUITypeEditor), typeof(UITypeEditor))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(10, 0)]
        public byte[] Line
        {
            get => A(0, File_ANM_Group.RecordSize);
            set { SetA(0, File_ANM_Group.RecordSize, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_General)]
        [CustomDisplayName(aLang.ANM_Check_DisplayName)]
        [CustomDescription(aLang.ANM_Check_Description)]
        [DefaultValue(null)]
        [ReadOnly(true)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(100, 1)]
        public string ANM_Check
        {
            get => (DataBase.FileANM == null || Raw == null ? null : DataBase.FileANM.Check(InternalID)) ?? Lang.GetAttributeText(aLang.ANM_CheckOk);
        }

        [CustomCategory(aLang.ANM_Category_General)]
        [CustomDisplayName(aLang.ANM_AnimationID_DisplayName)]
        [CustomDescription(aLang.ANM_AnimationID_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(101, 1)]
        public ushort ANM_AnimationID
        {
            get => U16(File_ANM_Group.ID);
            set { if (Raw != null && DataBase.FileANM.Rename(InternalID, value)) { Changed(); } }
        }

        [CustomCategory(aLang.ANM_Category_General)]
        [CustomDisplayName(aLang.ANM_ModelWorkID_DisplayName)]
        [CustomDescription(aLang.ANM_ModelWorkID_Description)]
        [TypeConverter(typeof(AnmModelConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(102, 1)]
        public byte ANM_ModelWorkID
        {
            get => B(File_ANM_Group.Model);
            set { SetB(File_ANM_Group.Model, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_General)]
        [CustomDisplayName(aLang.ANM_Target_DisplayName)]
        [CustomDescription(aLang.ANM_Target_Description)]
        [TypeConverter(typeof(AnmTargetConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(103, 1)]
        public byte ANM_Target
        {
            get => B(File_ANM_Group.Target);
            set { SetB(File_ANM_Group.Target, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_General)]
        [CustomDisplayName(aLang.ANM_MotionType_DisplayName)]
        [CustomDescription(aLang.ANM_MotionType_Description)]
        [TypeConverter(typeof(AnmMotionConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(104, 1)]
        public byte ANM_MotionType
        {
            get => (byte)U(File_ANM_Group.MotionType);
            set { SetU(File_ANM_Group.MotionType, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_General)]
        [CustomDisplayName(aLang.ANM_Duration_DisplayName)]
        [CustomDescription(aLang.ANM_Duration_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(105, 1)]
        public float ANM_Duration
        {
            get => F(File_ANM_Group.Duration);
            set { SetF(File_ANM_Group.Duration, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_General)]
        [CustomDisplayName(aLang.ANM_Next_DisplayName)]
        [CustomDescription(aLang.ANM_Next_Description)]
        [TypeConverter(typeof(AnmIdConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(106, 1)]
        public ushort ANM_Next
        {
            get => (ushort)U(File_ANM_Group.Next);
            set { SetU(File_ANM_Group.Next, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_General)]
        [CustomDisplayName(aLang.ANM_Parallel_DisplayName)]
        [CustomDescription(aLang.ANM_Parallel_Description)]
        [TypeConverter(typeof(AnmIdConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(107, 1)]
        public ushort ANM_Parallel
        {
            get => (ushort)U(File_ANM_Group.Parallel);
            set { SetU(File_ANM_Group.Parallel, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_General)]
        [CustomDisplayName(aLang.ANM_Remember_DisplayName)]
        [CustomDescription(aLang.ANM_Remember_Description)]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(108, 1)]
        public bool ANM_Remember
        {
            get => U(File_ANM_Group.Remember) != 0;
            set { SetU(File_ANM_Group.Remember, value ? 1u : 0u); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Move)]
        [CustomDisplayName(aLang.ANM_MoveX_DisplayName)]
        [CustomDescription(aLang.ANM_MoveX_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(109, 2)]
        public float ANM_MoveX
        {
            get => F(File_ANM_Group.Move + 0);
            set { SetF(File_ANM_Group.Move + 0, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Move)]
        [CustomDisplayName(aLang.ANM_MoveY_DisplayName)]
        [CustomDescription(aLang.ANM_MoveY_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(110, 2)]
        public float ANM_MoveY
        {
            get => F(File_ANM_Group.Move + 4);
            set { SetF(File_ANM_Group.Move + 4, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Move)]
        [CustomDisplayName(aLang.ANM_MoveZ_DisplayName)]
        [CustomDescription(aLang.ANM_MoveZ_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(111, 2)]
        public float ANM_MoveZ
        {
            get => F(File_ANM_Group.Move + 8);
            set { SetF(File_ANM_Group.Move + 8, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Move)]
        [CustomDisplayName(aLang.ANM_RotateX_DisplayName)]
        [CustomDescription(aLang.ANM_RotateX_Description)]
        [TypeConverter(typeof(AnmAngleConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(112, 2)]
        public float ANM_RotateX
        {
            get => F(File_ANM_Group.Rotate + 0);
            set { SetF(File_ANM_Group.Rotate + 0, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Move)]
        [CustomDisplayName(aLang.ANM_RotateY_DisplayName)]
        [CustomDescription(aLang.ANM_RotateY_Description)]
        [TypeConverter(typeof(AnmAngleConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(113, 2)]
        public float ANM_RotateY
        {
            get => F(File_ANM_Group.Rotate + 4);
            set { SetF(File_ANM_Group.Rotate + 4, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Move)]
        [CustomDisplayName(aLang.ANM_RotateZ_DisplayName)]
        [CustomDescription(aLang.ANM_RotateZ_Description)]
        [TypeConverter(typeof(AnmAngleConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(114, 2)]
        public float ANM_RotateZ
        {
            get => F(File_ANM_Group.Rotate + 8);
            set { SetF(File_ANM_Group.Rotate + 8, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Move)]
        [CustomDisplayName(aLang.ANM_Smooth_DisplayName)]
        [CustomDescription(aLang.ANM_Smooth_Description)]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(115, 2)]
        public bool ANM_Smooth
        {
            get => (U(File_ANM_Group.Flags) & File_ANM_Group.FlagSmooth) != 0;
            set { SetFlag(File_ANM_Group.FlagSmooth, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Move)]
        [CustomDisplayName(aLang.ANM_SpeedCurve_DisplayName)]
        [CustomDescription(aLang.ANM_SpeedCurve_Description)]
        [TypeConverter(typeof(AnmCurveConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(116, 2)]
        public byte ANM_SpeedCurve
        {
            get => (byte)U(File_ANM_Group.SpeedCurve);
            set { SetU(File_ANM_Group.SpeedCurve, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Move)]
        [CustomDisplayName(aLang.ANM_CurveStrength_DisplayName)]
        [CustomDescription(aLang.ANM_CurveStrength_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(117, 2)]
        public float ANM_CurveStrength
        {
            get => F(File_ANM_Group.CurveStrength);
            set { SetF(File_ANM_Group.CurveStrength, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Swing)]
        [CustomDisplayName(aLang.ANM_SwingMoveX_DisplayName)]
        [CustomDescription(aLang.ANM_SwingMoveX_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(118, 3)]
        public float ANM_SwingMoveX
        {
            get => F(File_ANM_Group.SwingMove + 0);
            set { SetF(File_ANM_Group.SwingMove + 0, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Swing)]
        [CustomDisplayName(aLang.ANM_SwingMoveY_DisplayName)]
        [CustomDescription(aLang.ANM_SwingMoveY_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(119, 3)]
        public float ANM_SwingMoveY
        {
            get => F(File_ANM_Group.SwingMove + 4);
            set { SetF(File_ANM_Group.SwingMove + 4, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Swing)]
        [CustomDisplayName(aLang.ANM_SwingMoveZ_DisplayName)]
        [CustomDescription(aLang.ANM_SwingMoveZ_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(120, 3)]
        public float ANM_SwingMoveZ
        {
            get => F(File_ANM_Group.SwingMove + 8);
            set { SetF(File_ANM_Group.SwingMove + 8, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Swing)]
        [CustomDisplayName(aLang.ANM_SwingRotateX_DisplayName)]
        [CustomDescription(aLang.ANM_SwingRotateX_Description)]
        [TypeConverter(typeof(AnmAngleConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(121, 3)]
        public float ANM_SwingRotateX
        {
            get => F(File_ANM_Group.SwingRotate + 0);
            set { SetF(File_ANM_Group.SwingRotate + 0, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Swing)]
        [CustomDisplayName(aLang.ANM_SwingRotateY_DisplayName)]
        [CustomDescription(aLang.ANM_SwingRotateY_Description)]
        [TypeConverter(typeof(AnmAngleConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(122, 3)]
        public float ANM_SwingRotateY
        {
            get => F(File_ANM_Group.SwingRotate + 4);
            set { SetF(File_ANM_Group.SwingRotate + 4, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Swing)]
        [CustomDisplayName(aLang.ANM_SwingRotateZ_DisplayName)]
        [CustomDescription(aLang.ANM_SwingRotateZ_Description)]
        [TypeConverter(typeof(AnmAngleConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(123, 3)]
        public float ANM_SwingRotateZ
        {
            get => F(File_ANM_Group.SwingRotate + 8);
            set { SetF(File_ANM_Group.SwingRotate + 8, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Swing)]
        [CustomDisplayName(aLang.ANM_SwingPeriodX_DisplayName)]
        [CustomDescription(aLang.ANM_SwingPeriodX_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(124, 3)]
        public float ANM_SwingPeriodX
        {
            get => F(File_ANM_Group.SwingPeriod + 0);
            set { SetF(File_ANM_Group.SwingPeriod + 0, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Swing)]
        [CustomDisplayName(aLang.ANM_SwingPeriodY_DisplayName)]
        [CustomDescription(aLang.ANM_SwingPeriodY_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(125, 3)]
        public float ANM_SwingPeriodY
        {
            get => F(File_ANM_Group.SwingPeriod + 4);
            set { SetF(File_ANM_Group.SwingPeriod + 4, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Swing)]
        [CustomDisplayName(aLang.ANM_SwingPeriodZ_DisplayName)]
        [CustomDescription(aLang.ANM_SwingPeriodZ_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(126, 3)]
        public float ANM_SwingPeriodZ
        {
            get => F(File_ANM_Group.SwingPeriod + 8);
            set { SetF(File_ANM_Group.SwingPeriod + 8, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Swing)]
        [CustomDisplayName(aLang.ANM_SwingPhaseX_DisplayName)]
        [CustomDescription(aLang.ANM_SwingPhaseX_Description)]
        [TypeConverter(typeof(AnmAngleConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(127, 3)]
        public float ANM_SwingPhaseX
        {
            get => F(File_ANM_Group.SwingPhase + 0);
            set { SetF(File_ANM_Group.SwingPhase + 0, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Swing)]
        [CustomDisplayName(aLang.ANM_SwingPhaseY_DisplayName)]
        [CustomDescription(aLang.ANM_SwingPhaseY_Description)]
        [TypeConverter(typeof(AnmAngleConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(128, 3)]
        public float ANM_SwingPhaseY
        {
            get => F(File_ANM_Group.SwingPhase + 4);
            set { SetF(File_ANM_Group.SwingPhase + 4, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Swing)]
        [CustomDisplayName(aLang.ANM_SwingPhaseZ_DisplayName)]
        [CustomDescription(aLang.ANM_SwingPhaseZ_Description)]
        [TypeConverter(typeof(AnmAngleConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(129, 3)]
        public float ANM_SwingPhaseZ
        {
            get => F(File_ANM_Group.SwingPhase + 8);
            set { SetF(File_ANM_Group.SwingPhase + 8, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Closed)]
        [CustomDisplayName(aLang.ANM_ClosedPose_DisplayName)]
        [CustomDescription(aLang.ANM_ClosedPose_Description)]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(130, 4)]
        public bool ANM_ClosedPose
        {
            get => (U(File_ANM_Group.Flags) & File_ANM_Group.FlagClosedPose) != 0;
            set { SetFlag(File_ANM_Group.FlagClosedPose, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Closed)]
        [CustomDisplayName(aLang.ANM_Blender_DisplayName)]
        [CustomDescription(aLang.ANM_Blender_Description)]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(131, 4)]
        public bool ANM_Blender
        {
            get => U(File_ANM_Group.Blender) != 0;
            set { SetU(File_ANM_Group.Blender, value ? 1u : 0u); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Closed)]
        [CustomDisplayName(aLang.ANM_ClosedX_DisplayName)]
        [CustomDescription(aLang.ANM_ClosedX_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(132, 4)]
        public float ANM_ClosedX
        {
            get => GetStart(0);
            set { SetStart(0, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Closed)]
        [CustomDisplayName(aLang.ANM_ClosedY_DisplayName)]
        [CustomDescription(aLang.ANM_ClosedY_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(133, 4)]
        public float ANM_ClosedY
        {
            get => GetStart(1);
            set { SetStart(1, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Closed)]
        [CustomDisplayName(aLang.ANM_ClosedZ_DisplayName)]
        [CustomDescription(aLang.ANM_ClosedZ_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(134, 4)]
        public float ANM_ClosedZ
        {
            get => GetStart(2);
            set { SetStart(2, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Closed)]
        [CustomDisplayName(aLang.ANM_ClosedRotateX_DisplayName)]
        [CustomDescription(aLang.ANM_ClosedRotateX_Description)]
        [TypeConverter(typeof(AnmAngleConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(135, 4)]
        public float ANM_ClosedRotateX
        {
            get => F(File_ANM_Group.ClosedRotate + 0);
            set { SetF(File_ANM_Group.ClosedRotate + 0, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Closed)]
        [CustomDisplayName(aLang.ANM_ClosedRotateY_DisplayName)]
        [CustomDescription(aLang.ANM_ClosedRotateY_Description)]
        [TypeConverter(typeof(AnmAngleConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(136, 4)]
        public float ANM_ClosedRotateY
        {
            get => F(File_ANM_Group.ClosedRotate + 4);
            set { SetF(File_ANM_Group.ClosedRotate + 4, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Closed)]
        [CustomDisplayName(aLang.ANM_ClosedRotateZ_DisplayName)]
        [CustomDescription(aLang.ANM_ClosedRotateZ_Description)]
        [TypeConverter(typeof(AnmAngleConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(137, 4)]
        public float ANM_ClosedRotateZ
        {
            get => F(File_ANM_Group.ClosedRotate + 8);
            set { SetF(File_ANM_Group.ClosedRotate + 8, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Loop)]
        [CustomDisplayName(aLang.ANM_LoopMode_DisplayName)]
        [CustomDescription(aLang.ANM_LoopMode_Description)]
        [TypeConverter(typeof(AnmLoopConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(138, 5)]
        public byte ANM_LoopMode
        {
            get => (byte)U(File_ANM_Group.LoopMode);
            set { SetU(File_ANM_Group.LoopMode, value); if (value == 0) { SetU(File_ANM_Group.LoopCount, 0); SetU(File_ANM_Group.LoopStart, 0); SetF(File_ANM_Group.LoopDelay, 0f); } Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Loop)]
        [CustomDisplayName(aLang.ANM_LoopStart_DisplayName)]
        [CustomDescription(aLang.ANM_LoopStart_Description)]
        [TypeConverter(typeof(AnmIdConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(139, 5)]
        public ushort ANM_LoopStart
        {
            get => (ushort)U(File_ANM_Group.LoopStart);
            set { SetU(File_ANM_Group.LoopStart, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Loop)]
        [CustomDisplayName(aLang.ANM_LoopCount_DisplayName)]
        [CustomDescription(aLang.ANM_LoopCount_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(140, 5)]
        public ushort ANM_LoopCount
        {
            get => (ushort)U(File_ANM_Group.LoopCount);
            set { SetU(File_ANM_Group.LoopCount, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Loop)]
        [CustomDisplayName(aLang.ANM_LoopDelay_DisplayName)]
        [CustomDescription(aLang.ANM_LoopDelay_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(141, 5)]
        public float ANM_LoopDelay
        {
            get => F(File_ANM_Group.LoopDelay);
            set { SetF(File_ANM_Group.LoopDelay, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Ramp)]
        [CustomDisplayName(aLang.ANM_RampStrength_DisplayName)]
        [CustomDescription(aLang.ANM_RampStrength_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(142, 6)]
        public float ANM_RampStrength
        {
            get => F(File_ANM_Group.RampStrength);
            set { SetF(File_ANM_Group.RampStrength, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Ramp)]
        [CustomDisplayName(aLang.ANM_StartCurve_DisplayName)]
        [CustomDescription(aLang.ANM_StartCurve_Description)]
        [TypeConverter(typeof(AnmCurveConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(143, 6)]
        public byte ANM_StartCurve
        {
            get => (byte)U(File_ANM_Group.StartCurve);
            set { SetU(File_ANM_Group.StartCurve, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Ramp)]
        [CustomDisplayName(aLang.ANM_StartTicks_DisplayName)]
        [CustomDescription(aLang.ANM_StartTicks_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(144, 6)]
        public float ANM_StartTicks
        {
            get => F(File_ANM_Group.StartTicks);
            set { SetF(File_ANM_Group.StartTicks, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Ramp)]
        [CustomDisplayName(aLang.ANM_PauseCurve_DisplayName)]
        [CustomDescription(aLang.ANM_PauseCurve_Description)]
        [TypeConverter(typeof(AnmCurveConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(145, 6)]
        public byte ANM_PauseCurve
        {
            get => (byte)U(File_ANM_Group.PauseCurve);
            set { SetU(File_ANM_Group.PauseCurve, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Ramp)]
        [CustomDisplayName(aLang.ANM_PauseTicks_DisplayName)]
        [CustomDescription(aLang.ANM_PauseTicks_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(146, 6)]
        public float ANM_PauseTicks
        {
            get => F(File_ANM_Group.PauseTicks);
            set { SetF(File_ANM_Group.PauseTicks, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Ramp)]
        [CustomDisplayName(aLang.ANM_ResumeCurve_DisplayName)]
        [CustomDescription(aLang.ANM_ResumeCurve_Description)]
        [TypeConverter(typeof(AnmCurveConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(147, 6)]
        public byte ANM_ResumeCurve
        {
            get => (byte)U(File_ANM_Group.ResumeCurve);
            set { SetU(File_ANM_Group.ResumeCurve, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Ramp)]
        [CustomDisplayName(aLang.ANM_ResumeTicks_DisplayName)]
        [CustomDescription(aLang.ANM_ResumeTicks_Description)]
        [TypeConverter(typeof(FloatNumberTypeConverter))]
        [FloatNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(148, 6)]
        public float ANM_ResumeTicks
        {
            get => F(File_ANM_Group.ResumeTicks);
            set { SetF(File_ANM_Group.ResumeTicks, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Att)]
        [CustomDisplayName(aLang.ANM_AevCount_DisplayName)]
        [CustomDescription(aLang.ANM_AevCount_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(149, 7)]
        public byte ANM_AevCount
        {
            get => (byte)U16(File_ANM_Group.AevCount);
            set { SetCount(false, File_ANM_Group.AevCount, File_ANM_Group.AevList, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Att)]
        [CustomDisplayName(aLang.ANM_AevEntry_DisplayName)]
        [CustomDescription(aLang.ANM_AevEntry_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(150, 7)]
        public byte ANM_AevEntry
        {
            get => (byte)(aevEntry + 1);
            set { aevEntry = Math.Max(0, Math.Min(U16(File_ANM_Group.AevCount) - 1, value - 1)); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Att)]
        [CustomDisplayName(aLang.ANM_AevIndex_DisplayName)]
        [CustomDescription(aLang.ANM_AevIndex_Description)]
        [TypeConverter(typeof(AnmAevIndexGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(151, 7)]
        public byte ANM_AevIndex
        {
            get => (byte)U16(File_ANM_Group.AevList + 4 * aevEntry);
            set { SetU16(File_ANM_Group.AevList + 4 * aevEntry, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Att)]
        [CustomDisplayName(aLang.ANM_AevMode_DisplayName)]
        [CustomDescription(aLang.ANM_AevMode_Description)]
        [TypeConverter(typeof(AnmModeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(152, 7)]
        public byte ANM_AevMode
        {
            get => (byte)Math.Max(0, (U16(File_ANM_Group.AevList + 4 * aevEntry + 2) & 255) - 1);
            set { SetB(File_ANM_Group.AevList + 4 * aevEntry + 2, (byte)(Math.Min((int)value, 1) + 1)); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Att)]
        [CustomDisplayName(aLang.ANM_AevPivot_DisplayName)]
        [CustomDescription(aLang.ANM_AevPivot_Description)]
        [TypeConverter(typeof(AnmPivotConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(153, 7)]
        public byte ANM_AevPivot
        {
            get => B(File_ANM_Group.AevList + 4 * aevEntry + 3);
            set { SetB(File_ANM_Group.AevList + 4 * aevEntry + 3, Math.Min(value, (byte)1)); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Att)]
        [CustomDisplayName(aLang.ANM_ItaCount_DisplayName)]
        [CustomDescription(aLang.ANM_ItaCount_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [AllowInMultiSelect()]
        [DynamicTypeDescriptor.Id(154, 7)]
        public byte ANM_ItaCount
        {
            get => (byte)U16(File_ANM_Group.ItaCount);
            set { SetCount(true, File_ANM_Group.ItaCount, File_ANM_Group.ItaList, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Att)]
        [CustomDisplayName(aLang.ANM_ItaEntry_DisplayName)]
        [CustomDescription(aLang.ANM_ItaEntry_Description)]
        [TypeConverter(typeof(DecNumberTypeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(155, 7)]
        public byte ANM_ItaEntry
        {
            get => (byte)(itaEntry + 1);
            set { itaEntry = Math.Max(0, Math.Min(U16(File_ANM_Group.ItaCount) - 1, value - 1)); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Att)]
        [CustomDisplayName(aLang.ANM_ItaIndex_DisplayName)]
        [CustomDescription(aLang.ANM_ItaIndex_Description)]
        [TypeConverter(typeof(AnmItaIndexGridComboBox))]
        [HexNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(156, 7)]
        public byte ANM_ItaIndex
        {
            get => (byte)U16(File_ANM_Group.ItaList + 4 * itaEntry);
            set { SetU16(File_ANM_Group.ItaList + 4 * itaEntry, value); Changed(); }
        }

        [CustomCategory(aLang.ANM_Category_Att)]
        [CustomDisplayName(aLang.ANM_ItaMode_DisplayName)]
        [CustomDescription(aLang.ANM_ItaMode_Description)]
        [TypeConverter(typeof(AnmModeConverter))]
        [DecNumber()]
        [DefaultValue(null)]
        [ReadOnly(false)]
        [Browsable(true)]
        [DynamicTypeDescriptor.Id(157, 7)]
        public byte ANM_ItaMode
        {
            get => (byte)Math.Max(0, (U16(File_ANM_Group.ItaList + 4 * itaEntry + 2) & 255) - 1);
            set { SetB(File_ANM_Group.ItaList + 4 * itaEntry + 2, (byte)(Math.Min((int)value, 1) + 1)); Changed(); }
        }
    }
}

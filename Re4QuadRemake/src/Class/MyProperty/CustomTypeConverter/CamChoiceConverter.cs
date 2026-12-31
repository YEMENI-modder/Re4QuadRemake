using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Re4QuadExtremeEditor.src.Class.Files;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomTypeConverter
{
    /// <summary>
    /// The cameras of the open CAM file, for the lists of the properties that name one (list and text by Player7z).
    /// The game always looks for the CAM ID (CameraControl::CutCall), never for the place in the file, and takes the first one with it.
    /// </summary>
    internal static class CamChoices
    {
        public static IEnumerable<(ushort Id, string Caption)> Playable()
        {
            File_CAM_Group file = DataBase.FileCAM;
            if (file == null) yield break;
            var used = new HashSet<byte>();
            foreach (var zone in file.Zones.OrderBy(z => z.Key))
            {
                CamCameraRecord camera;
                if (zone.Value.CameraIndex < 0 || !file.Cameras.TryGetValue((ushort)zone.Value.CameraIndex, out camera)
                    || camera.Positions.Count == 0 || !used.Add(camera.CamId)) continue;
                yield return (camera.CamId, Lang.T("CAM ID {0:X2} · Type {1}", camera.CamId, camera.CamType));
            }
        }

        /// <summary>For the Player7z fields: the raw bytes in front.</summary>
        public static string[] Raw()
        {
            return new[] { "FFFF - Disabled" }.Concat(Playable().Where(c => c.Id < 0xFF).Select(c => c.Id.ToString("X2") + "00 - " + c.Caption)).ToArray();
        }
    }

    /// <summary>A CAM ID (byte or ushort, hex, FF = none) as a list of the cameras in the open CAM; other numbers can be typed.</summary>
    public class CamIdConverter : HexNumberTypeConverter
    {
        /// <summary>The number is the CAM ID plus this.</summary>
        protected virtual int Plus { get { return 0; } }

        public override bool GetStandardValuesSupported(ITypeDescriptorContext context) { return true; }
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext context) { return false; }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context)
        {
            bool small = context == null || context.PropertyDescriptor == null || context.PropertyDescriptor.PropertyType == typeof(byte);
            int other = 0; // the second byte of the message camera is its sound, it stays
            if (!small)
                try { object now = context.PropertyDescriptor.GetValue(context.Instance); if (now is ushort) other = (ushort)now & 0xFF00; }
                catch (Exception) { }
            var values = new List<object>();
            foreach (int number in new[] { Plus == 0 ? 0xFF : 0 }.Concat(CamChoices.Playable().Select(c => c.Id + Plus).Where(n => n < 0xFF)))
                values.Add(small ? (object)(byte)number : (ushort)(other | number));
            return new StandardValuesCollection(values);
        }

        public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
        {
            object number = base.ConvertTo(context, culture, value, destinationType);
            if (destinationType != typeof(string) || !(value is byte || value is ushort)) return number;
            int camera = Convert.ToInt32(value) & 0xFF;
            string label = camera == 0xFF || (Plus != 0 && camera == 0) ? Lang.T("Disabled") : CamChoices.Playable().FirstOrDefault(c => c.Id + Plus == camera).Caption;
            return label == null ? number : number + " - " + label;
        }

        public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
        {
            return base.ConvertFrom(context, culture, AnmChoice.Head(value));
        }
    }

    /// <summary>The same for events of the original game: CAM ID plus 1, 0 = none.</summary>
    public class CamEventConverter : CamIdConverter
    {
        protected override int Plus { get { return 1; } }
    }
}

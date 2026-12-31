using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute
{
    /// <summary>
    /// A category name that follows the language. CategoryAttribute asks for its text once and keeps it,
    /// so ForgetTexts makes every category that exists ask again.
    /// </summary>
    public abstract class LangCategoryAttribute : CategoryAttribute
    {
        private static readonly List<WeakReference> all = new List<WeakReference>();
        private static readonly System.Reflection.FieldInfo asked = typeof(CategoryAttribute)
            .GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).FirstOrDefault(f => f.FieldType == typeof(bool));
        private static int nextCleanUp = 4096;

        protected LangCategoryAttribute(string key) : base(key)
        {
            lock (all)
            {
                if (all.Count >= nextCleanUp)
                {
                    all.RemoveAll(r => !r.IsAlive);
                    nextCleanUp = Math.Max(4096, all.Count * 2);
                }
                all.Add(new WeakReference(this));
            }
        }

        protected abstract string CurrentText { get; }

        protected override string GetLocalizedString(string value) { return CurrentText; }

        public static void ForgetTexts()
        {
            if (asked == null) return;
            lock (all)
            {
                foreach (WeakReference r in all)
                {
                    object category = r.Target;
                    if (category != null) asked.SetValue(category, false);
                }
            }
        }
    }

    public class CustomCategoryAttribute : LangCategoryAttribute
    {
        private readonly aLang id;
        public CustomCategoryAttribute(aLang AttributeTextId) : base(AttributeTextId.ToString()) { id = AttributeTextId; }
        protected override string CurrentText { get { return Lang.GetAttributeText(id).PadRight(1000); } }
    }
}

using System;
using System.ComponentModel;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomUITypeEditor
{
    /// <summary>
    /// Minimal ITypeDescriptorContext used to invoke a UITypeEditor's EditValue manually
    /// (from a real Button, not the PropertyGrid's own value-cell button) — needed because
    /// Mono/Wine's PropertyGridView (used under Winlator) does not reliably draw the
    /// built-in "..."/dropdown button for custom editors, regardless of GetPaintValueSupported
    /// / PaintValue overrides. Editors in this project only read context.Instance and
    /// context.PropertyDescriptor, so that's all this stub needs to provide.
    /// </summary>
    public class SimpleTypeDescriptorContext : ITypeDescriptorContext
    {
        public object Instance { get; }
        public PropertyDescriptor PropertyDescriptor { get; }

        public SimpleTypeDescriptorContext(object instance, PropertyDescriptor propertyDescriptor)
        {
            Instance = instance;
            PropertyDescriptor = propertyDescriptor;
        }

        public IContainer Container => null;

        public object GetService(Type serviceType) => null;

        public void OnComponentChanged() { }

        public bool OnComponentChanging() => true;
    }
}

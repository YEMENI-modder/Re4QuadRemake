using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute
{
    /// <summary>No longer read: the multi select editor offers every editable property (see MultiSelectGroup.ReadFields).</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.ReturnValue)]
    class AllowInMultiSelectAttribute : Attribute
    {
    }
}

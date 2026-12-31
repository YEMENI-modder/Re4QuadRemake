using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel;
using Re4QuadExtremeEditor.src.Class.Enums;

namespace Re4QuadExtremeEditor.src.Class.MyProperty.CustomAttribute
{
    public class CustomDescriptionAttribute : DescriptionAttribute
    {
        private readonly aLang id;
        public CustomDescriptionAttribute(aLang AttributeTextId) { id = AttributeTextId; }
        // read every time: the language can change while the program runs
        public override string Description { get { return Lang.GetAttributeText(id); } }
    }

}

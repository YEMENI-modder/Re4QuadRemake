using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Reflection;
using System.Globalization;

namespace Re4QuadExtremeEditor.src.Class.MyProperty
{
    public class NoneProperty : GenericProperty
    {
        [TextCategory("Info")]
        [DescriptionAttribute("")]
        [DisplayNameAttribute("Re4 Quad Extreme Editor [Remake]")]
        [DefaultValueAttribute(null)]
        [ReadOnlyAttribute(true)]
        [BrowsableAttribute(true)]
        public string Version { get => Lang.T("Version:") + " 2.0.0.0"; }

        [TextCategory("Info")]
        [DescriptionAttribute("")]
        [DisplayNameAttribute("OpenGL")]
        [DefaultValueAttribute(null)]
        [ReadOnlyAttribute(true)]
        [BrowsableAttribute(true)]
        public string OpenGLVersion { get => Lang.T("Version:") + " " + Globals.OpenGLVersion; }


        [TextCategory("Info")]
        [DescriptionAttribute("")]
        [SldName("OpenGL Mode")]
        [DefaultValueAttribute(null)]
        [ReadOnlyAttribute(true)]
        [BrowsableAttribute(true)]
        public string GL_Mode { get 
            {
                if (Globals.UseOldGL)
                {
                    return Lang.T("Using Old OpenGL");
                }
                else 
                {
                    return Lang.T("Using Modern OpenGL");
                }
            
            }}


        //JADERLINK

        [CategoryAttribute("JADERLINK")]
        [DescriptionAttribute("")]
        [SldName("Tool created by:")]
        [DefaultValueAttribute(null)]
        [ReadOnlyAttribute(true)]
        [BrowsableAttribute(true)]
        public string JADERLINK { get => "JADERLINK"; }

        [CategoryAttribute("JADERLINK")]
        [DescriptionAttribute("")]
        [DisplayNameAttribute("Youtube:")]
        [DefaultValueAttribute(null)]
        [ReadOnlyAttribute(true)]
        [BrowsableAttribute(true)]
        public string Youtube { get => "https://www.youtube.com/@JADERLINK"; }

        [CategoryAttribute("JADERLINK")]
        [DescriptionAttribute("")]
        [DisplayNameAttribute("GitHub:")]
        [DefaultValueAttribute(null)]
        [ReadOnlyAttribute(true)]
        [BrowsableAttribute(true)]
        public string GitHub { get => "https://github.com/JADERLINK"; }

        [CategoryAttribute("JADERLINK")]
        [DescriptionAttribute("")]
        [DisplayNameAttribute("Blog:")]
        [DefaultValueAttribute(null)]
        [ReadOnlyAttribute(true)]
        [BrowsableAttribute(true)]
        public string Blog { get => "https://jaderlink.blogspot.com/"; }

        [CategoryAttribute("JADERLINK")]
        [DescriptionAttribute("")]
        [DisplayNameAttribute("Donate:")]
        [DefaultValueAttribute(null)]
        [ReadOnlyAttribute(true)]
        [BrowsableAttribute(true)]
        public string Donate { get => "https://jaderlink.github.io/Donate/"; }

    }
}

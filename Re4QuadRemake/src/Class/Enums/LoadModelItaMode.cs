using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Re4QuadExtremeEditor.src.Class.Enums
{
    /// <summary>
    /// Fonte usada para carregar os modelos 3D dos itens (ITA), configurável em
    /// Options -> Load models -> Load ITA Models.
    /// </summary>
    public enum LoadModelItaMode
    {
        // comportamento padrão/atual: carrega via Xfile (PMD), igual sempre foi.
        Xfile = 0,
        // carrega via itmXXX.BIN/itmXXX.TPL de [GAME]\BIO4\Data\0000.ITM, igual ao jogo real.
        ITM_Data = 1,
        // same models, but from [GAME]\FILES\STAGE\MAIN\0000.ITM (the layout of Raz0r's FILES mod).
        ITM_Files = 2,
        // [GAME]\BIO4\SideLoad\Room\Global\0000.ITM (Player7z DLL side load).
        ITM_SideLoad = 3,
    }

    /// <summary>
    /// Source used to load the 3D models of the ETS objects (EtcModel), configurable in
    /// Options -> Load models -> Load ETS Models.
    /// </summary>
    public enum LoadModelEtsMode
    {
        // default: Xfile models, as always.
        Xfile = 0,
        // ETxx00.BIN/ETxx00.TPL from [GAME]\BIO4\Data\0000.ETM, like the real game.
        ETM_Data = 1,
        // same models, but from [GAME]\FILES\STAGE\MAIN\0000.ETM (the layout of Raz0r's FILES mod).
        ETM_Files = 2,
        // [GAME]\BIO4\SideLoad\Room\Global\0000.ETM (Player7z DLL side load).
        ETM_SideLoad = 3,
    }
}

using System;
using System.Collections.Generic;
using System.Text;

namespace EFF_SPLIT
{
    /// <summary>
    /// Raw bytes of a file extracted from an EFF (a .TPL, a .BIN...).
    /// Used by UhdExtract.ExtractTable05_TPL / ExtractTable10_MODEL.
    /// </summary>
    public class FileContent
    {
        public byte[] Arr;
    }

    /// <summary>
    /// One entry of EFF Table 10 ("Effect Models"): a model (BIN) plus its own TPL.
    /// </summary>
    public class ModelFileContent
    {
        public FileContent BIN;
        public FileContent TPL;
    }
}

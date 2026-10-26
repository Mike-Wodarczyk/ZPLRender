using System;
using System.Collections.Generic;
using System.Text;

namespace ZPLRender
{
    internal class TrueTypeFontFile
    {
        public int FontSize { get; set; }
        public byte[] Bytes { get; set; } = [];
    }
}

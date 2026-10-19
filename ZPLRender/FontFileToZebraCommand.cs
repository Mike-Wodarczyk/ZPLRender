using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace ZPLRender
{
    public class FontFileToZebraCommand
    {

        public static string LoadFontFileCommand(string zebraFileName, Stream s)
        {
            MemoryStream ms = new();
            s.CopyTo(ms);
            byte[] contents = ms.GetBuffer();
            StringBuilder sb = new();
            for (int index = 0; index < contents.Length; index++)
            {
                int b = contents[index];
                foreach (int nibble in new List<int> { b >> 4, b & 0xF })
                {
                    sb.Append(Nibble2HexChar(nibble));
                }
            }               

            string cmd = "~DUE:" + zebraFileName + "," + contents.Length + "," + sb.ToString();
            return cmd;          
        }

        private static String Nibble2HexChar(int nibble)
        {
            switch (nibble)
            {
                case 0: return "0";
                case 1: return "1";
                case 2: return "2";
                case 3: return "3";
                case 4: return "4";
                case 5: return "5";
                case 6: return "6";
                case 7: return "7";
                case 8: return "8";
                case 9: return "9";
                case 10: return "A";
                case 11: return "B";
                case 12: return "C";
                case 13: return "D";
                case 14: return "E";
                case 15: return "F";
            }
            throw new InvalidDataException(String.Format("Nibble {0} not between 0 and 15", nibble));
        }

    }
}

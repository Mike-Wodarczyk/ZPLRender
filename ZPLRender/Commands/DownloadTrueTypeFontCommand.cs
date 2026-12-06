using MonochromeBitmap;
using System;
using System.Collections.Generic;
using System.Runtime.Intrinsics.Arm;
using System.Text;

namespace ZPLRender.Commands
{
    internal class DownloadTrueTypeFontCommand : ZPLCommandBase
    {
        public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
        {
            string[] tokens = command.Split(settings.CurrentDelimiter);
            if (tokens.Length < 3)
            {
                settings.RecipeErrors.Add($"Invalid ~DU command: {command}");
                return;
            }
            string fontName = tokens[0].Substring(3); // Remove "~DU" prefix

            // tokens[1] is the orientation which can only by N for normal

            int fontSize = 1;
            
            if (!int.TryParse(tokens[1], out fontSize))
            {
                settings.RecipeErrors.Add($"Invalid fontSize in ~DU command: {command}");
                return;
            }

            // The remaining tokens are the graphic data
            // Store the graphic data in settings
            if (settings.Fonts.ContainsKey(fontName))
            {
                settings.TrueTypeFonts.Remove(fontName);
            }

            if (fontName.StartsWith("E:") || fontName.StartsWith("R:"))
            {
                fontName = fontName.Substring(2);
            }

            settings.TrueTypeFonts[fontName] = new TrueTypeFontFile()
            {
                FontSize = fontSize,
                Bytes = ReadBytes(fontSize,tokens[2])
            };                          
        }

        private byte[] ReadBytes(int len, string v)
        {
            List<byte> bytes = new();
            for (int i = 0; i < len; i++)
            {
                char c1 = v[i * 2];
                char c2 = v[i * 2 + 1];
                bytes.Add((byte)((Nibble(c1) << 4) + Nibble(c2)));
            }
            return bytes.ToArray();
        }

        private byte Nibble(char c)
        {
            return c switch
            {
                '0' => 0,
                '1' => 1,
                '2' => 2,
                '3' => 3,
                '4' => 4,
                '5' => 5,
                '6' => 6,
                '7' => 7,
                '8' => 8,
                '9' => 9,
                'A' => 10,
                'B' => 11,
                'C' => 12,
                'D' => 13,
                'E' => 14,
                'F' => 15,
                _ => 0
            };
        }

        public override bool IsMatch(string command, GlobalSettings settings)
        {
            return command.StartsWith(settings.CurrentCommandPrefix + "DU");
        }
    }
}

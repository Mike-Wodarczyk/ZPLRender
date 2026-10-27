using MonochromeBitmap;
using System;
using System.Collections.Generic;
using System.Text;

namespace ZPLRender.Commands
{
    internal class DownloadBitmapFontCommand : ZPLCommandBase
    {
        public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
        {
            string[] tokens = command.Split(settings.CurrentDelimiter);
            if (tokens.Length < 4)
            {
                settings.RecipeErrors.Add($"Invalid ~DB command: {command}");
                return;
            }
            string fontName = tokens[0].Substring(3); // Remove "^DB" prefix

            // tokens[1] is the orientation which can only by N for normal

            int maxHeight = 1;
            int maxWidth = 1;
            int baseline = 1;
            int space = 1;
            int nChar = 1;

            if (!int.TryParse(tokens[2], out maxHeight))
            {
                settings.RecipeErrors.Add($"Invalid maxHeight in ~DB command: {command}");
                return;
            }
            if (!int.TryParse(tokens[3], out maxWidth))
            {
                settings.RecipeErrors.Add($"Invalid maxWidth in ~DB command: {command}");
                return;
            }
            if (!int.TryParse(tokens[4], out baseline))
            {
                settings.RecipeErrors.Add($"Invalid baseline in ~DB command: {command}");
                return;
            }
            if (!int.TryParse(tokens[5], out space))
            {
                settings.RecipeErrors.Add($"Invalid space in ~DB command: {command}");
                return;
            }
            if (!int.TryParse(tokens[6], out nChar))
            {
                settings.RecipeErrors.Add($"Invalid nChar in ~DB command: {command}");
                return;
            }

            // tokens[7] is the copywright holder


                // The remaining tokens are the graphic data
                // Store the graphic data in settings
                if (settings.Fonts.ContainsKey(fontName))
                {
                    settings.Fonts.Remove(fontName);
                }
            settings.Fonts[fontName] = new LocalFont()
            {
                Width = maxWidth,
                Height = maxHeight,
                Baseline = baseline,
                Space = space,
                Chars = ParseChars(nChar, tokens[7])
            };                            
        }

        private Dictionary<string, LocalFont.CharacterData> ParseChars(int nChar, string charData)
        {
            int index = 0;
            Dictionary<string, LocalFont.CharacterData> chars = new Dictionary<string, LocalFont.CharacterData>();

            string[] charSegments = charData.Split('#');

            //# leads each character, so the [0] is empty.

            for(int i = 1; i < charSegments.Length; i++)
            {
                string[] charParts = charSegments[i].Split('.');

                string character = "";
                if (int.TryParse(charParts[0], out int charAscii))
                {
                    character = ((char)charAscii).ToString();
                }
                else
                {                    
                    continue;
                }
                int width = 0;
                if (int.TryParse(charParts[1], out int charWidth))
                {
                    width = charWidth;
                }
                else
                {
                    continue;
                }

                int height = 0;
                if (int.TryParse(charParts[2], out int charHeight))
                {
                    height = charHeight;
                }
                else
                {
                    continue;
                }

                int baseline = 0;
                if (int.TryParse(charParts[3], out int charBaseline))
                {
                    baseline = charBaseline;
                }
                else
                {
                    continue;
                }

                int space = 0;
                if (int.TryParse(charParts[4], out int charSpace))
                {
                    space = charSpace;
                }
                else
                {
                    continue;
                }

                int bitmapLength = width * height;

                int[] bitmap = new int[bitmapLength];
                for (int j = 0; j < bitmapLength; j++)
                {
                    string hex = charParts[5].Substring(j * 2, 2);
                    int val = Convert.FromHexString(hex)[0];
                    bitmap[j] = val;
                }
                chars[character] = new LocalFont.CharacterData()
                {
                    Width = width,
                    Height = height,
                    Baseline = baseline,
                    Space = space,
                    Bitmap = bitmap
                };
            }
            return chars;
        }

        public override bool IsMatch(string command, GlobalSettings settings)
        {
            return command.StartsWith(settings.CurrentControlPrefix + "DB");
        }
    }
}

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
                settings.RecipeErrors.Add($"Invalid ^DB command: {command}");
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
                settings.RecipeErrors.Add($"Invalid maxHeight in ^DB command: {command}");
                return;
            }
            if (!int.TryParse(tokens[3], out maxWidth))
            {
                settings.RecipeErrors.Add($"Invalid maxWidth in ^DB command: {command}");
                return;
            }
            if (!int.TryParse(tokens[4], out baseline))
            {
                settings.RecipeErrors.Add($"Invalid baseline in ^DB command: {command}");
                return;
            }
            if (!int.TryParse(tokens[5], out space))
            {
                settings.RecipeErrors.Add($"Invalid space in ^DB command: {command}");
                return;
            }
            if (!int.TryParse(tokens[6], out nChar))
            {
                settings.RecipeErrors.Add($"Invalid nChar in ^DB command: {command}");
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
                    Chars = new Dictionary<string, int[]>()
                }                            
        }

        public override bool IsMatch(string command, GlobalSettings settings)
        {
            return command.StartsWith(settings.CurrentCommandPrefix + "DB");
        }
    }
}

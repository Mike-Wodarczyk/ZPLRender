using MonochromeBitmap;
using System;
using System.Collections.Generic;
using System.Text;

namespace ZPLRender.Commands
{
    internal class DownloadGraphicCommand : ZPLCommandBase
    {
        public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
        {
            string[] tokens = command.Split(settings.CurrentDelimiter);
            if (tokens.Length < 4)
            {
                settings.RecipeErrors.Add($"Invalid DG command: {command}");
                return;
            }
            string graphicName = tokens[0].Substring(3); // Remove "DG" prefix
            if (int.TryParse(tokens[1], out int totalBytes) && int.TryParse(tokens[2], out int bytesPerRow))
            {
                // The remaining tokens are the graphic data
                // Store the graphic data in settings
                if (settings.DownloadedGraphics.ContainsKey(graphicName))
                {
                    settings.DownloadedGraphics.Remove(graphicName);
                }
                settings.DownloadedGraphics[graphicName] = new LocalGraphic(totalBytes, bytesPerRow, tokens[3]);                
            }
            else
            {
                settings.RecipeErrors.Add($"Invalid DG command parameters: {command}");
            }
        }

        public override bool IsMatch(string command, GlobalSettings settings)
        {
            return command.StartsWith(settings.CurrentCommandPrefix + "DG");
        }
    }
}

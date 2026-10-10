using MonochromeBitmap;
using System.Text;

namespace ZPLRender
{
    public class ZPL2Bitmap
    {
        int CurrentFieldOriginX = 0;
        int CurrentFieldOriginY = 0;

        readonly List<string> RecipeErrors = [];

        public MonoBitmap Render(string zpl, int width, int height)
        {
            MonoBitmap canvas = new(width, height);          

            int recipeCharPos = 0;
            StringBuilder currentCommand = new();
            RecipeErrors.Clear();
            while (recipeCharPos < zpl.Length)
            {
                char currentChar = zpl[recipeCharPos];
                if (currentChar == '^')
                {
                    if (currentCommand.Length > 0)
                    {
                        ProcessCommand(currentCommand.ToString(), canvas);
                        currentCommand.Clear();
                    }
                }
                if (currentChar != '\n' && currentChar != '\r' && currentChar != ' ')
                     currentCommand.Append(currentChar);
                recipeCharPos++;
            }
            return canvas;
        }

        private void ProcessCommand(string cmd, MonoBitmap canvas)
        {
            switch (cmd)
            {
                case string s when s.StartsWith("^FO"):
                    // Handle Field Origin command
                    {
                        string[] parts = s[3..].Split(',');
                        if (parts.Length == 2 &&
                            int.TryParse(parts[0], out int x) &&
                            int.TryParse(parts[1], out int y))
                        {
                            CurrentFieldOriginX = x;
                            CurrentFieldOriginY = y;
                        }
                        else
                        {
                            RecipeErrors.Add($"Invalid ^FO command: {s}");
                        }
                    }
                    break;
                case string s when s.StartsWith("^GB"):
                    // Handle Graphic Box command
                    {
                        string[] parts = s[3..].Split(',');
                        if (parts.Length >= 3 &&
                            int.TryParse(parts[0], out int width) &&
                            int.TryParse(parts[1], out int height) &&
                            int.TryParse(parts[2], out int borderWidth))
                        {
                            canvas.FillRect(CurrentFieldOriginX, CurrentFieldOriginY, width, borderWidth);
                            canvas.FillRect(CurrentFieldOriginX, CurrentFieldOriginY, borderWidth, height);
                            canvas.FillRect(CurrentFieldOriginX + width - borderWidth, CurrentFieldOriginY, borderWidth, height);
                            canvas.FillRect(CurrentFieldOriginX, CurrentFieldOriginY + height - borderWidth, width, borderWidth);
                        }
                        else
                        {
                            RecipeErrors.Add($"Invalid ^GB command: {s}");
                        }
                    }
                    break;
                case string s when s.StartsWith("^FS"):
                    // Handle Field Separator command
                    break;
                case string s when s.StartsWith("^XZ"):
                    // Handle End Format command
                    break;
                default:
                    // Handle unknown commands or ignore
                    break;
            }
        }
    }
}

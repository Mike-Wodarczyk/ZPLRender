using MonochromeBitmap;
using System.Reflection;
using System.Text;

namespace ZPLRender
{
    public class ZPL2Bitmap
    {
        int CurrentFieldOriginX = 0;
        int CurrentFieldOriginY = 0;
        int CurrentFontHeight = 0;
        int CurrentFontWidth = 0;
        string CurrentFont = "0"; // Default font

        char CurrentFontOrientation = 'N'; // N=Normal, R=Rotated, I=Inverted, B=Bottom-up

        readonly Dictionary<string, LocalFont> Fonts = []; 

        private enum Operation
        {
            None,
            Text,
            Barcode
        }

        Operation NextOperation = Operation.None;

        readonly List<string> RecipeErrors = [];
        char CurrentBarcodeOrientation = 'N';
        int CurrentBarcodeHeight = 10;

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
                        string command = currentCommand.ToString();
                        if (!command.StartsWith("^FD"))
                        {
                            command = command.TrimEnd();
                        }
                        ProcessCommand(command, canvas);
                        currentCommand.Clear();
                    }
                }
                if (currentChar != '\n' && currentChar != '\r' &&
                    (currentChar != ' ' || currentCommand.Length > 0))
                     currentCommand.Append(currentChar);
                recipeCharPos++;
            }
            return canvas;
        }


        public bool AnyErrors => RecipeErrors.Count > 0;

        public IEnumerable<string> Errors => RecipeErrors;

        private void ProcessCommand(string cmd, MonoBitmap canvas)
        {
            switch (cmd)
            {
                case string s when s.StartsWith("^A") && !s.StartsWith("^A@"):
                    {
                        string[] parts = s[2..].Split(',');

                        if (parts.Length < 0)
                        {
                            RecipeErrors.Add($"Invalid ^A command: {s}");
                            break;
                        }

                        if (parts[0].Length > 2)
                        {
                            RecipeErrors.Add($"Invalid ^A0 command: {s}");
                            break;
                        }

                        CurrentFont = parts[0][..1];

                        if (parts[0].Length >= 2)
                        {
                            char orientation = parts[0][1];
                            if (!"NRIB".Contains(orientation))
                            {
                                RecipeErrors.Add($"Invalid ^A0 command: {s}");
                                break;
                            }
                            else
                            {
                                CurrentFontOrientation = orientation;
                            }
                        }


                        if (parts.Length >= 2)
                        {
                            if (int.TryParse(parts[1], out int fontHeight))
                            {
                                CurrentFontHeight = fontHeight;
                            }
                            else
                            {
                                RecipeErrors.Add($"Invalid ^A0 command: {s}");
                                break;
                            }
                        }

                        if (parts.Length >= 3)
                        {
                            if (int.TryParse(parts[2], out int fontWidth))
                            {
                                CurrentFontWidth = fontWidth;
                            }
                            else
                            {
                                RecipeErrors.Add($"Invalid ^A0 command: {s}");
                                break;
                            }
                        }
                        NextOperation = Operation.Text;
                    }
                    break;
                case string s when s.StartsWith("^FD"):
                    {
                        string text = s[3..];
                        if (NextOperation == Operation.Barcode)
                        {
                            try
                            {
                                DrawCode128(canvas, text);
                            }
                            catch (ArgumentException e)
                            {
                                RecipeErrors.Add($"Invalid ^FD barcode data: {e.Message}");
                            }
                        }
                        else if (NextOperation == Operation.Text)
                        {

                            if (CurrentFontHeight <= 0 || CurrentFontWidth <= 0)
                            {
                                RecipeErrors.Add($"Invalid font size for ^FD command: {s}");
                                break;
                            }
                            // Render the text onto the canvas at the current field origin

                            LocalFont? font = null;
                            if (CurrentFont == "0")
                            {
                                if (!Fonts.ContainsKey(CurrentFont))
                                {
                                    Stream? fs = Assembly.GetCallingAssembly().GetManifestResourceStream("ZPLRender.Font_0.json");
                                    if (fs == null) throw new Exception("Embedded resource 'Font_0.json' not found. Ensure it is added to the project as an embedded resource.");
                                    {
                                        using var reader = new StreamReader(fs);
                                        string json = reader.ReadToEnd();
                                        font = System.Text.Json.JsonSerializer.Deserialize<LocalFont>(json);
                                        if (font != null)
                                        {
                                            Fonts[CurrentFont] = font;
                                        }
                                    }
                                }
                                else
                                {
                                    font = Fonts[CurrentFont];
                                }
                            }

                            if (font != null)
                            {
                                DrawText(canvas, text, font, CurrentFieldOriginX, CurrentFieldOriginY, CurrentFontWidth, CurrentFontHeight, CurrentFontOrientation);
                            }
                        }
                    }
                    break;
                case string s when s.StartsWith("^BC"):
                    {
                        string[] parts = s[3..].Split(',');
                        char orientation = parts[0].Length > 0 ? parts[0][0] : 'N';
                        int height = 10;
                        if (!"NRIB".Contains(orientation) ||
                            (parts.Length > 1 && parts[1].Length > 0 &&
                             (!int.TryParse(parts[1], out height) || height <= 0)))
                        {
                            RecipeErrors.Add($"Invalid ^BC command: {s}");
                            break;
                        }
                        CurrentBarcodeOrientation = orientation;
                        CurrentBarcodeHeight = height;
                        NextOperation = Operation.Barcode;
                    }
                    break;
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
                case string s when s.StartsWith("^FS"):
                    // Handle Field Separator command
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
                case string s when s.StartsWith("^GFA"):
                    {
                        string[] parts = s[5..].Split(',');

                        if (parts.Length < 4)
                        {
                            RecipeErrors.Add("Invalid command ^GFA. Not enough parameters");
                            break;
                        }
                        if (int.TryParse(parts[0],out int totalBytes)
                            && int.TryParse(parts[1],out int bytesPerRow)
                            && int.TryParse(parts[2],out int height) )

                        {
                            ApplyInlineGraphic(canvas, totalBytes, bytesPerRow, height, parts[3]);
                        }
                        else
                        {
                            RecipeErrors.Add($"Invalid command ^GFA,{parts[0]},{parts[1]},{parts[2]}");
                        }

                    }
                    break;
                case string s when s.StartsWith("^XZ"):
                    // Handle End Format command
                    break;
                default:
                    // Handle unknown commands or ignore
                    break;
            }
        }

        private void DrawCode128(MonoBitmap canvas, string data)
        {
            int[] codewords = Code128Barcode.Encode(data);
            int moduleWidth = 2;
            int totalWidth = codewords.Sum(codeword =>
                Code128Barcode.Patterns[codeword].Sum(width => width - '0') * moduleWidth);
            int position = 0;
            bool isBar = true;

            foreach (int codeword in codewords)
            {
                string pattern = Code128Barcode.Patterns[codeword];
                for (int i = 0; i < pattern.Length; i++)
                {
                    int runWidth = (pattern[i] - '0') * moduleWidth;
                    if (isBar)
                    {
                        switch (CurrentBarcodeOrientation)
                        {
                            case 'N':
                                canvas.FillRect(CurrentFieldOriginX + position, CurrentFieldOriginY,
                                    runWidth, CurrentBarcodeHeight);
                                break;
                            case 'R':
                                canvas.FillRect(CurrentFieldOriginX, CurrentFieldOriginY + position,
                                    CurrentBarcodeHeight, runWidth);
                                break;
                            case 'I':
                                canvas.FillRect(CurrentFieldOriginX + totalWidth - position - runWidth, CurrentFieldOriginY,
                                    runWidth, CurrentBarcodeHeight);
                                break;
                            case 'B':
                                canvas.FillRect(CurrentFieldOriginX, CurrentFieldOriginY + totalWidth - position - runWidth,
                                    CurrentBarcodeHeight, runWidth);
                                break;
                        }
                    }
                    position += runWidth;
                    isBar = !isBar;
                }
            }
        }

        private void ApplyInlineGraphic(MonoBitmap canvas, int totalBytes, int bytesPerRow, int height, string chars)
        {
            int width = bytesPerRow * 8; // may be wider than original image, but padded with 0 on the right.
            MonoBitmap image = new(width, height);
            
            int charpos = 0;
            for (int y = 0; y < height; y++)
            {
                for (int by = 0; by < bytesPerRow; by++)
                {
                    byte b = GetByte(chars[charpos..(charpos + 2)]);
                    charpos += 2;
                    for (int bit = 0; bit < 8; bit++)
                    {
                        if ( (b & (byte)(1<<bit))!= 0)
                        {
                            image.SetPixel(by * 8 + bit, y);
                        }
                    }                    
                }
            }
            canvas.Add(image, CurrentFieldOriginX, CurrentFieldOriginY);
        }

        private byte GetByte(string v)
        {
            return (byte)(HexCharToBits(v[0]) + (byte)(HexCharToBits(v[1]) << 4));
        }

        private static byte HexCharToBits(char c)
        {
            return
                c switch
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
                    'a' => 10,
                    'b' => 11,
                    'c' => 12,
                    'd' => 13,
                    'e' => 14,
                    'f' => 15,
                    _ => 0
                };
        }

        private static void DrawText(MonoBitmap canvas, string text, LocalFont font, int currentFieldOriginX, int currentFieldOriginY, int currentFontWidth, int currentFontHeight, char currentFontOrientation)
        {
            int stepDistanceX = currentFontWidth > 0 ? currentFontWidth  + 1: font.Width + 1;
            int stepDistanceY = 0;
            int positionX = currentFieldOriginX;
            int positionY = currentFieldOriginY;
            for (int i=0; i<text.Length; i++) 
            {
                string c = text.Substring(i, 1);
                MonoBitmap monoBitmap = font.GetRenderedChar(c);
                if (currentFontHeight != font.Height || currentFontWidth != font.Width)
                {
                    monoBitmap = monoBitmap.Scale(currentFontWidth, currentFontHeight);
                }

                canvas.Add(monoBitmap, positionX, positionY);
                positionX += stepDistanceX;
                positionY += stepDistanceY;
            }
        }
    }
}

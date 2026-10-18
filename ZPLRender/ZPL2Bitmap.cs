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

        private sealed record FieldBlock(int Width, int MaxLines, int LineSpacing, char Justification, int HangingIndent);

        FieldBlock? CurrentFieldBlock;

        private enum Operation
        {
            None,
            Text,
            Barcode,
            UPCBarcode,
            EAN13Barcode,
            Interleaved2of5Barcode,
            DataMatrix,
            QRCode
        }

        Operation NextOperation = Operation.None;

        readonly List<string> RecipeErrors = [];
        char CurrentBarcodeOrientation = 'N';
        int CurrentBarcodeHeight = 10;
        bool CurrentUPCPrintInterpretation = true;
        bool CurrentUPCInterpretationAbove;
        bool CurrentUPCPrintCheckDigit = true;
        bool CurrentEAN13PrintInterpretation = true;
        bool CurrentEAN13InterpretationAbove;
        bool CurrentInterleaved2of5PrintInterpretation = true;
        bool CurrentInterleaved2of5InterpretationAbove;
        bool CurrentInterleaved2of5AddCheckDigit;
        int CurrentInterleaved2of5NarrowWidth = 2;
        double CurrentInterleaved2of5WideRatio = 3;
        int CurrentInterleaved2of5DefaultHeight = 10;
        int CurrentDataMatrixModuleSize = 10;
        int CurrentDataMatrixColumns;
        int CurrentDataMatrixRows;
        int CurrentQRModuleSize = 3;
        char CurrentQRErrorCorrection;
        int CurrentQRMask = 7;
        static readonly Lazy<Dictionary<char, DigitGlyph>> Zebra0Digits = new(LoadZebra0Digits);

        private sealed record DigitGlyph(int Width, int Height, int XOffset, int YOffset, MonoBitmap Bitmap);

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
                        else if (NextOperation == Operation.UPCBarcode)
                        {
                            try
                            {
                                DrawUPCA(canvas, text);
                            }
                            catch (ArgumentException e)
                            {
                                RecipeErrors.Add($"Invalid ^FD barcode data: {e.Message}");
                            }
                        }
                        else if (NextOperation == Operation.EAN13Barcode)
                        {
                            try
                            {
                                DrawEAN13(canvas, text);
                            }
                            catch (ArgumentException e)
                            {
                                RecipeErrors.Add($"Invalid ^FD barcode data: {e.Message}");
                            }
                        }
                        else if (NextOperation == Operation.Interleaved2of5Barcode)
                        {
                            try
                            {
                                DrawInterleaved2of5(canvas, text);
                            }
                            catch (ArgumentException e)
                            {
                                RecipeErrors.Add($"Invalid ^FD barcode data: {e.Message}");
                            }
                        }
                        else if (NextOperation == Operation.DataMatrix)
                        {
                            try
                            {
                                DrawDataMatrix(canvas, text);
                            }
                            catch (ArgumentException e)
                            {
                                RecipeErrors.Add($"Invalid ^FD barcode data: {e.Message}");
                            }
                        }
                        else if (NextOperation == Operation.QRCode)
                        {
                            try
                            {
                                DrawQRCode(canvas, text);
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
                                DrawText(canvas, text, font, CurrentFieldOriginX, CurrentFieldOriginY, CurrentFontWidth, CurrentFontHeight, CurrentFontOrientation, CurrentFieldBlock);
                            }
                        }
                    }
                    break;
                case string s when s.StartsWith("^BE"):
                    {
                        string[] parts = s[3..].Split(',');
                        char orientation = parts[0].Length > 0 ? parts[0][0] : 'N';
                        int height = 10;
                        char printInterpretation = parts.Length > 2 && parts[2].Length > 0 ? parts[2][0] : 'Y';
                        char interpretationAbove = parts.Length > 3 && parts[3].Length > 0 ? parts[3][0] : 'N';

                        if (!"NRIB".Contains(orientation) ||
                            (parts.Length > 1 && parts[1].Length > 0 &&
                             (!int.TryParse(parts[1], out height) || height <= 0 || height > 32000)) ||
                            parts[0].Length > 1 ||
                            (parts.Length > 2 && parts[2].Length > 1) ||
                            (parts.Length > 3 && parts[3].Length > 1) ||
                            !"YN".Contains(printInterpretation) ||
                            !"YN".Contains(interpretationAbove) ||
                            parts.Length > 4)
                        {
                            RecipeErrors.Add($"Invalid ^BE command: {s}");
                            break;
                        }

                        CurrentBarcodeOrientation = orientation;
                        CurrentBarcodeHeight = height;
                        CurrentEAN13PrintInterpretation = printInterpretation == 'Y';
                        CurrentEAN13InterpretationAbove = interpretationAbove == 'Y';
                        NextOperation = Operation.EAN13Barcode;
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
                case string s when s.StartsWith("^B2"):
                    {
                        string[] parts = s[3..].Split(',');
                        char orientation = parts[0].Length > 0 ? parts[0][0] : 'N';
                        int height = CurrentInterleaved2of5DefaultHeight;
                        char printInterpretation = parts.Length > 2 && parts[2].Length > 0 ? parts[2][0] : 'Y';
                        char interpretationAbove = parts.Length > 3 && parts[3].Length > 0 ? parts[3][0] : 'N';
                        char addCheckDigit = parts.Length > 4 && parts[4].Length > 0 ? parts[4][0] : 'N';

                        if (parts.Length > 5 || parts[0].Length > 1 || !"NRIB".Contains(orientation) ||
                            (parts.Length > 1 && parts[1].Length > 0 &&
                             (!int.TryParse(parts[1], out height) || height <= 0 || height > 32000)) ||
                            (parts.Length > 2 && parts[2].Length > 1) ||
                            (parts.Length > 3 && parts[3].Length > 1) ||
                            (parts.Length > 4 && parts[4].Length > 1) ||
                            !"YN".Contains(printInterpretation) ||
                            !"YN".Contains(interpretationAbove) ||
                            !"YN".Contains(addCheckDigit))
                        {
                            RecipeErrors.Add($"Invalid ^B2 command: {s}");
                            break;
                        }

                        CurrentBarcodeOrientation = orientation;
                        CurrentBarcodeHeight = height;
                        CurrentInterleaved2of5PrintInterpretation = printInterpretation == 'Y';
                        CurrentInterleaved2of5InterpretationAbove = interpretationAbove == 'Y';
                        CurrentInterleaved2of5AddCheckDigit = addCheckDigit == 'Y';
                        NextOperation = Operation.Interleaved2of5Barcode;
                    }
                    break;
                case string s when s.StartsWith("^BY"):
                    {
                        string[] parts = s[3..].Split(',');
                        int narrowWidth = CurrentInterleaved2of5NarrowWidth;
                        double wideRatio = CurrentInterleaved2of5WideRatio;
                        int defaultHeight = CurrentInterleaved2of5DefaultHeight;
                        if (parts.Length > 3 ||
                            (parts.Length > 0 && parts[0].Length > 0 &&
                             (!int.TryParse(parts[0], out narrowWidth) || narrowWidth is < 1 or > 10)) ||
                            (parts.Length > 1 && parts[1].Length > 0 &&
                             (!double.TryParse(parts[1], System.Globalization.NumberStyles.AllowDecimalPoint,
                                 System.Globalization.CultureInfo.InvariantCulture, out wideRatio) ||
                              wideRatio is < 2 or > 3)) ||
                            (parts.Length > 2 && parts[2].Length > 0 &&
                             (!int.TryParse(parts[2], out defaultHeight) || defaultHeight is < 1 or > 32000))
                           )
                        {
                            RecipeErrors.Add($"Invalid ^BY command: {s}");
                            break;
                        }

                        CurrentInterleaved2of5NarrowWidth = narrowWidth;
                        CurrentInterleaved2of5WideRatio = wideRatio;
                        CurrentInterleaved2of5DefaultHeight = defaultHeight;
                    }
                    break;
                case string s when s.StartsWith("^BX"):
                    {
                        string[] parts = s[3..].Split(',');
                        char orientation = parts[0].Length > 0 ? parts[0][0] : 'N';
                        int moduleSize = 10;
                        int quality = 200;
                        int columns = 0;
                        int rows = 0;
                        bool valid = parts.Length <= 5 &&
                            "NRIB".Contains(orientation) &&
                            parts[0].Length <= 1;
                        if (parts.Length > 1 && parts[1].Length > 0 &&
                            (!int.TryParse(parts[1], out moduleSize) || moduleSize <= 0))
                        {
                            valid = false;
                        }
                        if (parts.Length > 2 && parts[2].Length > 0 &&
                            (!int.TryParse(parts[2], out quality) || quality != 200))
                        {
                            valid = false;
                        }
                        if (parts.Length > 3 && parts[3].Length > 0 &&
                            !int.TryParse(parts[3], out columns))
                        {
                            valid = false;
                        }
                        if (parts.Length > 4 && parts[4].Length > 0 &&
                            !int.TryParse(parts[4], out rows))
                        {
                            valid = false;
                        }
                        if (columns < 0 || rows < 0 || (columns == 0) != (rows == 0))
                        {
                            valid = false;
                        }

                        if (!valid)
                        {
                            RecipeErrors.Add($"Invalid ^BX command: {s}");
                            break;
                        }

                        CurrentBarcodeOrientation = orientation;
                        CurrentDataMatrixModuleSize = moduleSize;
                        CurrentDataMatrixColumns = columns;
                        CurrentDataMatrixRows = rows;
                        NextOperation = Operation.DataMatrix;
                    }
                    break;
                case string s when s.StartsWith("^BQ"):
                    {
                        string[] parts = s[3..].Split(',');
                        char orientation = parts[0].Length > 0 ? parts[0][0] : 'N';
                        int model = 2;
                        int moduleSize = 3;
                        char correction = '\0';
                        int mask = 7;
                        bool valid = parts.Length <= 5 &&
                            "NRIB".Contains(orientation) &&
                            parts[0].Length <= 1;
                        if (parts.Length > 1 && parts[1].Length > 0 &&
                            (!int.TryParse(parts[1], out model) || model != 2))
                        {
                            valid = false;
                        }
                        if (parts.Length > 2 && parts[2].Length > 0 &&
                            (!int.TryParse(parts[2], out moduleSize) || moduleSize is < 1 or > 10))
                        {
                            valid = false;
                        }
                        if (parts.Length > 3 && parts[3].Length > 0)
                        {
                            if (parts[3].Length != 1 || !"LMQH".Contains(parts[3][0]))
                            {
                                valid = false;
                            }
                            else
                            {
                                correction = parts[3][0];
                            }
                        }
                        if (parts.Length > 4 && parts[4].Length > 0 &&
                            (!int.TryParse(parts[4], out mask) || mask is < 0 or > 7))
                        {
                            valid = false;
                        }

                        if (!valid)
                        {
                            RecipeErrors.Add($"Invalid ^BQ command: {s}");
                            break;
                        }

                        CurrentBarcodeOrientation = orientation;
                        CurrentQRModuleSize = moduleSize;
                        CurrentQRErrorCorrection = correction;
                        CurrentQRMask = mask;
                        NextOperation = Operation.QRCode;
                    }
                    break;
                case string s when s.StartsWith("^BU"):
                    {
                        string[] parts = s[3..].Split(',');
                        char orientation = parts[0].Length > 0 ? parts[0][0] : 'N';
                        int height = 10;
                        char printInterpretation = parts.Length > 2 && parts[2].Length > 0 ? parts[2][0] : 'Y';
                        char interpretationAbove = parts.Length > 3 && parts[3].Length > 0 ? parts[3][0] : 'N';
                        char printCheckDigit = parts.Length > 4 && parts[4].Length > 0 ? parts[4][0] : 'Y';

                        if (!"NRIB".Contains(orientation) ||
                            (parts.Length > 1 && parts[1].Length > 0 &&
                             (!int.TryParse(parts[1], out height) || height <= 0 || height > 9999)) ||
                            (parts[0].Length > 1) ||
                            (parts.Length > 2 && parts[2].Length > 1) ||
                            (parts.Length > 3 && parts[3].Length > 1) ||
                            (parts.Length > 4 && parts[4].Length > 1) ||
                            !"YN".Contains(printInterpretation) ||
                            !"YN".Contains(interpretationAbove) ||
                            !"YN".Contains(printCheckDigit) ||
                            parts.Length > 5)
                        {
                            RecipeErrors.Add($"Invalid ^BU command: {s}");
                            break;
                        }

                        CurrentBarcodeOrientation = orientation;
                        CurrentBarcodeHeight = height;
                        CurrentUPCPrintInterpretation = printInterpretation == 'Y';
                        CurrentUPCInterpretationAbove = interpretationAbove == 'Y';
                        CurrentUPCPrintCheckDigit = printCheckDigit == 'Y';
                        NextOperation = Operation.UPCBarcode;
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
                case string s when s.StartsWith("^FB"):
                    // Handle Field Block command
                    {
                        string[] parts = s[3..].Split(',');
                        int blockWidth = 0, maxLines = 1, lineSpacing = 0, indent = 0;
                        char justification = 'L';
                        bool valid = parts.Length <= 5;
                        if (parts.Length > 0 && parts[0].Length > 0 &&
                            (!int.TryParse(parts[0], out blockWidth) || blockWidth < 0))
                            valid = false;
                        if (parts.Length > 1 && parts[1].Length > 0 &&
                            (!int.TryParse(parts[1], out maxLines) || maxLines < 1))
                            valid = false;
                        if (parts.Length > 2 && parts[2].Length > 0 &&
                            !int.TryParse(parts[2], out lineSpacing))
                            valid = false;
                        if (parts.Length > 3 && parts[3].Length > 0)
                        {
                            if (parts[3].Length == 1 && "LCRJ".Contains(parts[3][0]))
                                justification = parts[3][0];
                            else
                                valid = false;
                        }
                        if (parts.Length > 4 && parts[4].Length > 0 &&
                            (!int.TryParse(parts[4], out indent) || indent < 0))
                            valid = false;
                        if (!valid)
                        {
                            RecipeErrors.Add($"Invalid ^FB command: {s}");
                            break;
                        }
                        CurrentFieldBlock = new FieldBlock(blockWidth, maxLines, lineSpacing, justification, indent);
                    }
                    break;
                case string s when s.StartsWith("^FS"):
                    // Handle Field Separator command
                    CurrentFieldBlock = null;
                    break;
                case string s when s.StartsWith("^FX"):
                    // Handle comment command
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

        private void DrawUPCA(MonoBitmap canvas, string data)
        {
            string pattern = UpcABarcode.Encode(data);
            string digits = data.Length == 11
                ? data + UpcABarcode.CalculateCheckDigit(data)
                : data;
            if (!CurrentUPCPrintCheckDigit)
            {
                digits = digits[..^1];
            }

            const int moduleWidth = 2;
            const int guardExtension = 5;
            const int quietZoneModules = 9;
            const int textGap = 2;
            int barcodeWidth = (pattern.Length + quietZoneModules * 2) * moduleWidth;
            int barTop = CurrentUPCPrintInterpretation && CurrentUPCInterpretationAbove
                ? Zebra0Digits.Value['0'].Height + textGap
                : 0;
            int barHeight = CurrentBarcodeHeight + guardExtension * moduleWidth;
            int textHeight = CurrentUPCPrintInterpretation
                ? digits.Max(digit => Zebra0Digits.Value[digit].YOffset + Zebra0Digits.Value[digit].Height)
                : 0;
            int imageHeight = barTop + barHeight;
            if (CurrentUPCPrintInterpretation && !CurrentUPCInterpretationAbove)
            {
                imageHeight += textGap + textHeight;
            }

            MonoBitmap barcode = new(barcodeWidth, imageHeight);
            for (int module = 0; module < pattern.Length; module++)
            {
                if (pattern[module] != '1')
                {
                    continue;
                }

                bool guard = module < 3 || module is >= 45 and < 50 || module >= 92;
                int height = CurrentBarcodeHeight + (guard ? guardExtension * moduleWidth : 0);
                barcode.FillRect((module + quietZoneModules) * moduleWidth, barTop, moduleWidth, height);
            }

            if (CurrentUPCPrintInterpretation)
            {
                int textWidth = digits.Sum(digit => Zebra0Digits.Value[digit].Width + 1) - 1;
                int textX = (barcodeWidth - textWidth) / 2;
                int textY = CurrentUPCInterpretationAbove ? 0 : barTop + barHeight + textGap;
                foreach (char digit in digits)
                {
                    DigitGlyph glyph = Zebra0Digits.Value[digit];
                    barcode.Add(glyph.Bitmap, textX + glyph.XOffset, textY + glyph.YOffset);
                    textX += glyph.Width + 1;
                }
            }

            barcode = CurrentBarcodeOrientation switch
            {
                'R' => barcode.Rotate(90),
                'I' => barcode.Rotate(180),
                'B' => barcode.Rotate(270),
                _ => barcode
            };

            canvas.Add(barcode, CurrentFieldOriginX, CurrentFieldOriginY);
        }

        private void DrawEAN13(MonoBitmap canvas, string data)
        {
            string pattern = EAN13Barcode.Encode(data, out string digits);
            const int moduleWidth = 2;
            const int guardExtension = 5;
            const int quietZoneModules = 9;
            const int textGap = 2;
            int barcodeWidth = (pattern.Length + quietZoneModules * 2) * moduleWidth;
            int barTop = CurrentEAN13PrintInterpretation && CurrentEAN13InterpretationAbove
                ? Zebra0Digits.Value['0'].Height + textGap
                : 0;
            int barHeight = CurrentBarcodeHeight + guardExtension * moduleWidth;
            int textHeight = CurrentEAN13PrintInterpretation
                ? digits.Max(digit => Zebra0Digits.Value[digit].YOffset + Zebra0Digits.Value[digit].Height)
                : 0;
            int imageHeight = barTop + barHeight;
            if (CurrentEAN13PrintInterpretation && !CurrentEAN13InterpretationAbove)
            {
                imageHeight += textGap + textHeight;
            }

            MonoBitmap barcode = new(barcodeWidth, imageHeight);
            for (int module = 0; module < pattern.Length; module++)
            {
                if (pattern[module] != '1')
                {
                    continue;
                }

                bool guard = module < 3 || module is >= 45 and < 50 || module >= 92;
                int height = CurrentBarcodeHeight + (guard ? guardExtension * moduleWidth : 0);
                barcode.FillRect((module + quietZoneModules) * moduleWidth, barTop, moduleWidth, height);
            }

            if (CurrentEAN13PrintInterpretation)
            {
                int textY = CurrentEAN13InterpretationAbove ? 0 : barTop + barHeight + textGap;
                for (int i = 0; i < digits.Length; i++)
                {
                    int centerX = i switch
                    {
                        0 => 4 * moduleWidth,
                        <= 6 => (quietZoneModules + 6 + (i - 1) * 7) * moduleWidth,
                        _ => (quietZoneModules + 52 + (i - 7) * 7) * moduleWidth
                    };
                    DigitGlyph glyph = Zebra0Digits.Value[digits[i]];
                    int textX = centerX - glyph.Width / 2;
                    barcode.Add(glyph.Bitmap, textX + glyph.XOffset, textY + glyph.YOffset);
                }
            }

            barcode = CurrentBarcodeOrientation switch
            {
                'R' => barcode.Rotate(90),
                'I' => barcode.Rotate(180),
                'B' => barcode.Rotate(270),
                _ => barcode
            };

            canvas.Add(barcode, CurrentFieldOriginX, CurrentFieldOriginY);
        }

        private void DrawInterleaved2of5(MonoBitmap canvas, string data)
        {
            string pattern = Interleaved2of5Barcode.Encode(data, CurrentInterleaved2of5AddCheckDigit,
                out string digits);
            int wideWidth = (int)Math.Round(CurrentInterleaved2of5NarrowWidth * CurrentInterleaved2of5WideRatio,
                MidpointRounding.AwayFromZero);
            const int quietZoneModules = 10;
            const int textGap = 2;
            int barcodeWidth = pattern.Sum(element =>
                element == 'W' ? wideWidth : CurrentInterleaved2of5NarrowWidth) +
                quietZoneModules * 2 * CurrentInterleaved2of5NarrowWidth;
            int textHeight = CurrentInterleaved2of5PrintInterpretation
                ? digits.Max(digit => Zebra0Digits.Value[digit].YOffset + Zebra0Digits.Value[digit].Height)
                : 0;
            int barTop = CurrentInterleaved2of5PrintInterpretation && CurrentInterleaved2of5InterpretationAbove
                ? textHeight + textGap
                : 0;
            int imageHeight = barTop + CurrentBarcodeHeight;
            if (CurrentInterleaved2of5PrintInterpretation && !CurrentInterleaved2of5InterpretationAbove)
            {
                imageHeight += textGap + textHeight;
            }

            MonoBitmap barcode = new(barcodeWidth, imageHeight);
            int position = quietZoneModules * CurrentInterleaved2of5NarrowWidth;
            bool isBar = true;
            foreach (char element in pattern)
            {
                int runWidth = element == 'W' ? wideWidth : CurrentInterleaved2of5NarrowWidth;
                if (isBar)
                {
                    barcode.FillRect(position, barTop, runWidth, CurrentBarcodeHeight);
                }
                position += runWidth;
                isBar = !isBar;
            }

            if (CurrentInterleaved2of5PrintInterpretation)
            {
                int textWidth = digits.Sum(digit => Zebra0Digits.Value[digit].Width + 1) - 1;
                int textX = (barcodeWidth - textWidth) / 2;
                int textY = CurrentInterleaved2of5InterpretationAbove ? 0 : barTop + CurrentBarcodeHeight + textGap;
                foreach (char digit in digits)
                {
                    DigitGlyph glyph = Zebra0Digits.Value[digit];
                    barcode.Add(glyph.Bitmap, textX + glyph.XOffset, textY + glyph.YOffset);
                    textX += glyph.Width + 1;
                }
            }

            barcode = CurrentBarcodeOrientation switch
            {
                'R' => barcode.Rotate(90),
                'I' => barcode.Rotate(180),
                'B' => barcode.Rotate(270),
                _ => barcode
            };

            canvas.Add(barcode, CurrentFieldOriginX, CurrentFieldOriginY);
        }

        private void DrawDataMatrix(MonoBitmap canvas, string data)
        {
            DataMatrixBarcode.Draw(canvas, data, CurrentDataMatrixModuleSize,
                CurrentDataMatrixColumns, CurrentDataMatrixRows, CurrentFieldOriginX, CurrentFieldOriginY,
                CurrentBarcodeOrientation);
        }

        private void DrawQRCode(MonoBitmap canvas, string data)
        {
            QRCode.Draw(canvas, data, CurrentQRModuleSize, CurrentBarcodeOrientation,
                CurrentQRErrorCorrection, CurrentQRMask, CurrentFieldOriginX, CurrentFieldOriginY);
        }

        private static Dictionary<char, DigitGlyph> LoadZebra0Digits()
        {
            using Stream stream = typeof(ZPL2Bitmap).Assembly.GetManifestResourceStream("ZPLRender.Zebra0.fnt")
                ?? throw new InvalidOperationException("Embedded Zebra0.fnt resource was not found.");
            using BinaryReader reader = new(stream);
            string magic = Encoding.ASCII.GetString(reader.ReadBytes(9)).TrimEnd('\0');
            if (magic != "ZEBRAFNT1")
            {
                throw new InvalidDataException("Invalid Zebra0.fnt header.");
            }

            int glyphCount = reader.ReadInt32();
            _ = reader.ReadInt32();
            Dictionary<char, DigitGlyph> digits = [];
            for (int i = 0; i < glyphCount; i++)
            {
                char code = (char)reader.ReadByte();
                int width = reader.ReadByte();
                int height = reader.ReadByte();
                int xOffset = reader.ReadSByte();
                int yOffset = reader.ReadSByte();
                int dataLength = reader.ReadInt32();
                int bytesPerRow = (width + 7) / 8;
                if (dataLength != bytesPerRow * height)
                {
                    throw new InvalidDataException("Invalid Zebra0.fnt glyph data.");
                }

                byte[] data = reader.ReadBytes(dataLength);
                if (data.Length != dataLength)
                {
                    throw new EndOfStreamException("Unexpected end of Zebra0.fnt.");
                }

                if (code is >= '0' and <= '9')
                {
                    MonoBitmap bitmap = new(width, height);
                    for (int y = 0; y < height; y++)
                    {
                        for (int x = 0; x < width; x++)
                        {
                            if ((data[y * bytesPerRow + x / 8] & (1 << (7 - x % 8))) != 0)
                            {
                                bitmap.SetPixel(x, y);
                            }
                        }
                    }

                    digits.Add(code, new DigitGlyph(width, height, xOffset, yOffset, bitmap));
                }
            }

            if (digits.Count != 10)
            {
                throw new InvalidDataException("Zebra0.fnt does not contain all decimal digits.");
            }

            return digits;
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

        private static void DrawText(MonoBitmap canvas, string text, LocalFont font, int currentFieldOriginX, int currentFieldOriginY, int currentFontWidth, int currentFontHeight, char currentFontOrientation, FieldBlock? block = null)
        {
            int stepDistanceX = currentFontWidth > 0 ? currentFontWidth + 1 : font.Width + 1;
            if (block == null || block.Width <= 0)
            {
                DrawLine(canvas, text, font, currentFieldOriginX, currentFieldOriginY, currentFontWidth, currentFontHeight, stepDistanceX, 0);
                return;
            }

            int lineHeight = (currentFontHeight > 0 ? currentFontHeight : font.Height) + block.LineSpacing;
            List<(string Text, bool Justifiable)> lines = WrapText(text, block, stepDistanceX);
            for (int lineIndex = 0; lineIndex < lines.Count && lineIndex < block.MaxLines; lineIndex++)
            {
                string line = lines[lineIndex].Text;
                int indent = lineIndex > 0 ? block.HangingIndent : 0;
                int available = block.Width - indent;
                int lineWidth = line.Length * stepDistanceX;
                int x = currentFieldOriginX + indent;
                int extraPerGap = 0, remainder = 0;
                switch (block.Justification)
                {
                    case 'C':
                        x += Math.Max(0, (available - lineWidth) / 2);
                        break;
                    case 'R':
                        x += Math.Max(0, available - lineWidth);
                        break;
                    case 'J' when lines[lineIndex].Justifiable:
                        int gaps = line.Count(ch => ch == ' ');
                        if (gaps > 0 && available > lineWidth)
                        {
                            extraPerGap = (available - lineWidth) / gaps;
                            remainder = (available - lineWidth) % gaps;
                        }
                        break;
                }
                int y = currentFieldOriginY + lineIndex * lineHeight;
                DrawLine(canvas, line, font, x, y, currentFontWidth, currentFontHeight, stepDistanceX, 0, extraPerGap, remainder);
            }
        }

        private static void DrawLine(MonoBitmap canvas, string text, LocalFont font, int x, int y, int currentFontWidth, int currentFontHeight, int stepDistanceX, int stepDistanceY, int extraPerGap = 0, int remainder = 0)
        {
            int positionX = x;
            int positionY = y;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == ' ' && (extraPerGap > 0 || remainder > 0))
                {
                    positionX += extraPerGap + (remainder > 0 ? 1 : 0);
                    if (remainder > 0) remainder--;
                }
                if (text[i] != ' ' || font.Chars.ContainsKey(" "))
                {
                    MonoBitmap monoBitmap = font.GetRenderedChar(text.Substring(i, 1));
                    if (currentFontHeight != font.Height || currentFontWidth != font.Width)
                    {
                        monoBitmap = monoBitmap.Scale(currentFontWidth, currentFontHeight);
                    }
                    canvas.Add(monoBitmap, positionX, positionY);
                }
                positionX += stepDistanceX;
                positionY += stepDistanceY;
            }
        }

        private static List<(string Text, bool Justifiable)> WrapText(string text, FieldBlock block, int step)
        {
            List<(string, bool)> lines = [];
            string[] paragraphs = text.Replace("\\&", "\n").Split('\n');
            foreach (string paragraph in paragraphs)
            {
                StringBuilder line = new();
                bool any = false;
                void Flush(bool justifiable)
                {
                    lines.Add((line.ToString().TrimEnd(), justifiable));
                    line.Clear();
                    any = true;
                }
                int Capacity() => Math.Max(1, (block.Width - (lines.Count > 0 ? block.HangingIndent : 0)) / step);
                foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    string w = word;
                    int needed = line.Length == 0 ? w.Length : line.Length + 1 + w.Length;
                    if (needed > Capacity() && line.Length > 0)
                    {
                        Flush(true);
                    }
                    while (w.Length > Capacity())
                    {
                        int cap = Capacity();
                        line.Append(w, 0, cap);
                        w = w[cap..];
                        Flush(false);
                    }
                    if (line.Length > 0) line.Append(' ');
                    line.Append(w);
                }
                if (line.Length > 0 || !any) Flush(false);
            }
            return lines;
        }
    }
}

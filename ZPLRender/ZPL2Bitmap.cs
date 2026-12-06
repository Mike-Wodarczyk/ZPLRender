using MonochromeBitmap;
using System.Reflection;
using System.Text;
using System.Xml;

namespace ZPLRender
{
    public class ZPL2Bitmap
    {
        internal readonly GlobalSettings Settings;

        private static readonly IZPLCommand[] Commands = [.. Assembly.GetExecutingAssembly()
            .GetTypes()
            .Where(type => !type.IsAbstract && typeof(IZPLCommand).IsAssignableFrom(type))
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .Select(type => (IZPLCommand)Activator.CreateInstance(type, nonPublic: true)!)];

        private int CurrentFieldOriginX { get => Settings.CurrentFieldOriginX; set => Settings.CurrentFieldOriginX = value; }
        private int CurrentFieldOriginY { get => Settings.CurrentFieldOriginY; set => Settings.CurrentFieldOriginY = value; }
        private int CurrentFontHeight { get => Settings.CurrentFontHeight; set => Settings.CurrentFontHeight = value; }
        private int CurrentFontWidth { get => Settings.CurrentFontWidth; set => Settings.CurrentFontWidth = value; }
        private string CurrentFont { get => Settings.CurrentFont; set => Settings.CurrentFont = value; }
        private char CurrentFontOrientation { get => Settings.CurrentFontOrientation; set => Settings.CurrentFontOrientation = value; }
        private Dictionary<string, LocalFont> Fonts => Settings.Fonts;
        private FieldBlock? CurrentFieldBlock { get => Settings.CurrentFieldBlock; set => Settings.CurrentFieldBlock = value; }
        private List<string> RecipeErrors => Settings.RecipeErrors;
        private char CurrentBarcodeOrientation { get => Settings.CurrentBarcodeOrientation; set => Settings.CurrentBarcodeOrientation = value; }
        private int CurrentBarcodeHeight { get => Settings.CurrentBarcodeHeight; set => Settings.CurrentBarcodeHeight = value; }
        private bool CurrentUPCPrintInterpretation { get => Settings.CurrentUPCPrintInterpretation; set => Settings.CurrentUPCPrintInterpretation = value; }
        private bool CurrentUPCInterpretationAbove { get => Settings.CurrentUPCInterpretationAbove; set => Settings.CurrentUPCInterpretationAbove = value; }
        private bool CurrentUPCPrintCheckDigit { get => Settings.CurrentUPCPrintCheckDigit; set => Settings.CurrentUPCPrintCheckDigit = value; }
        private bool CurrentEAN13PrintInterpretation { get => Settings.CurrentEAN13PrintInterpretation; set => Settings.CurrentEAN13PrintInterpretation = value; }
        private bool CurrentEAN13InterpretationAbove { get => Settings.CurrentEAN13InterpretationAbove; set => Settings.CurrentEAN13InterpretationAbove = value; }
        private bool CurrentInterleaved2of5PrintInterpretation { get => Settings.CurrentInterleaved2of5PrintInterpretation; set => Settings.CurrentInterleaved2of5PrintInterpretation = value; }
        private bool CurrentInterleaved2of5InterpretationAbove { get => Settings.CurrentInterleaved2of5InterpretationAbove; set => Settings.CurrentInterleaved2of5InterpretationAbove = value; }
        private bool CurrentInterleaved2of5AddCheckDigit { get => Settings.CurrentInterleaved2of5AddCheckDigit; set => Settings.CurrentInterleaved2of5AddCheckDigit = value; }
        private int CurrentInterleaved2of5NarrowWidth { get => Settings.CurrentBarcodeDefaultBarWidth; set => Settings.CurrentBarcodeDefaultBarWidth = value; }
        private double CurrentInterleaved2of5WideRatio { get => Settings.CurrentBarcodeDefaultSpaceRatio; set => Settings.CurrentBarcodeDefaultSpaceRatio = value; }
        private int CurrentInterleaved2of5DefaultHeight { get => Settings.CurrentBarcodeDefaultHeight; set => Settings.CurrentBarcodeDefaultHeight = value; }
        private int CurrentDataMatrixModuleSize { get => Settings.CurrentDataMatrixModuleSize; set => Settings.CurrentDataMatrixModuleSize = value; }
        private int CurrentDataMatrixColumns { get => Settings.CurrentDataMatrixColumns; set => Settings.CurrentDataMatrixColumns = value; }
        private int CurrentDataMatrixRows { get => Settings.CurrentDataMatrixRows; set => Settings.CurrentDataMatrixRows = value; }
        private int CurrentQRModuleSize { get => Settings.CurrentQRModuleSize; set => Settings.CurrentQRModuleSize = value; }
        private char CurrentQRErrorCorrection { get => Settings.CurrentQRErrorCorrection; set => Settings.CurrentQRErrorCorrection = value; }
        private int CurrentQRMask { get => Settings.CurrentQRMask; set => Settings.CurrentQRMask = value; }

        public ZPL2Bitmap()
        {
            Settings = new GlobalSettings { Renderer = this };
        }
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
                bool isTildeCommand = currentChar == Settings.CurrentControlPrefix &&
                    zpl.AsSpan(recipeCharPos).StartsWith(Settings.CurrentControlPrefix + "CF", StringComparison.Ordinal) &&
                    !currentCommand.ToString().StartsWith(Settings.CurrentCommandPrefix + "FD", StringComparison.Ordinal);
                int commandLength = currentCommand.Length;
                while (commandLength > 0 && char.IsWhiteSpace(currentCommand[commandLength - 1]))
                {
                    commandLength--;
                }
                bool isNewPrefix = commandLength == 4 &&
                    currentCommand[0] == Settings.CurrentCommandPrefix &&
                    currentCommand[1] == 'C' &&
                    currentCommand[2] is 'C' or 'T' &&
                    currentChar == currentCommand[3];
                if (currentChar == Settings.CurrentCommandPrefix ||
                    currentChar == Settings.CurrentControlPrefix ||
                    isNewPrefix ||
                    isTildeCommand)
                {
                    if (currentCommand.Length > 0)
                    {
                        string command = currentCommand.ToString();
                        if (!command.StartsWith(Settings.CurrentCommandPrefix + "FD"))
                        {
                            command = command.TrimEnd();
                        }
                        ProcessCommand(command, canvas);
                        currentCommand.Clear();
                    }

                    currentCommand.Append(isTildeCommand ? Settings.CurrentControlPrefix : Settings.CurrentCommandPrefix);
                    recipeCharPos++;
                    continue;
                }
                if (currentChar != '\n' && currentChar != '\r' &&
                    (currentChar != ' ' || currentCommand.Length > 0))
                    currentCommand.Append(currentChar);
                recipeCharPos++;
            }

            if (currentCommand.Length > 0)
            {
                string command = currentCommand.ToString();
                if (!command.StartsWith("^FD"))
                {
                    command = command.TrimEnd();
                }
                ProcessCommand(command, canvas);
            }

            return canvas;
        }


        public bool AnyErrors => RecipeErrors.Count > 0;

        public IEnumerable<string> Errors => RecipeErrors;

        private void ProcessCommand(string cmd, MonoBitmap canvas)
        {
            if (cmd.StartsWith("^FD", StringComparison.Ordinal) &&
                Settings.CurrentFieldHexIndicator is char indicator)
            {
                cmd = DecodeFieldData(cmd, indicator);
                Settings.CurrentFieldHexIndicator = null;
            }

            foreach (IZPLCommand command in Commands)
            {
                if (command.IsMatch(cmd, Settings))
                {
                    command.Execute(canvas, Settings, cmd);
                }
            }
        }

        private static string DecodeFieldData(string command, char indicator)
        {
            StringBuilder decoded = new(command.Length);
            decoded.Append(command, 0, 3);
            for (int i = 3; i < command.Length; i++)
            {
                int high = i + 2 < command.Length ? HexValue(command[i + 1]) : -1;
                int low = i + 2 < command.Length ? HexValue(command[i + 2]) : -1;
                if (command[i] == indicator && high >= 0 && low >= 0)
                {
                    decoded.Append((char)(high * 16 + low));
                    i += 2;
                }
                else
                {
                    decoded.Append(command[i]);
                }
            }

            return decoded.ToString();
        }

        private static int HexValue(char value) => value switch
        {
            >= '0' and <= '9' => value - '0',
            >= 'A' and <= 'F' => value - 'A' + 10,
            >= 'a' and <= 'f' => value - 'a' + 10,
            _ => -1
        };

        internal static void DrawFieldText(MonoBitmap canvas, string command, GlobalSettings settings)
        {
            string text = command[3..];
            if (settings.CurrentFontHeight <= 0 && settings.CurrentFontWidth <= 0)
            {
                settings.RecipeErrors.Add($"Invalid font size for ^FD command: {command}");
                return;
            }

            LocalFont? font = null;
            if (settings.CurrentFont.Length == 1)
            {
                font = GetZebraFont(settings, settings.CurrentFont);
            }

            if (font != null)
            {
                int w = font.IsScalable ? settings.CurrentFontWidth : font.Width;
                int h = font.IsScalable ? settings.CurrentFontHeight : font.Height;
                DrawText(canvas, text, font, settings.CurrentFieldTextOriginX, settings.CurrentFieldTextOriginY,
                    w, h, settings.CurrentFontOrientation,
                    settings.CurrentFieldBlock, settings.CurrentFieldReverse, settings.CurrentLabelReverse,
                    settings.CurrentFieldTextOriginIsBaseline);
            }
        }

        private static LocalFont? GetZebraFont(GlobalSettings settings, string fontName)
        {
            if (!settings.Fonts.TryGetValue(fontName, out LocalFont? font))
            {
                Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"ZPLRender.Zebra_{fontName}.json") ?? throw new Exception($"Embedded resource 'Zebra_{settings.CurrentFont}.json' not found. Ensure it is added to the project as an embedded resource.");
                using var reader = new StreamReader(stream);
                string json = reader.ReadToEnd();
                font = System.Text.Json.JsonSerializer.Deserialize<LocalFont>(json);
                if (font != null)
                {
                    settings.Fonts[fontName] = font;
                }
            }

            return font;
        }

        internal void DrawCode128(MonoBitmap canvas, string data)
        {
            int[] codewords = Code128Barcode.Encode(data);
            int moduleWidth = 2;

            static int getW(char w) => (w - '0');

            int totalWidth = codewords.Sum(codeword =>
                Code128Barcode.Patterns[codeword].Sum(getW) * moduleWidth);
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
                                canvas.FillRect(CurrentFieldOriginX - CurrentBarcodeHeight, CurrentFieldOriginY - position - runWidth,
                                    CurrentBarcodeHeight, runWidth);
                                break;
                        }
                    }
                    position += runWidth;
                    isBar = !isBar;
                }
            }

            if (Settings.CurrentBarcodePrintInterpretationLine)
            {
                Settings.CurrentFont = "0";
                LocalFont? font = GetZebraFont(Settings, "0");
                if (font is null) return;
                switch (CurrentBarcodeOrientation)
                {
                    case 'N':
                        DrawText(canvas,data, font, CurrentFieldOriginX, CurrentFieldOriginY + 22,
                            0, 40, 'N', null, false, false, false);
                        break;
                    case 'R':
                        DrawText(canvas, data, font, CurrentFieldOriginX - 22, CurrentFieldOriginY,
                            0, 40, 'R', null, false, false, false);
                        break;
                    case 'I':
                        DrawText(canvas, data, font, CurrentFieldOriginX, CurrentFieldOriginY - 22,
                            0, 40, 'I', null, false, false, false);
                        break;
                    case 'B':
                        DrawText(canvas, data, font, CurrentFieldOriginX + 22, CurrentFieldOriginY ,
                            0, 40, 'B', null, false, false, false);
                        break;
                }
            }

        }

        internal void DrawUPCA(MonoBitmap canvas, string data)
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
            int barHeight = Settings.CurrentBarcodeHeight + guardExtension * moduleWidth;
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

            int x = CurrentBarcodeOrientation switch
            {
                'R' => CurrentFieldOriginX,
                'I' => CurrentFieldOriginX,
                'B' => CurrentFieldOriginX  - barHeight,
                _ => CurrentFieldOriginX
            };

            int y = CurrentBarcodeOrientation switch
            {
                'R' => CurrentFieldOriginY,
                'I' => CurrentFieldOriginY,
                'B' => CurrentFieldOriginY  - barcode.Height,
                _ => CurrentFieldOriginY
            };

            canvas.Add(barcode, x, y);
        }

        internal void DrawEAN13(MonoBitmap canvas, string data)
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

        internal void DrawInterleaved2of5(MonoBitmap canvas, string data)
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

        internal void DrawDataMatrix(MonoBitmap canvas, string data)
        {
            DataMatrixBarcode.Draw(canvas, data, CurrentDataMatrixModuleSize,
                CurrentDataMatrixColumns, CurrentDataMatrixRows, CurrentFieldOriginX, CurrentFieldOriginY,
                CurrentBarcodeOrientation);
        }

        internal void DrawQRCode(MonoBitmap canvas, string data)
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

        internal void ApplyInlineGraphic(MonoBitmap canvas, int totalBytes, int bytesPerRow, string chars, int magX = 1, int magY = 1)
        {
            int width = bytesPerRow * 8; // may be wider than original image, but padded with 0 on the right.
            int height = totalBytes / bytesPerRow;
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
                        if ( (b & (byte)(1<<
                            (bit
                            )))!= 0)
                        {
                            image.SetPixel(by * 8 + (7-bit), y);
                        }
                    }                    
                }
            }

            if (magX > 1 || magY > 1)
            {
                image = image.Scale(width * magX, height * magY);
            }

            //image = Settings.CurrentFieldOrientation switch
            //{
            //    'R' => image.Rotate(90),
            //    'I' => image.Rotate(180),
            //    'B' => image.Rotate(270),
            //    _ => image
            //};

            if (Settings.CurrentLabelReverse)
            {
                canvas.Xor(image, CurrentFieldOriginX, CurrentFieldOriginY - image.Height+1);  // origin is lower left
            }
            else
            {
                canvas.Add(image, CurrentFieldOriginX, CurrentFieldOriginY - image.Height+1);  // origin is lower left
            }
        }

        private static byte GetByte(string v)
        {
            return (byte)((byte)(HexCharToBits(v[0]) << 4) + (byte)(HexCharToBits(v[1]) ));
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

        private static void DrawText(MonoBitmap canvas, string text, LocalFont font, int currentFieldOriginX, 
            int currentFieldOriginY, int currentFontWidth, int currentFontHeight, 
            char currentFontOrientation, FieldBlock? block = null, bool fieldReverse = false,
            bool labelReverse = false, bool textOriginIsBaseline = false)
        {
            int spaceDistance = 5;

            int stepDistanceX = currentFontWidth > 0 ? currentFontWidth + spaceDistance : font.Width + spaceDistance;
            int textHeight = currentFontHeight > 0 ? currentFontHeight : font.Height + font.Baseline;
            if (block == null || block.Width <= 0)
            {
                int fieldWidth = Math.Max(1, text.Length * stepDistanceX);
                RenderLineOfText(canvas, text, font,
                    currentFieldOriginX, currentFieldOriginY,
                    currentFontWidth, currentFontHeight,
                    currentFontOrientation,
                    0,0,
                    fieldReverse: fieldReverse, labelReverse: labelReverse,
                    textOriginIsBaseline: textOriginIsBaseline);
                return;
            }

            int lineHeight = textHeight + block.LineSpacing;
            double scaleFactor = currentFontWidth > 0 ? currentFontWidth * 1.0 / font.Width : 1.0 * textHeight / font.Height;
            List<(string Text, bool Justifiable)> lines = WrapText(text, block, font, scaleFactor);
            for (int lineIndex = 0; lineIndex < lines.Count; lineIndex++)
            {
                string line = lines[lineIndex].Text;
                int indent = lineIndex > 0 ? 0 : block.HangingIndent;
                int available = Math.Max(0, block.Width - indent);
                int lineWidth = MeasureBitmapText(line, font, scaleFactor);
                int x = indent;
                int extraPerGap = spaceDistance, remainder = 0;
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
                int y = 
                    currentFontOrientation == 'I' ?
                        textOriginIsBaseline ? -1 * lines.Count * lineHeight + (lineIndex ) * lineHeight : 
                            (lines.Count - lineIndex) * lineHeight + block.LineSpacing
                    :                    
                        textOriginIsBaseline ?  -1*lines.Count * lineHeight + (lineIndex + 1) * lineHeight : 
                            (lineIndex) * lineHeight;
                RenderLineOfText(canvas, line, font, 
                    currentFieldOriginX, currentFieldOriginY, 
                    currentFontWidth, currentFontHeight,
                    currentFontOrientation, 
                    x, y, 
                    fieldReverse, labelReverse,
                    advanceMissingSpace: true, textOriginIsBaseline: textOriginIsBaseline);
            }
        }

        private static void RenderLineOfText(MonoBitmap canvas, string text, LocalFont font, 
            int blockOriginX, int blockOriginY, 
            int currentFontWidth, int currentFontHeight,  
            char orientation,
            int textStartPositingInBlockX = 0, int textStartPositionInBlockY = 0, 
            bool fieldReverse = false, bool labelReverse = false,
            bool advanceMissingSpace = false, bool textOriginIsBaseline = false)
        {
            int withinBlockPositionX = textStartPositingInBlockX;
            int withinBlockPositionY = textStartPositionInBlockY;
            for (int i = 0; i < text.Length; i++)
            {
                //if (text[i] == ' ' && (extraPerGap > 0 || remainder > 0))
                //{
                //    positionX += extraPerGap + (remainder > 0 ? 1 : 0);
                //    if (remainder > 0) remainder--;
                //}
                if (text[i] != ' ' || font.Chars.ContainsKey(" "))
                {
                    if (!font.Chars.ContainsKey(text.Substring(i, 1)))
                    {
                        continue;
                    }
                    LocalFont.CharacterData c =  font.Chars[text.Substring(i, 1)];
                    MonoBitmap monoBitmap = font.GetRenderedChar(text.Substring(i, 1));

                    if (currentFontWidth <= 0 && currentFontHeight > 0)
                    {
                        currentFontWidth = font.Width * currentFontHeight / font.Height;
                    }

                    if (currentFontHeight <= 0 && currentFontWidth > 0)
                    {
                        currentFontHeight = font.Height * currentFontWidth / font.Width;
                    }


                    if (currentFontHeight != font.Height || currentFontWidth != font.Width)
                    {
                        int charHeight =  c.Height > 0 ?  currentFontHeight * c.Height / font.Height : currentFontHeight;
                        charHeight = charHeight <= 0 ? 1 : charHeight;
                        int charWidth = c.Width > 0 ? currentFontWidth * c.Width / font.Width : currentFontWidth;
                        charWidth = charWidth <= 0 ? 1 : charWidth;
                        monoBitmap = monoBitmap.Scale(charWidth,charHeight);
                    }

                    int characterWidth = monoBitmap.Width;
                    int yBaselineOffset = textOriginIsBaseline
                        ? -currentFontHeight * c.YOffset / font.Height - currentFontHeight * c.Height / font.Height
                        : 0;

                    int x = orientation switch
                    {
                        'R' => blockOriginX - withinBlockPositionY - yBaselineOffset - currentFontHeight * c.Height / font.Height,
                        'I' => blockOriginX - withinBlockPositionX - monoBitmap.Width,
                        'B' => blockOriginX + withinBlockPositionY + yBaselineOffset  ,
                        _ => blockOriginX + withinBlockPositionX
                    };
                    int y = orientation switch
                    {
                        'R' => blockOriginY + withinBlockPositionX,
                        'I' => blockOriginY + withinBlockPositionY - monoBitmap.Height - yBaselineOffset,
                        'B' => blockOriginY - withinBlockPositionX - monoBitmap.Width, //+ fieldWidth - positionX - monoBitmap.Width,
                        _ => blockOriginY + withinBlockPositionY  + yBaselineOffset
                    };
                    monoBitmap = orientation switch
                    {
                        'R' => monoBitmap.Rotate(90),
                        'I' => monoBitmap.Rotate(180),
                        'B' => monoBitmap.Rotate(270),
                        _ => monoBitmap
                    };
                    if (fieldReverse)
                    {
                        monoBitmap.Invert();
                    }
                    if (labelReverse)
                    {
                        canvas.Xor(monoBitmap, x, y);
                    }
                    else
                    {
                        canvas.Add(monoBitmap, x, y);
                    }

                    int space = c.Space > 0 ? c.Space : font.Space;

                    withinBlockPositionX += characterWidth + (text[i] == ' ' ? 0 : space);
                }
                else if (advanceMissingSpace)
                {
                    int glyphWidth = currentFontWidth > 0 ? currentFontWidth : font.Width * currentFontHeight / font.Height;
                    withinBlockPositionX += glyphWidth ;
                }
            }
        }

        private static int BitmapCharacterAdvance(char character, LocalFont font, double scaleFactor)
        {
            if (font.Chars.TryGetValue(character.ToString(), out LocalFont.CharacterData? data))
            {
                int characterWidth = (int)(scaleFactor * data.Width);
                return characterWidth + (data.Space > 0 ? data.Space : font.Space);
            }
            if (character == ' ')
                return (int)(scaleFactor * font.Space);
            return 0;  // character not found is skipped.
        }

        private static int MeasureBitmapText(string text, LocalFont font, double scaleFactor)
        {
            int width = 0;
            foreach (char character in text)
                width += BitmapCharacterAdvance(character, font, scaleFactor);
            return width;
        }

        private static List<(string Text, bool Justifiable)> WrapText(string text, FieldBlock block, LocalFont font, double scaleFactor)
        {
            List<(string, bool)> lines = [];
            string[] paragraphs = text.Replace("\\&", "\n").Split('\n');
            foreach (string paragraph in paragraphs)
            {
                StringBuilder line = new();
                int lineWidth = 0;
                bool any = false;
                void Flush(bool justifiable)
                {
                    lines.Add((line.ToString(), justifiable));
                    line.Clear();
                    lineWidth = 0;
                    any = true;
                }
                int Available() => Math.Max(0, block.Width - (lines.Count > 0 ? block.HangingIndent : 0));
                foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (line.Length > 0)
                    {
                        int space = BitmapCharacterAdvance(' ', font, scaleFactor);
                        if (lineWidth + space + MeasureBitmapText(word, font, scaleFactor) > Available())
                        {
                            Flush(true);
                            if (lines.Count >= block.MaxLines) return lines;
                        }
                        else
                        {
                            line.Append(' ');
                            lineWidth += space;
                        }
                    }
                    foreach (char character in word)
                    {
                        int advance = BitmapCharacterAdvance(character, font, scaleFactor);
                        if (line.Length > 0 && lineWidth + advance > Available())
                        {
                            Flush(false);
                            if (lines.Count >= block.MaxLines) return lines;
                        }
                        line.Append(character);
                        lineWidth += advance;
                    }
                }
                if (line.Length > 0 || !any) Flush(false);
                if (lines.Count >= block.MaxLines) return lines;
            }
            return lines;
        }
    }
}

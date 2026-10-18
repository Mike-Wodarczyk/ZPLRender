using System.Text;
using MonochromeBitmap;

namespace ZPLRender
{
    internal static class QRCode
    {
        private const string AlphanumericCharacters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";
        private static readonly string[] ReedSolomonBlocks =
        [
            "1,26,19;1,44,34;1,70,55;1,100,80;1,134,108;2,86,68;2,98,78;2,121,97;2,146,116;2,86,68/2,87,69;4,101,81;2,116,92/2,117,93;4,133,107;3,145,115/1,146,116;5,109,87/1,110,88;5,122,98/1,123,99;1,135,107/5,136,108;5,150,120/1,151,121;3,141,113/4,142,114;3,135,107/5,136,108;4,144,116/4,145,117;2,139,111/7,140,112;4,151,121/5,152,122;6,147,117/4,148,118;8,132,106/4,133,107;10,142,114/2,143,115;8,152,122/4,153,123;3,147,117/10,148,118;7,146,116/7,147,117;5,145,115/10,146,116;13,145,115/3,146,116;17,145,115;17,145,115/1,146,116;13,145,115/6,146,116;12,151,121/7,152,122;6,151,121/14,152,122;17,152,122/4,153,123;4,152,122/18,153,123;20,147,117/4,148,118;19,148,118/6,149,119",
            "1,26,16;1,44,28;1,70,44;2,50,32;2,67,43;4,43,27;4,49,31;2,60,38/2,61,39;3,58,36/2,59,37;4,69,43/1,70,44;1,80,50/4,81,51;6,58,36/2,59,37;8,59,37/1,60,38;4,64,40/5,65,41;5,65,41/5,66,42;7,73,45/3,74,46;10,74,46/1,75,47;9,69,43/4,70,44;3,70,44/11,71,45;3,67,41/13,68,42;17,68,42;17,74,46;4,75,47/14,76,48;6,73,45/14,74,46;8,75,47/13,76,48;19,74,46/4,75,47;22,73,45/3,74,46;3,73,45/23,74,46;21,73,45/7,74,46;19,75,47/10,76,48;2,74,46/29,75,47;10,74,46/23,75,47;14,74,46/21,75,47;14,74,46/23,75,47;12,75,47/26,76,48;6,75,47/34,76,48;29,74,46/14,75,47;13,74,46/32,75,47;40,75,47/7,76,48;18,75,47/31,76,48",
            "1,26,13;1,44,22;2,35,17;2,50,24;2,33,15/2,34,16;4,43,19;2,32,14/4,33,15;4,40,18/2,41,19;4,36,16/4,37,17;6,43,19/2,44,20;4,50,22/4,51,23;4,46,20/6,47,21;8,44,20/4,45,21;11,36,16/5,37,17;5,54,24/7,55,25;15,43,19/2,44,20;1,50,22/15,51,23;17,50,22/1,51,23;17,47,21/4,48,22;15,54,24/5,55,25;17,50,22/6,51,23;7,54,24/16,55,25;11,54,24/14,55,25;11,54,24/16,55,25;7,54,24/22,55,25;28,50,22/6,51,23;8,53,23/26,54,24;4,54,24/31,55,25;1,53,23/37,54,24;15,54,24/25,55,25;42,54,24/1,55,25;10,54,24/35,55,25;29,54,24/19,55,25;44,54,24/7,55,25;39,54,24/14,55,25;46,54,24/10,55,25;49,54,24/10,55,25;48,54,24/14,55,25;43,54,24/22,55,25;34,54,24/34,55,25",
            "1,26,9;1,44,16;2,35,13;4,25,9;2,33,11/2,34,12;4,43,15;4,39,13/1,40,14;4,40,14/2,41,15;4,36,12/4,37,13;6,43,15/2,44,16;3,36,12/8,37,13;7,42,14/4,43,15;12,33,11/4,34,12;11,36,12/5,37,13;11,36,12/7,37,13;3,45,15/13,46,16;2,42,14/17,43,15;2,42,14/19,43,15;9,39,13/16,40,14;15,43,15/10,44,16;19,46,16/6,47,17;34,37,13;16,45,15/14,46,16;30,46,16/2,47,17;22,45,15/13,46,16;33,46,16/4,47,17;12,45,15/28,46,16;11,45,15/31,46,16;19,45,15/26,46,16;23,45,15/25,46,16;23,45,15/28,46,16;19,45,15/35,46,16;11,45,15/46,46,16;59,46,16/1,47,17;22,45,15/41,46,16;2,45,15/64,46,16;24,45,15/46,46,16;42,45,15/32,46,16;10,45,15/67,46,16;20,45,15/61,46,16"
        ];

        private static readonly int[][] AlignmentCenters =
        [
            [], [6, 18], [6, 22], [6, 26], [6, 30], [6, 34], [6, 22, 38], [6, 24, 42],
            [6, 26, 46], [6, 28, 50], [6, 30, 54], [6, 32, 58], [6, 34, 62], [6, 26, 46, 66],
            [6, 26, 48, 70], [6, 26, 50, 74], [6, 30, 54, 78], [6, 30, 56, 82], [6, 30, 58, 86],
            [6, 34, 62, 90], [6, 28, 50, 72, 94], [6, 26, 50, 74, 98], [6, 30, 54, 78, 102],
            [6, 28, 54, 80, 106], [6, 32, 58, 84, 110], [6, 30, 58, 86, 114], [6, 34, 62, 90, 118],
            [6, 26, 50, 74, 98, 122], [6, 30, 54, 78, 102, 126], [6, 26, 52, 78, 104, 130],
            [6, 30, 56, 82, 108, 134], [6, 34, 60, 86, 112, 138], [6, 30, 58, 86, 114, 142],
            [6, 34, 62, 90, 118, 146], [6, 30, 54, 78, 102, 126, 150],
            [6, 24, 50, 76, 102, 128, 154], [6, 28, 54, 80, 106, 132, 158],
            [6, 32, 58, 84, 110, 136, 162], [6, 26, 54, 82, 110, 138, 166],
            [6, 30, 58, 86, 114, 142, 170]
        ];

        public static void Draw(MonoBitmap canvas, string fieldData, int moduleSize, char orientation,
            char requestedCorrection, int requestedMask, int originX, int originY)
        {
            (char correction, char mode, string data) = ParseFieldData(fieldData, requestedCorrection);
            bool[,] modules = Encode(data, mode, correction, requestedMask);
            int size = modules.GetLength(0);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (!modules[y, x])
                    {
                        continue;
                    }

                    int transformedX = orientation switch
                    {
                        'R' => size - 1 - y,
                        'I' => size - 1 - x,
                        'B' => y,
                        _ => x
                    };
                    int transformedY = orientation switch
                    {
                        'R' => x,
                        'I' => size - 1 - y,
                        'B' => size - 1 - x,
                        _ => y
                    };
                    long left = (long)originX + (long)transformedX * moduleSize;
                    long top = (long)originY + (long)transformedY * moduleSize;
                    long right = Math.Min(canvas.Width, left + moduleSize);
                    long bottom = Math.Min(canvas.Height, top + moduleSize);
                    left = Math.Max(0, left);
                    top = Math.Max(0, top);
                    if (left < right && top < bottom)
                    {
                        canvas.FillRect((int)left, (int)top, (int)(right - left), (int)(bottom - top));
                    }
                }
            }
        }

        private static (char Correction, char Mode, string Data) ParseFieldData(string fieldData, char defaultCorrection)
        {
            if (fieldData.Length < 3 || fieldData[2] != ',' ||
                !"LMQH".Contains(fieldData[0]) || !"ANB".Contains(fieldData[1]))
            {
                throw new ArgumentException("QR data must start with an error-correction level and mode, such as MA,.");
            }

            char correction = defaultCorrection is 'L' or 'M' or 'Q' or 'H'
                ? defaultCorrection
                : fieldData[0];
            return (correction, fieldData[1], fieldData[3..]);
        }

        private static bool[,] Encode(string data, char mode, char correction, int requestedMask)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(data);
            if (mode == 'A')
            {
                mode = data.All(character => character is >= '0' and <= '9')
                    ? 'N'
                    : data.All(AlphanumericCharacters.Contains) ? 'C' : 'B';
            }
            if (mode == 'N' && data.Any(character => character is < '0' or > '9'))
            {
                throw new ArgumentException("Numeric QR mode accepts only digits.");
            }
            if (mode == 'C' && data.Any(character => !AlphanumericCharacters.Contains(character)))
            {
                throw new ArgumentException("QR alphanumeric mode contains an unsupported character.");
            }

            int correctionIndex = correction switch { 'L' => 0, 'M' => 1, 'Q' => 2, 'H' => 3, _ => -1 };
            if (correctionIndex < 0 || requestedMask is < 0 or > 7)
            {
                throw new ArgumentException("Invalid QR error-correction level or mask.");
            }

            int version = 0;
            int dataCapacity = 0;
            for (int candidate = 1; candidate <= 40; candidate++)
            {
                int capacity = GetBlocks(candidate, correctionIndex).Sum(block => block.DataCodewords) * 8;
                if (GetRequiredBits(data, bytes, mode, candidate) <= capacity)
                {
                    version = candidate;
                    dataCapacity = capacity;
                    break;
                }
            }
            if (version == 0)
            {
                throw new ArgumentException("Data is too long for a QR Model 2 symbol.");
            }

            List<bool> dataBits = EncodeDataBits(data, bytes, mode, version);
            AppendBits(dataBits, 0, Math.Min(4, dataCapacity - dataBits.Count));
            while (dataBits.Count % 8 != 0)
            {
                dataBits.Add(false);
            }

            List<byte> dataCodewords = [];
            for (int i = 0; i < dataBits.Count; i += 8)
            {
                int value = 0;
                for (int j = 0; j < 8; j++)
                {
                    value = (value << 1) | (dataBits[i + j] ? 1 : 0);
                }
                dataCodewords.Add((byte)value);
            }

            int pad = 0;
            while (dataCodewords.Count < dataCapacity / 8)
            {
                dataCodewords.Add(pad++ % 2 == 0 ? (byte)0xEC : (byte)0x11);
            }

            byte[] codewords = AddErrorCorrection(dataCodewords, GetBlocks(version, correctionIndex));
            bool[,] functionModules = new bool[17 + version * 4, 17 + version * 4];
            bool[,] functions = new bool[functionModules.GetLength(0), functionModules.GetLength(1)];
            DrawFunctionPatterns(functionModules, functions, version);
            bool[,]? best = null;
            int firstMask = requestedMask == 7 ? 0 : requestedMask;
            int lastMask = requestedMask == 7 ? 7 : requestedMask;
            int bestPenalty = int.MaxValue;
            for (int mask = firstMask; mask <= lastMask; mask++)
            {
                bool[,] candidate = (bool[,])functionModules.Clone();
                DrawCodewords(candidate, functions, codewords, mask);
                DrawFormatBits(candidate, correction, mask);
                int penalty = GetPenalty(candidate);
                if (penalty < bestPenalty)
                {
                    best = candidate;
                    bestPenalty = penalty;
                }
            }
            return best!;
        }

        private static int GetRequiredBits(string data, byte[] bytes, char mode, int version)
        {
            int count = mode switch { 'N' or 'C' => data.Length, _ => bytes.Length };
            int countBits = mode switch
            {
                'N' => version < 10 ? 10 : version < 27 ? 12 : 14,
                'C' => version < 10 ? 9 : version < 27 ? 11 : 13,
                _ => version < 10 ? 8 : 16
            };
            int contentBits = mode switch
            {
                'N' => count / 3 * 10 + (count % 3 == 1 ? 4 : count % 3 == 2 ? 7 : 0),
                'C' => count / 2 * 11 + count % 2 * 6,
                _ => count * 8
            };
            return 4 + countBits + contentBits;
        }

        private static List<bool> EncodeDataBits(string data, byte[] bytes, char mode, int version)
        {
            List<bool> bits = [];
            int modeBits = mode switch { 'N' => 1, 'C' => 2, _ => 4 };
            AppendBits(bits, modeBits, 4);
            int count = mode switch { 'N' or 'C' => data.Length, _ => bytes.Length };
            int countBits = mode switch
            {
                'N' => version < 10 ? 10 : version < 27 ? 12 : 14,
                'C' => version < 10 ? 9 : version < 27 ? 11 : 13,
                _ => version < 10 ? 8 : 16
            };
            AppendBits(bits, count, countBits);

            if (mode == 'N')
            {
                for (int index = 0; index < data.Length; index += 3)
                {
                    int length = Math.Min(3, data.Length - index);
                    AppendBits(bits, int.Parse(data.Substring(index, length)), length == 3 ? 10 : length == 2 ? 7 : 4);
                }
            }
            else if (mode == 'C')
            {
                for (int index = 0; index < data.Length; index += 2)
                {
                    int first = AlphanumericCharacters.IndexOf(data[index]);
                    if (index + 1 < data.Length)
                    {
                        int second = AlphanumericCharacters.IndexOf(data[index + 1]);
                        AppendBits(bits, first * 45 + second, 11);
                    }
                    else
                    {
                        AppendBits(bits, first, 6);
                    }
                }
            }
            else
            {
                foreach (byte value in bytes)
                {
                    AppendBits(bits, value, 8);
                }
            }
            return bits;
        }

        private static void AppendBits(List<bool> bits, int value, int count)
        {
            for (int i = count - 1; i >= 0; i--)
            {
                bits.Add(((value >> i) & 1) != 0);
            }
        }

        private static List<(int TotalCodewords, int DataCodewords)> GetBlocks(int version, int correctionIndex)
        {
            string encoded = ReedSolomonBlocks[correctionIndex].Split(';')[version - 1];
            List<(int TotalCodewords, int DataCodewords)> blocks = [];
            foreach (string group in encoded.Split('/'))
            {
                int[] values = group.Split(',').Select(int.Parse).ToArray();
                for (int i = 0; i < values[0]; i++)
                {
                    blocks.Add((values[1], values[2]));
                }
            }
            return blocks;
        }

        private static byte[] AddErrorCorrection(List<byte> data, List<(int TotalCodewords, int DataCodewords)> blocks)
        {
            int eccLength = blocks[0].TotalCodewords - blocks[0].DataCodewords;
            int[] generator = BuildGenerator(eccLength);
            List<byte[]> dataBlocks = [];
            List<byte[]> eccBlocks = [];
            int offset = 0;
            foreach ((int totalCodewords, int dataCodewords) in blocks)
            {
                byte[] block = data.Skip(offset).Take(dataCodewords).ToArray();
                offset += dataCodewords;
                dataBlocks.Add(block);
                eccBlocks.Add(Remainder(block, generator));
            }

            List<byte> result = [];
            for (int i = 0; i < dataBlocks.Max(block => block.Length); i++)
            {
                foreach (byte[] block in dataBlocks)
                {
                    if (i < block.Length)
                    {
                        result.Add(block[i]);
                    }
                }
            }
            for (int i = 0; i < eccLength; i++)
            {
                foreach (byte[] block in eccBlocks)
                {
                    result.Add(block[i]);
                }
            }
            return result.ToArray();
        }

        private static int[] BuildGenerator(int degree)
        {
            int[] result = [1];
            int root = 1;
            for (int i = 0; i < degree; i++)
            {
                int[] next = new int[result.Length + 1];
                for (int j = 0; j < result.Length; j++)
                {
                    next[j] ^= result[j];
                    next[j + 1] ^= Multiply(result[j], root);
                }
                result = next;
                root = Multiply(root, 2);
            }
            return result;
        }

        private static byte[] Remainder(byte[] data, int[] generator)
        {
            int[] result = new int[generator.Length - 1];
            foreach (byte value in data)
            {
                int factor = value ^ result[0];
                Array.Copy(result, 1, result, 0, result.Length - 1);
                result[^1] = 0;
                for (int i = 0; i < result.Length; i++)
                {
                    result[i] ^= Multiply(generator[i + 1], factor);
                }
            }
            return result.Select(value => (byte)value).ToArray();
        }

        private static int Multiply(int left, int right)
        {
            int product = 0;
            while (right != 0)
            {
                if ((right & 1) != 0)
                {
                    product ^= left;
                }
                right >>= 1;
                left <<= 1;
                if ((left & 0x100) != 0)
                {
                    left ^= 0x11D;
                }
            }
            return product;
        }

        private static void DrawFunctionPatterns(bool[,] modules, bool[,] functions, int version)
        {
            int size = modules.GetLength(0);
            DrawFinder(modules, functions, 0, 0);
            DrawFinder(modules, functions, size - 7, 0);
            DrawFinder(modules, functions, 0, size - 7);

            for (int i = 8; i < size - 8; i++)
            {
                SetFunction(modules, functions, 6, i, i % 2 == 0);
                SetFunction(modules, functions, i, 6, i % 2 == 0);
            }

            foreach (int centerY in AlignmentCenters[version - 1])
            {
                foreach (int centerX in AlignmentCenters[version - 1])
                {
                    if ((centerX == 6 || centerX == size - 7) && centerY == 6 ||
                        centerX == 6 && centerY == size - 7)
                    {
                        continue;
                    }
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            SetFunction(modules, functions, centerX + dx, centerY + dy,
                                Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
                        }
                    }
                }
            }

            for (int i = 0; i < 6; i++)
            {
                SetFunction(modules, functions, 8, i, false);
                SetFunction(modules, functions, i, 8, false);
            }
            SetFunction(modules, functions, 8, 7, false);
            SetFunction(modules, functions, 8, 8, false);
            SetFunction(modules, functions, 7, 8, false);
            for (int i = 0; i < 8; i++)
            {
                SetFunction(modules, functions, size - 1 - i, 8, false);
                SetFunction(modules, functions, 8, size - 1 - i, false);
            }

            if (version >= 7)
            {
                int remainder = GetBchRemainder(version << 12, 0x1F25);
                int bits = (version << 12) | remainder;
                for (int i = 0; i < 18; i++)
                {
                    bool bit = ((bits >> i) & 1) != 0;
                    int a = size - 11 + i % 3;
                    int b = i / 3;
                    SetFunction(modules, functions, a, b, bit);
                    SetFunction(modules, functions, b, a, bit);
                }
            }
            SetFunction(modules, functions, 8, size - 8, true);
        }

        private static void DrawFinder(bool[,] modules, bool[,] functions, int left, int top)
        {
            for (int dy = -1; dy <= 7; dy++)
            {
                for (int dx = -1; dx <= 7; dx++)
                {
                    bool inFinder = dx is >= 0 and <= 6 && dy is >= 0 and <= 6;
                    bool dark = inFinder &&
                        (dx == 0 || dx == 6 || dy == 0 || dy == 6 ||
                         (dx is >= 2 and <= 4 && dy is >= 2 and <= 4));
                    SetFunction(modules, functions, left + dx, top + dy, dark);
                }
            }
        }

        private static void SetFunction(bool[,] modules, bool[,] functions, int x, int y, bool dark)
        {
            if (x >= 0 && y >= 0 && x < modules.GetLength(0) && y < modules.GetLength(1))
            {
                modules[y, x] = dark;
                functions[y, x] = true;
            }
        }

        private static void DrawCodewords(bool[,] modules, bool[,] functions, byte[] codewords, int mask)
        {
            int size = modules.GetLength(0);
            int bitIndex = 0;
            for (int right = size - 1; right >= 1; right -= 2)
            {
                if (right == 6)
                {
                    right--;
                }
                for (int vertical = 0; vertical < size; vertical++)
                {
                    int y = ((right + 1) & 2) == 0 ? size - 1 - vertical : vertical;
                    for (int offset = 0; offset < 2; offset++)
                    {
                        int x = right - offset;
                        if (!functions[y, x])
                        {
                            bool bit = bitIndex < codewords.Length * 8 &&
                                ((codewords[bitIndex >> 3] >> (7 - (bitIndex & 7))) & 1) != 0;
                            modules[y, x] = bit ^ IsMasked(mask, x, y);
                            bitIndex++;
                        }
                    }
                }
            }
        }

        private static bool IsMasked(int mask, int x, int y) => mask switch
        {
            0 => (x + y) % 2 == 0,
            1 => y % 2 == 0,
            2 => x % 3 == 0,
            3 => (x + y) % 3 == 0,
            4 => (x / 3 + y / 2) % 2 == 0,
            5 => x * y % 2 + x * y % 3 == 0,
            6 => (x * y % 2 + x * y % 3) % 2 == 0,
            _ => ((x + y) % 2 + x * y % 3) % 2 == 0
        };

        private static void DrawFormatBits(bool[,] modules, char correction, int mask)
        {
            int size = modules.GetLength(0);
            int correctionBits = correction switch { 'L' => 1, 'M' => 0, 'Q' => 3, _ => 2 };
            int data = (correctionBits << 3) | mask;
            int bits = ((data << 10) | GetBchRemainder(data << 10, 0x537)) ^ 0x5412;
            for (int i = 0; i <= 5; i++)
            {
                modules[i, 8] = ((bits >> i) & 1) != 0;
            }
            modules[7, 8] = ((bits >> 6) & 1) != 0;
            modules[8, 8] = ((bits >> 7) & 1) != 0;
            modules[8, 7] = ((bits >> 8) & 1) != 0;
            for (int i = 9; i < 15; i++)
            {
                modules[8, 14 - i] = ((bits >> i) & 1) != 0;
            }
            for (int i = 0; i < 8; i++)
            {
                modules[8, size - 1 - i] = ((bits >> i) & 1) != 0;
            }
            for (int i = 8; i < 15; i++)
            {
                modules[size - 15 + i, 8] = ((bits >> i) & 1) != 0;
            }
            modules[size - 8, 8] = true;
        }

        private static int GetBchRemainder(int value, int polynomial)
        {
            int degree = 31 - System.Numerics.BitOperations.LeadingZeroCount((uint)polynomial);
            while (value != 0 && 31 - System.Numerics.BitOperations.LeadingZeroCount((uint)value) >= degree)
            {
                value ^= polynomial << (31 - System.Numerics.BitOperations.LeadingZeroCount((uint)value) - degree);
            }
            return value;
        }

        private static int GetPenalty(bool[,] modules)
        {
            int size = modules.GetLength(0);
            int penalty = 0;
            for (int line = 0; line < size * 2; line++)
            {
                bool previous = false;
                int run = 0;
                int pattern = 0;
                for (int i = 0; i < size; i++)
                {
                    bool dark = line < size ? modules[line, i] : modules[i, line - size];
                    pattern = ((pattern << 1) | (dark ? 1 : 0)) & 0x7FF;
                    run = dark == previous ? run + 1 : 1;
                    if (run == 5)
                    {
                        penalty += 3;
                    }
                    else if (run > 5)
                    {
                        penalty++;
                    }
                    previous = dark;
                    if (i >= 10 && (pattern == 0x05D || pattern == 0x5D0))
                    {
                        penalty += 40;
                    }
                }
            }

            for (int y = 0; y < size - 1; y++)
            {
                for (int x = 0; x < size - 1; x++)
                {
                    bool color = modules[y, x];
                    if (modules[y, x + 1] == color && modules[y + 1, x] == color &&
                        modules[y + 1, x + 1] == color)
                    {
                        penalty += 3;
                    }
                }
            }

            int darkCount = 0;
            foreach (bool module in modules)
            {
                if (module)
                {
                    darkCount++;
                }
            }
            penalty += Math.Abs(darkCount * 20 - size * size * 10) / (size * size) * 10;
            return penalty;
        }
    }
}

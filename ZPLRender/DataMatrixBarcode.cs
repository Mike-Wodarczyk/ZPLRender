using MonochromeBitmap;

namespace ZPLRender
{
    internal static class DataMatrixBarcode
    {
        private sealed record Symbol(int DataCodewords, int ErrorCodewords, int RegionWidth, int RegionHeight,
            int HorizontalRegions, int VerticalRegions, int BlockDataCodewords, int BlockErrorCodewords)
        {
            public int Width => HorizontalRegions * (RegionWidth + 2);
            public int Height => VerticalRegions * (RegionHeight + 2);
            public int DataWidth => HorizontalRegions * RegionWidth;
            public int DataHeight => VerticalRegions * RegionHeight;
            public int BlockCount => (DataCodewords + BlockDataCodewords - 1) / BlockDataCodewords;
        }

        private static readonly Symbol[] Symbols =
        [
            new(3, 5, 8, 8, 1, 1, 3, 5),
            new(5, 7, 10, 10, 1, 1, 5, 7),
            new(8, 10, 12, 12, 1, 1, 8, 10),
            new(12, 12, 14, 14, 1, 1, 12, 12),
            new(18, 14, 16, 16, 1, 1, 18, 14),
            new(22, 18, 18, 18, 1, 1, 22, 18),
            new(30, 20, 20, 20, 1, 1, 30, 20),
            new(36, 24, 22, 22, 1, 1, 36, 24),
            new(44, 28, 24, 24, 1, 1, 44, 28),
            new(62, 36, 14, 14, 2, 2, 62, 36),
            new(86, 42, 16, 16, 2, 2, 86, 42),
            new(114, 48, 18, 18, 2, 2, 114, 48),
            new(144, 56, 20, 20, 2, 2, 144, 56),
            new(174, 68, 22, 22, 2, 2, 174, 68),
            new(204, 84, 24, 24, 2, 2, 102, 42),
            new(280, 112, 14, 14, 4, 4, 140, 56),
            new(368, 144, 16, 16, 4, 4, 92, 36),
            new(456, 192, 18, 18, 4, 4, 114, 48),
            new(576, 224, 20, 20, 4, 4, 144, 56),
            new(696, 272, 22, 22, 4, 4, 174, 68),
            new(816, 336, 24, 24, 4, 4, 136, 56),
            new(1050, 408, 18, 18, 6, 6, 175, 68),
            new(1304, 496, 20, 20, 6, 6, 163, 62),
            new(1558, 620, 22, 22, 6, 6, 156, 62),
            new(5, 7, 16, 6, 1, 1, 5, 7),
            new(10, 11, 14, 6, 2, 1, 10, 11),
            new(16, 14, 24, 10, 1, 1, 16, 14),
            new(22, 18, 16, 10, 2, 1, 22, 18),
            new(32, 24, 16, 14, 2, 1, 32, 24),
            new(49, 28, 22, 14, 2, 1, 49, 28)
        ];

        public static void Draw(MonoBitmap canvas, string data, int moduleSize, int columns, int rows,
            int originX, int originY, char orientation)
        {
            List<int> dataCodewords = EncodeAscii(data);
            Symbol? symbol = columns > 0 && rows > 0
                ? Symbols.FirstOrDefault(candidate => candidate.Width == columns && candidate.Height == rows)
                : Symbols.Where(candidate => candidate.Width == candidate.Height)
                    .OrderBy(candidate => candidate.DataCodewords)
                    .FirstOrDefault(candidate => candidate.DataCodewords >= dataCodewords.Count);

            if (symbol == null)
            {
                throw new ArgumentException("Data does not fit the requested Data Matrix symbol size.");
            }
            if (dataCodewords.Count > symbol.DataCodewords)
            {
                throw new ArgumentException("Data does not fit the requested Data Matrix symbol size.");
            }

            PadData(dataCodewords, symbol.DataCodewords);
            int[] codewords = AddErrorCorrection(dataCodewords, symbol);
            bool[,] modules = Place(codewords, symbol);

            for (int y = 0; y < symbol.Height; y++)
            {
                for (int x = 0; x < symbol.Width; x++)
                {
                    if (!modules[y, x])
                    {
                        continue;
                    }

                    int transformedX = orientation switch
                    {
                        'R' => symbol.Height - 1 - y,
                        'I' => symbol.Width - 1 - x,
                        'B' => y,
                        _ => x
                    };
                    int transformedY = orientation switch
                    {
                        'R' => x,
                        'I' => symbol.Height - 1 - y,
                        'B' => symbol.Width - 1 - x,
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

        private static List<int> EncodeAscii(string data)
        {
            List<int> codewords = [];
            for (int i = 0; i < data.Length; i++)
            {
                int value = data[i];
                if (value > 255)
                {
                    throw new ArgumentException("Data Matrix supports only Latin-1 characters.");
                }

                if (value is >= '0' and <= '9' && i + 1 < data.Length &&
                    data[i + 1] is >= '0' and <= '9')
                {
                    codewords.Add((value - '0') * 10 + data[++i] - '0' + 130);
                }
                else if (value > 127)
                {
                    codewords.Add(235);
                    codewords.Add(value - 127);
                }
                else
                {
                    codewords.Add(value + 1);
                }
            }
            return codewords;
        }

        private static void PadData(List<int> data, int capacity)
        {
            if (data.Count < capacity)
            {
                data.Add(129);
            }
            while (data.Count < capacity)
            {
                int position = data.Count + 1;
                int randomized = 129 + ((149 * position) % 253) + 1;
                data.Add(randomized <= 254 ? randomized : randomized - 254);
            }
        }

        private static int[] AddErrorCorrection(List<int> data, Symbol symbol)
        {
            int[] result = new int[symbol.DataCodewords + symbol.ErrorCodewords];
            data.CopyTo(result);
            int blockCount = symbol.BlockCount;
            int[] generator = BuildGenerator(symbol.BlockErrorCodewords);

            for (int block = 0; block < blockCount; block++)
            {
                List<int> blockData = [];
                for (int index = block; index < data.Count; index += blockCount)
                {
                    blockData.Add(data[index]);
                }

                int[] remainder = new int[symbol.BlockErrorCodewords];
                foreach (int codeword in blockData)
                {
                    int factor = codeword ^ remainder[0];
                    for (int i = 0; i < remainder.Length - 1; i++)
                    {
                        remainder[i] = remainder[i + 1] ^ Multiply(factor, generator[i + 1]);
                    }
                    remainder[^1] = Multiply(factor, generator[^1]);
                }

                for (int i = 0; i < remainder.Length; i++)
                {
                    result[symbol.DataCodewords + block + i * blockCount] = remainder[i];
                }
            }
            return result;
        }

        private static int[] BuildGenerator(int degree)
        {
            int[] polynomial = [1];
            int root = 1;
            for (int i = 0; i < degree; i++)
            {
                root = Multiply(root, 2);
                int[] next = new int[polynomial.Length + 1];
                for (int j = 0; j < polynomial.Length; j++)
                {
                    next[j] ^= polynomial[j];
                    next[j + 1] ^= Multiply(polynomial[j], root);
                }
                polynomial = next;
            }
            return polynomial;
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
                    left ^= 0x12D;
                }
            }
            return product;
        }

        private static bool[,] Place(int[] codewords, Symbol symbol)
        {
            bool[,] data = new bool[symbol.DataHeight, symbol.DataWidth];
            bool[,] placed = new bool[symbol.DataHeight, symbol.DataWidth];
            int position = 0;
            int row = 4;
            int column = 0;

            do
            {
                if (row == symbol.DataHeight && column == 0)
                {
                    Corner1(data, placed, symbol, codewords[position++]);
                }
                if (row == symbol.DataHeight - 2 && column == 0 && symbol.DataWidth % 4 != 0)
                {
                    Corner2(data, placed, symbol, codewords[position++]);
                }
                if (row == symbol.DataHeight - 2 && column == 0 && symbol.DataWidth % 8 == 4)
                {
                    Corner3(data, placed, symbol, codewords[position++]);
                }
                if (row == symbol.DataHeight + 4 && column == 2 && symbol.DataWidth % 8 == 0)
                {
                    Corner4(data, placed, symbol, codewords[position++]);
                }

                do
                {
                    if (row < symbol.DataHeight && column >= 0 && !placed[row, column])
                    {
                        Utah(data, placed, symbol, row, column, codewords[position++]);
                    }
                    row -= 2;
                    column += 2;
                } while (row >= 0 && column < symbol.DataWidth);
                row++;
                column += 3;

                do
                {
                    if (row >= 0 && column < symbol.DataWidth && !placed[row, column])
                    {
                        Utah(data, placed, symbol, row, column, codewords[position++]);
                    }
                    row += 2;
                    column -= 2;
                } while (row < symbol.DataHeight && column >= 0);
                row += 3;
                column++;
            } while (row < symbol.DataHeight || column < symbol.DataWidth);

            if (!placed[symbol.DataHeight - 1, symbol.DataWidth - 1])
            {
                data[symbol.DataHeight - 1, symbol.DataWidth - 1] = true;
                data[symbol.DataHeight - 2, symbol.DataWidth - 2] = true;
            }

            bool[,] matrix = new bool[symbol.Height, symbol.Width];
            for (int regionY = 0; regionY < symbol.VerticalRegions; regionY++)
            {
                for (int regionX = 0; regionX < symbol.HorizontalRegions; regionX++)
                {
                    int originX = regionX * (symbol.RegionWidth + 2);
                    int originY = regionY * (symbol.RegionHeight + 2);
                    for (int x = 0; x < symbol.RegionWidth + 2; x++)
                    {
                        matrix[originY, originX + x] = x % 2 == 0;
                        matrix[originY + symbol.RegionHeight + 1, originX + x] = true;
                    }
                    for (int y = 0; y < symbol.RegionHeight + 2; y++)
                    {
                        matrix[originY + y, originX] = true;
                        matrix[originY + y, originX + symbol.RegionWidth + 1] = y % 2 == 1;
                    }
                    for (int y = 0; y < symbol.RegionHeight; y++)
                    {
                        for (int x = 0; x < symbol.RegionWidth; x++)
                        {
                            matrix[originY + y + 1, originX + x + 1] =
                                data[regionY * symbol.RegionHeight + y, regionX * symbol.RegionWidth + x];
                        }
                    }
                }
            }
            return matrix;
        }

        private static void Module(bool[,] data, bool[,] placed, Symbol symbol, int row, int column, int value, int bit)
        {
            if (row < 0)
            {
                row += symbol.DataHeight;
                column += 4 - ((symbol.DataHeight + 4) % 8);
            }
            if (column < 0)
            {
                column += symbol.DataWidth;
                row += 4 - ((symbol.DataWidth + 4) % 8);
            }
            data[row, column] = (value & (1 << (8 - bit))) != 0;
            placed[row, column] = true;
        }

        private static void Utah(bool[,] data, bool[,] placed, Symbol symbol, int row, int column, int value)
        {
            Module(data, placed, symbol, row - 2, column - 2, value, 1);
            Module(data, placed, symbol, row - 2, column - 1, value, 2);
            Module(data, placed, symbol, row - 1, column - 2, value, 3);
            Module(data, placed, symbol, row - 1, column - 1, value, 4);
            Module(data, placed, symbol, row - 1, column, value, 5);
            Module(data, placed, symbol, row, column - 2, value, 6);
            Module(data, placed, symbol, row, column - 1, value, 7);
            Module(data, placed, symbol, row, column, value, 8);
        }

        private static void Corner1(bool[,] d, bool[,] p, Symbol s, int v)
        {
            Module(d, p, s, s.DataHeight - 1, 0, v, 1);
            Module(d, p, s, s.DataHeight - 1, 1, v, 2);
            Module(d, p, s, s.DataHeight - 1, 2, v, 3);
            Module(d, p, s, 0, s.DataWidth - 2, v, 4);
            Module(d, p, s, 0, s.DataWidth - 1, v, 5);
            Module(d, p, s, 1, s.DataWidth - 1, v, 6);
            Module(d, p, s, 2, s.DataWidth - 1, v, 7);
            Module(d, p, s, 3, s.DataWidth - 1, v, 8);
        }

        private static void Corner2(bool[,] d, bool[,] p, Symbol s, int v)
        {
            Module(d, p, s, s.DataHeight - 3, 0, v, 1);
            Module(d, p, s, s.DataHeight - 2, 0, v, 2);
            Module(d, p, s, s.DataHeight - 1, 0, v, 3);
            Module(d, p, s, 0, s.DataWidth - 4, v, 4);
            Module(d, p, s, 0, s.DataWidth - 3, v, 5);
            Module(d, p, s, 0, s.DataWidth - 2, v, 6);
            Module(d, p, s, 0, s.DataWidth - 1, v, 7);
            Module(d, p, s, 1, s.DataWidth - 1, v, 8);
        }

        private static void Corner3(bool[,] d, bool[,] p, Symbol s, int v)
        {
            Module(d, p, s, s.DataHeight - 3, 0, v, 1);
            Module(d, p, s, s.DataHeight - 2, 0, v, 2);
            Module(d, p, s, s.DataHeight - 1, 0, v, 3);
            Module(d, p, s, 0, s.DataWidth - 2, v, 4);
            Module(d, p, s, 0, s.DataWidth - 1, v, 5);
            Module(d, p, s, 1, s.DataWidth - 1, v, 6);
            Module(d, p, s, 2, s.DataWidth - 1, v, 7);
            Module(d, p, s, 3, s.DataWidth - 1, v, 8);
        }

        private static void Corner4(bool[,] d, bool[,] p, Symbol s, int v)
        {
            Module(d, p, s, s.DataHeight - 1, 0, v, 1);
            Module(d, p, s, s.DataHeight - 1, s.DataWidth - 1, v, 2);
            Module(d, p, s, 0, s.DataWidth - 3, v, 3);
            Module(d, p, s, 0, s.DataWidth - 2, v, 4);
            Module(d, p, s, 0, s.DataWidth - 1, v, 5);
            Module(d, p, s, 1, s.DataWidth - 3, v, 6);
            Module(d, p, s, 1, s.DataWidth - 2, v, 7);
            Module(d, p, s, 1, s.DataWidth - 1, v, 8);
        }
    }
}

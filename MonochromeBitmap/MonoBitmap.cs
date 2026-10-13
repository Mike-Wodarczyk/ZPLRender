using System.Text;

namespace MonochromeBitmap
{
    public class MonoBitmap
    {
        private readonly int _width;
        private readonly int _height;
        private readonly int _wordsPerRow;
        private readonly ulong[] _data;

        public int Width => _width;
        public int Height => _height;

        public MonoBitmap(int width, int height)
        {
            if (width <= 0) throw new System.ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new System.ArgumentOutOfRangeException(nameof(height));

            _width = width;
            _height = height;
            _wordsPerRow = (width + 63) >> 6; // divide by 64
            _data = new ulong[_wordsPerRow * _height];
        }

        // XOR this bitmap with another bitmap. The other bitmap is placed with its top-left at (offsetX, offsetY)
        // Pixels in the overlapping region are xor'd (this = this ^ other). Non-overlapping areas are untouched.
        public void Xor(MonoBitmap other, int offsetX = 0, int offsetY = 0)
        {
            if (other == null) throw new System.ArgumentNullException(nameof(other));

            int destX0 = System.Math.Max(0, offsetX);
            int destY0 = System.Math.Max(0, offsetY);
            int destX1 = System.Math.Min(_width, offsetX + other.Width);
            int destY1 = System.Math.Min(_height, offsetY + other.Height);
            if (destX0 >= destX1 || destY0 >= destY1) return;

            for (int y = destY0; y < destY1; y++)
            {
                int sy = y - offsetY;
                for (int x = destX0; x < destX1; x++)
                {
                    int sx = x - offsetX;
                    bool v = GetPixelBool(x, y) ^ other.GetPixelBool(sx, sy);
                    SetPixel(x, y, v);
                }
            }
        }

        public void Subtract(MonoBitmap other, int offsetX = 0, int offsetY = 0)
        {
            if (other == null) throw new System.ArgumentNullException(nameof(other));

            int destX0 = System.Math.Max(0, offsetX);
            int destY0 = System.Math.Max(0, offsetY);
            int destX1 = System.Math.Min(_width, offsetX + other.Width);
            int destY1 = System.Math.Min(_height, offsetY + other.Height);
            if (destX0 >= destX1 || destY0 >= destY1) return;

            for (int y = destY0; y < destY1; y++)
            {
                int sy = y - offsetY;
                for (int x = destX0; x < destX1; x++)
                {
                    int sx = x - offsetX;
                    bool v = GetPixelBool(x, y) && !other.GetPixelBool(sx, sy);
                    SetPixel(x, y, v);
                }
            }
        }

        public void Add(MonoBitmap other, int offsetX = 0, int offsetY = 0)
        {
            if (other == null) throw new System.ArgumentNullException(nameof(other));

            int destX0 = System.Math.Max(0, offsetX);
            int destY0 = System.Math.Max(0, offsetY);
            int destX1 = System.Math.Min(_width, offsetX + other.Width);
            int destY1 = System.Math.Min(_height, offsetY + other.Height);
            if (destX0 >= destX1 || destY0 >= destY1) return;

            for (int y = destY0; y < destY1; y++)
            {
                int sy = y - offsetY;
                for (int x = destX0; x < destX1; x++)
                {
                    int sx = x - offsetX;
                    // bool v = GetPixelBool(x, y) || other.GetPixelBool(sx, sy);
                    SetPixel(x, y, other.GetPixelBool(sx, sy));
                }
            }
        }



        // Write bitmap as a 1-bit-per-pixel BMP file to the given path.
        // Produces a standard Windows BMP with a 2-color palette (white, black).
        public void Save(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) throw new System.ArgumentNullException(nameof(filePath));


            using (var fs = System.IO.File.Open(filePath, System.IO.FileMode.Create, System.IO.FileAccess.Write, System.IO.FileShare.None))
                WriteToStream(fs);
        }

        private void WriteToStream(FileStream fs)
        {
            using (var bw = new System.IO.BinaryWriter(fs))
            {
                int rowBytes = (_width + 7) / 8;
                int paddedRowBytes = (rowBytes + 3) & ~3; // pad to 4-byte boundary
                int imageSize = paddedRowBytes * _height;

                int paletteSize = 2 * 4; // 2 entries, 4 bytes each (RGBQUAD)
                int offBits = 14 + 40 + paletteSize;
                int fileSize = offBits + imageSize;

                // BITMAPFILEHEADER (14 bytes)
                bw.Write((ushort)0x4D42); // 'BM'
                bw.Write((uint)fileSize);
                bw.Write((ushort)0);
                bw.Write((ushort)0);
                bw.Write((uint)offBits);

                // BITMAPINFOHEADER (40 bytes)
                bw.Write((uint)40); // biSize
                bw.Write((int)_width); // biWidth
                bw.Write((int)_height); // biHeight (positive => bottom-up)
                bw.Write((ushort)1); // biPlanes
                bw.Write((ushort)1); // biBitCount = 1
                bw.Write((uint)0); // biCompression = BI_RGB
                bw.Write((uint)imageSize); // biSizeImage
                bw.Write((int)3780); // biXPelsPerMeter (~96 DPI)
                bw.Write((int)3780); // biYPelsPerMeter
                bw.Write((uint)2); // biClrUsed
                bw.Write((uint)0); // biClrImportant

                // Color table: index 0 = white (background), index 1 = black (foreground)
                // Each entry: B, G, R, Reserved
                bw.Write((byte)255); bw.Write((byte)255); bw.Write((byte)255); bw.Write((byte)0);
                bw.Write((byte)0); bw.Write((byte)0); bw.Write((byte)0); bw.Write((byte)0);

                // Pixel data: rows bottom-up
                byte[] row = new byte[paddedRowBytes];
                for (int rowIdx = _height - 1; rowIdx >= 0; rowIdx--)
                {
                    System.Array.Clear(row, 0, row.Length);
                    int bytePos = 0;
                    byte current = 0;
                    int bitInByte = 7; // MSB first

                    for (int x = 0; x < _width; x++)
                    {
                    bool pixel = GetPixelBool(x, rowIdx);
                        if (pixel)
                        {
                            current |= (byte)(1 << bitInByte);
                        }

                        bitInByte--;
                        if (bitInByte < 0)
                        {
                            row[bytePos++] = current;
                            current = 0;
                            bitInByte = 7;
                        }
                    }

                    if (bitInByte != 7)
                    {
                        row[bytePos++] = current;
                    }

                    // remaining bytes (if any) are already zero due to Array.Clear
                    bw.Write(row, 0, row.Length);
                }
            }
        }

        // Draw a single-pixel-wide vertical line starting at (x,y) with the given length.
        // Length is number of pixels; if length <= 0 nothing is drawn. The line is clipped to the bitmap.
        public void DrawVerticalLine(int x, int y, int length, bool on)
        {
            if (length <= 0) return;
            if ((uint)x >= (uint)_width) return; // x out of bounds

            int y0 = y;
            int y1 = y + length; // exclusive

            int sy = System.Math.Max(0, y0);
            int ey = System.Math.Min(_height, y1);
            if (sy >= ey) return;

            int wordIndex = x >> 6;
            int bit = x & 63;
            ulong mask = 1UL << bit;

            for (int row = sy; row < ey; row++)
            {
                int idx = row * _wordsPerRow + wordIndex;
                if (on) _data[idx] |= mask; else _data[idx] &= ~mask;
            }
        }

        // Draw a single-pixel-high horizontal line starting at (x,y) with the given length.
        // Length is number of pixels; if length <= 0 nothing is drawn. The line is clipped to the bitmap.
        public void DrawHorizontalLine(int x, int y, int length, bool on=true)
        {
            if (length <= 0) return;
            if ((uint)y >= (uint)_height) return;

            int x0 = x;
            int x1 = x + length; // exclusive

            int sx = System.Math.Max(0, x0);
            int ex = System.Math.Min(_width, x1);
            if (sx >= ex) return;

            int startBit = sx;
            int endBit = ex; // exclusive
            int startWord = startBit >> 6;
            int endWord = (endBit - 1) >> 6;
            int rowOffset = y * _wordsPerRow;

            if (startWord == endWord)
            {
                int s = startBit & 63;
                int e = (endBit - 1) & 63;
                ulong mask = MaskBetween(s, e);
                int idx = rowOffset + startWord;
                if (on) _data[idx] |= mask; else _data[idx] &= ~mask;
                return;
            }

            // first partial word
            int s0 = startBit & 63;
            if (s0 != 0)
            {
                ulong mask = MaskBetween(s0, 63);
                int idx = rowOffset + startWord;
                if (on) _data[idx] |= mask; else _data[idx] &= ~mask;
                startWord++;
            }

            // full words
            for (int w = startWord; w <= endWord - 1; w++)
            {
                int idx = rowOffset + w;
                _data[idx] = on ? ~0UL : 0UL;
            }

            // last partial
            int e0 = (endBit - 1) & 63;
            ulong lastMask = MaskBetween(0, e0);
            int lastIdx = rowOffset + endWord;
            if (on) _data[lastIdx] |= lastMask; else _data[lastIdx] &= ~lastMask;
        }

        // Indexer: get/set pixel at (x,y). True = on, False = off
        public bool this[int x, int y]
        {
            get => GetPixelBool(x, y);
            set => SetPixel(x, y, value);
        }

        // Boolean pixel accessor (low-level)
        public bool GetPixelBool(int x, int y)
        {
            CheckBounds(x, y);
            int idx = (y * _wordsPerRow) + (x >> 6);
            int bit = x & 63;
            return (_data[idx] & (1UL << bit)) != 0UL;
        }

        // Color pixel accessor for compatibility with tests (Black = on, White = off)
        public bool GetPixel(int x, int y)
        {
            return GetPixelBool(x, y);
        }

        public void SetPixel(int x, int y, bool on=true)
        {
            CheckBounds(x, y);
            int idx = (y * _wordsPerRow) + (x >> 6);
            int bit = x & 63;
            ulong mask = 1UL << bit;
            if (on) _data[idx] |= mask; else _data[idx] &= ~mask;
        }

        public void ClearPixel(int x, int y)
        {
            SetPixel(x, y, false);
        }
        public void ClearAll()
        {
            System.Array.Clear(_data, 0, _data.Length);
        }

        public void InvertPixel(int x, int y)
        {
            CheckBounds(x, y);
            int idx = (y * _wordsPerRow) + (x >> 6);
            int bit = x & 63;
            ulong mask = 1UL << bit;
            _data[idx] ^= mask;
        }

        public void Invert()
        {
            for (int i = 0; i < _data.Length; i++)
                _data[i] = ~_data[i];
        }

        public void Mirror()
        {
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width / 2; x++)
                {
                    int oppositeX = _width - 1 - x;
                    bool left = GetPixelBool(x, y);
                    bool right = GetPixelBool(oppositeX, y);
                    SetPixel(x, y, right);
                    SetPixel(oppositeX, y, left);
                }
            }
        }

        public void FillRect(int x, int y, int width, int height, bool on=true)
        {
            if (width <= 0 || height <= 0) return;
            // Clip to bitmap
            int x0 = System.Math.Max(0, x);
            int y0 = System.Math.Max(0, y);
            int x1 = System.Math.Min(_width, x + width);
            int y1 = System.Math.Min(_height, y + height);
            if (x0 >= x1 || y0 >= y1) return;

            for (int row = y0; row < y1; row++)
            {
                int startBit = x0;
                int endBit = x1; // exclusive
                int startWord = startBit >> 6;
                int endWord = (endBit - 1) >> 6;
                int rowOffset = row * _wordsPerRow;

                if (startWord == endWord)
                {
                    int s = startBit & 63;
                    int e = (endBit - 1) & 63;
                    ulong mask = MaskBetween(s, e);
                    int idx = rowOffset + startWord;
                    if (on) _data[idx] |= mask; else _data[idx] &= ~mask;
                }
                else
                {
                    // first partial
                    int s = startBit & 63;
                    if (s != 0)
                    {
                        ulong mask = MaskBetween(s, 63);
                        int idx = rowOffset + startWord;
                        if (on) _data[idx] |= mask; else _data[idx] &= ~mask;
                        startWord++;
                    }

                    // middle full words
                    for (int w = startWord; w <= endWord - 1; w++)
                    {
                        int idx = rowOffset + w;
                        _data[idx] = on ? ~0UL : 0UL;
                    }

                    // last partial
                    int e = (endBit - 1) & 63;
                    ulong lastMask = MaskBetween(0, e);
                    int lastIdx = rowOffset + endWord;
                    if (on) _data[lastIdx] |= lastMask; else _data[lastIdx] &= ~lastMask;
                }
            }
        }

        // Blit source bitmap onto this bitmap at destination offset (destX,destY). Overwrites.
        public void Blit(MonoBitmap src, int destX, int destY)
        {
            if (src == null) throw new System.ArgumentNullException(nameof(src));
            // Simple per-pixel copy (safe). Could be optimized.
            for (int y = 0; y < src.Height; y++)
            {
                int ty = destY + y;
                if (ty < 0 || ty >= _height) continue;
                for (int x = 0; x < src.Width; x++)
                {
                    int tx = destX + x;
                    if (tx < 0 || tx >= _width) continue;
                    SetPixel(tx, ty, src.GetPixelBool(x, y));
                }
            }
        }

        // Returns number of set bits in the bitmap
        public long CountSetBits()
        {
            long sum = 0;
            for (int i = 0; i < _data.Length; i++) sum += System.Numerics.BitOperations.PopCount(_data[i]);
            return sum;
        }

        // Create a deep copy of this MonoBitmap
        public MonoBitmap Clone()
        {
            var copy = new MonoBitmap(_width, _height);
            System.Array.Copy(_data, 0, copy._data, 0, _data.Length);
            return copy;
        }

        // Write PNG to a stream using only the PNG specification (no external libs).
        // Produces an 8-bit grayscale PNG where set pixels are black (0) and clear pixels are white (255).
        public void WritePngStream(System.IO.Stream stream)
        {
            if (stream == null) throw new System.ArgumentNullException(nameof(stream));

            using var bw = new System.IO.BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);

            // PNG signature
            bw.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });

            // IHDR
            byte[] ihdr = new byte[13];
            WriteInt32BigEndian(ihdr, 0, _width);
            WriteInt32BigEndian(ihdr, 4, _height);
            ihdr[8] = 8; // bit depth
            ihdr[9] = 0; // color type = grayscale
            ihdr[10] = 0; // compression
            ihdr[11] = 0; // filter
            ihdr[12] = 0; // interlace
            WriteChunk(bw, "IHDR", ihdr);

            // Prepare raw image data (filter byte + pixels per row)
            int stride = _width + 1;
            byte[] raw = new byte[stride * _height];
            for (int y = 0; y < _height; y++)
            {
                int off = y * stride;
                raw[off] = 0; // filter type 0 (None)
                for (int x = 0; x < _width; x++)
                {
                    raw[off + 1 + x] = GetPixelBool(x, y) ? (byte)0 : (byte)255;
                }
            }

            // Build zlib stream with uncompressed DEFLATE blocks (stored blocks)
            using var ms = new System.IO.MemoryStream();
            // zlib header CMF/FLG: 0x78 0x01 (deflate, 32K window, no compression)
            ms.WriteByte(0x78);
            ms.WriteByte(0x01);

            int pos = 0;
            while (pos < raw.Length)
            {
                int chunk = System.Math.Min(65535, raw.Length - pos);
                bool last = (pos + chunk) >= raw.Length;
                byte header = (byte)(last ? 1 : 0); // BFINAL in low bit, BTYPE=00
                ms.WriteByte(header);
                // LEN and NLEN little-endian
                ms.WriteByte((byte)(chunk & 0xFF));
                ms.WriteByte((byte)((chunk >> 8) & 0xFF));
                int nlen = (~chunk) & 0xFFFF;
                ms.WriteByte((byte)(nlen & 0xFF));
                ms.WriteByte((byte)((nlen >> 8) & 0xFF));
                ms.Write(raw, pos, chunk);
                pos += chunk;
            }

            // Adler-32 of uncompressed data
            uint adler = Adler32(raw, 0, raw.Length);
            WriteInt32BigEndian(ms, (int)adler);

            byte[] zlib = ms.ToArray();

            // IDAT chunk
            WriteChunk(bw, "IDAT", zlib);

            // IEND
            WriteChunk(bw, "IEND", Array.Empty<byte>());
        }

        public void SavePng(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) throw new System.ArgumentNullException(nameof(filePath));
            using var fs = System.IO.File.Open(filePath, System.IO.FileMode.Create, System.IO.FileAccess.Write, System.IO.FileShare.None);
            WritePngStream(fs);
        }

        private static void WriteInt32BigEndian(byte[] buf, int offset, int value)
        {
            buf[offset] = (byte)((value >> 24) & 0xFF);
            buf[offset + 1] = (byte)((value >> 16) & 0xFF);
            buf[offset + 2] = (byte)((value >> 8) & 0xFF);
            buf[offset + 3] = (byte)(value & 0xFF);
        }

        private static void WriteInt32BigEndian(System.IO.Stream s, int value)
        {
            s.WriteByte((byte)((value >> 24) & 0xFF));
            s.WriteByte((byte)((value >> 16) & 0xFF));
            s.WriteByte((byte)((value >> 8) & 0xFF));
            s.WriteByte((byte)(value & 0xFF));
        }

        private static void WriteChunk(System.IO.BinaryWriter bw, string type, byte[] data)
        {
            WriteInt32BigEndian(bw.BaseStream, data.Length);
            var typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
            bw.Write(typeBytes);
            if (data.Length > 0) bw.Write(data);
            // CRC over type+data
            byte[] crcBuf = new byte[typeBytes.Length + data.Length];
            System.Array.Copy(typeBytes, 0, crcBuf, 0, typeBytes.Length);
            if (data.Length > 0) System.Array.Copy(data, 0, crcBuf, typeBytes.Length, data.Length);
            uint crc = Crc32(crcBuf, 0, crcBuf.Length);
            WriteInt32BigEndian(bw.BaseStream, (int)crc);
        }

        // Adler-32 checksum
        private static uint Adler32(byte[] buf, int offset, int length)
        {
            const uint MOD = 65521;
            uint a = 1;
            uint b = 0;
            for (int i = 0; i < length; i++)
            {
                a += (uint)buf[offset + i];
                if (a >= MOD) a -= MOD;
                b += a;
                if (b >= MOD) b -= MOD;
            }
            return (b << 16) | a;
        }

        // CRC32 (IEEE 802.3) using polynomial 0xEDB88320
        private static readonly uint[] _crcTable = CreateCrcTable();

        private static uint[] CreateCrcTable()
        {
            uint[] table = new uint[256];
            for (uint i = 0; i < 256; i++)
            {
                uint c = i;
                for (int j = 0; j < 8; j++)
                {
                    if ((c & 1) != 0) c = 0xEDB88320u ^ (c >> 1);
                    else c >>= 1;
                }
                table[i] = c;
            }
            return table;
        }

        private static uint Crc32(byte[] buf, int offset, int length)
        {
            uint c = 0xFFFFFFFFu;
            for (int i = 0; i < length; i++)
            {
                c = _crcTable[(c ^ buf[offset + i]) & 0xFF] ^ (c >> 8);
            }
            return c ^ 0xFFFFFFFFu;
        }

        private static ulong MaskBetween(int startBitInclusive, int endBitInclusive)
        {
            // startBitInclusive and endBitInclusive are in [0,63] and start <= end
            // Example: start=2 end=4 => bits 2,3,4 => mask = ((1UL << (end-start+1)) -1) << start
            int len = endBitInclusive - startBitInclusive + 1;
            if (len == 64) return ~0UL;
            return (((1UL << len) - 1UL) << startBitInclusive);
        }

        private void CheckBounds(int x, int y)
        {
            if ((uint)x >= (uint)_width) throw new System.ArgumentOutOfRangeException(nameof(x));
            if ((uint)y >= (uint)_height) throw new System.ArgumentOutOfRangeException(nameof(y));
        }



        public static MonoBitmap ReadBmpFromFile(string file)
        {
            if (string.IsNullOrEmpty(file)) throw new System.ArgumentNullException(nameof(file));
            if (!System.IO.File.Exists(file)) throw new System.IO.FileNotFoundException("File not found", file);
            using var fs = System.IO.File.OpenRead(file);
            return ReadBmpFromStream(fs);
        }


        // Minimal BMP reader for the specific BMP format produced by MonoBitmap.Save: 1bpp BI_RGB with 2-color palette.
        public static MonoBitmap ReadBmpFromStream(Stream s)
        {
            using var br = new BinaryReader(s, Encoding.UTF8, leaveOpen: true);
            // BITMAPFILEHEADER
            ushort bfType = br.ReadUInt16(); // 'BM'
            if (bfType != 0x4D42) throw new InvalidDataException("Not a BMP file");
            _ = br.ReadUInt32(); // file size
            _ = br.ReadUInt16(); // reserved1
            _ = br.ReadUInt16(); // reserved2
            uint bfOffBits = br.ReadUInt32();

            // BITMAPINFOHEADER
            uint biSize = br.ReadUInt32();
            if (biSize < 40) throw new InvalidDataException("Unsupported BMP header");
            int width = br.ReadInt32();
            int height = br.ReadInt32();
            ushort planes = br.ReadUInt16();
            ushort bitCount = br.ReadUInt16();
            uint compression = br.ReadUInt32();
            uint sizeImage = br.ReadUInt32();
            _ = br.ReadInt32(); // xpels
            _ = br.ReadInt32(); // ypels
            _ = br.ReadUInt32(); // clrUsed
            _ = br.ReadUInt32(); // clrImportant

            if (bitCount != 1) throw new InvalidDataException("Only 1bpp BMP supported");
            if (compression != 0) throw new InvalidDataException("Only uncompressed BMP supported");

            // Move to palette (assume 2 entries) then pixel data
            long paletteSize = bfOffBits - 14 - biSize;
            if (paletteSize > 0) br.ReadBytes((int)paletteSize);

            int absHeight = Math.Abs(height);
            var bmp = new MonoBitmap(width, absHeight);

            int rowBytes = (width + 7) / 8;
            int paddedRowBytes = (rowBytes + 3) & ~3;

            // BMP stores rows bottom-up when height positive
            bool bottomUp = height > 0;

            ConsumeExtendedBitmapInfoHeader(br, biSize);

            for (int row = 0; row < absHeight; row++)
            {
                int targetRow = bottomUp ? (absHeight - 1 - row) : row;
                byte[] rowData = br.ReadBytes(paddedRowBytes);
                for (int bx = 0; bx < rowBytes; bx++)
                {
                    byte b = rowData[bx];
                    for (int bit = 0; bit < 8; bit++)
                    {
                        int x = bx * 8 + bit;
                        if (x >= width) break;
                        bool pixel = ((b >> (7 - bit)) & 1) != 0;
                        if (pixel) bmp.SetPixel(x, targetRow, true);
                    }
                }
            }

            return bmp;
        }

        // For BMP readers that parse a BITMAPINFOHEADER, call this after reading the standard
        // 40-byte structure so palette/pixel reads stay aligned when biSize is larger than 40.
        private static void ConsumeExtendedBitmapInfoHeader(BinaryReader br, uint biSize)
        {
            if (br == null) throw new ArgumentNullException(nameof(br));
            if (biSize < 40) throw new InvalidDataException("Unsupported BMP header");

            const uint bitmapInfoHeaderSize = 40;
            if (biSize > bitmapInfoHeaderSize)
            {
                int remaining = checked((int)(biSize - bitmapInfoHeaderSize));
                if (br.ReadBytes(remaining).Length != remaining)
                {
                    throw new EndOfStreamException("Unexpected end of stream while reading extended BMP header.");
                }
            }
        }

        public MonoBitmap Scale(int newWidth, int newHeight)
        {
            if (newWidth <= 0 || newHeight <= 0) throw new System.ArgumentOutOfRangeException("New dimensions must be positive");
            var scaled = new MonoBitmap(newWidth, newHeight);
            for (int y = 0; y < newHeight; y++)
            {
                int srcY = y * _height / newHeight;
                for (int x = 0; x < newWidth; x++)
                {
                    int srcX = x * _width / newWidth;
                    bool pixel = GetPixelBool(srcX, srcY);
                    scaled.SetPixel(x, y, pixel);
                }
            }
            // Replace current bitmap data with scaled data
            return scaled;
        }

        public MonoBitmap Rotate(int degrees)
        {
            if (degrees is not (90 or 180 or 270))
                throw new System.ArgumentOutOfRangeException(nameof(degrees), "Rotation must be 90, 180, or 270 degrees.");

            bool quarterTurn = degrees is 90 or 270;
            var rotated = new MonoBitmap(quarterTurn ? _height : _width, quarterTurn ? _width : _height);

            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    if (!GetPixelBool(x, y)) continue;

                    (int rotatedX, int rotatedY) = degrees switch
                    {
                        90 => (_height - 1 - y, x),
                        180 => (_width - 1 - x, _height - 1 - y),
                        270 => (y, _width - 1 - x),
                        _ => throw new System.ArgumentOutOfRangeException(nameof(degrees))
                    };
                    rotated.SetPixel(rotatedX, rotatedY);
                }
            }

            return rotated;
        }

    }
}

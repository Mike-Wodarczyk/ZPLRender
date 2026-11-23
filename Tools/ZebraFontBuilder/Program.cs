using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;
using System.Text;
using System.Text.Json;
namespace ZebraFontBuilder
{
    internal class GlyphEntry
    {
        required public string Code { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int XOffset { get; set; }
        public int YOffset { get; set; }
        public required byte[] Data { get; set; }

        public string[] BytesAsText()
        {
            List<string> strings = [];
            var sb = new StringBuilder();            
            for(int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int byteIndex = y * ((Width + 7) / 8) + (x / 8);
                    int bitIndex = 7 - (x % 8);
                    bool isSet = (Data[byteIndex] & (1 << bitIndex)) != 0;
                    sb.Append(isSet ? '1' : '0');
                }
                strings.Add(sb.ToString());
                sb.Clear();
            }           
            return [.. strings];
        }
    }

    internal static class Program
    {
        // Defaults
        private const string DefaultPng = "ZPLRender.Test/Assets/Zebra_0.png";
        private const string OutputFntSample = "ZPLRender.Test/Assets/Zebra_0.fnt";
        private const string OutputJsonSample = "ZPLRender.Test/Assets/Zebra_0.json";
        private const int StartAscii = 32; // map first glyph to ASCII 32 by default


        private const string charOrder = @"A B C D E F G H I J K L M N O P Q R S T U V W X Y Z
            a b c d e f g h i j k l m n o p q r s t u v w x y z
0 1 2 3 4 5 6 7 8 9 ! @ # $ % & * ( ) { } [ ] : "" ; ' < > , . ? / | - + _ = ^ \ ` ~";



        private static void Main(string[] args)
        {
            if (args.Length is > 2)
            {
                Console.Error.WriteLine("Usage:\n  ZebraFontBuilder [input.png [output.json]]");
                Environment.ExitCode = 2;
                return;
            }

            List<string> suffixes = args.Length == 0
                ? ["0", "B", "D", "E", "F", "G", "H", "P", "Q", "R", "S", "T", "U", "V", "CON000", "CON001"]
                : [InferSuffix(args[0])];

            Dictionary<string, string> missingCodes = new()
            {
                { "H" ,  "a b c d e f g h i j k l m n o p q r s t u v w x y z" },
                {"R", "-" }
            };

            foreach (string suffix in suffixes) {

                string repoRoot = FindRepoRoot();
                string pngPath = args.Length > 0
                    ? Path.GetFullPath(args[0])
                    : Path.Combine(repoRoot, DefaultPng.Replace("/", Path.DirectorySeparatorChar.ToString()));
                if (args.Length == 0)
                {
                    pngPath = pngPath.Replace("_0", "_" + suffix);
                }
                string OutputFnt = args.Length > 0
                    ? Path.ChangeExtension(Path.GetFullPath(args.Length > 1 ? args[1] : OutputJsonSample), ".fnt")
                    : Path.Combine(repoRoot, OutputFntSample.Replace("_0", "_" + suffix).Replace("/", Path.DirectorySeparatorChar.ToString()));
                string OutputJson = args.Length > 1
                    ? Path.GetFullPath(args[1])
                    : args.Length > 0
                        ? Path.ChangeExtension(pngPath, ".json")
                        : Path.Combine(repoRoot, OutputJsonSample.Replace("_0", "_" + suffix).Replace("/", Path.DirectorySeparatorChar.ToString()));

                if (!File.Exists(pngPath))
                {
                    Console.Error.WriteLine($"Input PNG not found: {pngPath}");
                    return;
                }

                using var bmp = new Bitmap(pngPath);
                var mono = Binarize(bmp);

                var rows = DetectRows(mono);
                var glyphs = new List<GlyphEntry>();
                var characterGaps = new List<int>();
                string[] codes = [.. charOrder.Split([' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Where(c =>  !missingCodes.ContainsKey(suffix) || !missingCodes[suffix].Contains(c))];
                int code = 0;
                foreach (var row in rows)
                {
                    int breakGap = suffix switch
                    {
                        "P" => 3,
                        "Q" => 3,
                        _ => 8
                    };
                    var segments = SegmentRow(mono, row,breakGap);
                        for (int i = 1; i < segments.Count; i++)
                    {
                        characterGaps.Add(segments[i].left - segments[i - 1].right - 1);
                    }

                    // compute baseline in row: bottommost pixel index across segments
                    List<(int left, int right)> nonDescenders = [];
                    for (int i = 0; i < segments.Count; i++)
                    {
                        var seg = segments[i];
                        string s = code + i < codes.Length ? codes[code + i] : "^";
                        if ("gjpqyQ@${}()[];\\/|_".Contains(s)) continue; // descender
                        nonDescenders.Add(seg);
                    }

                    int rowBaseline = ComputeRowBaseline(mono, row, nonDescenders);

                    foreach (var seg in segments)
                    {
                        if (code < codes.Length)
                        {
                            var g = ExtractGlyph(mono, seg, row, rowBaseline, codes[code]);
                            glyphs.Add(g);
                            code++;
                        }
                    }
                }

                int spaceWidth = Median(characterGaps);
                int space = characterGaps.Count > 0 ? characterGaps.Min() : 0;
                if (spaceWidth > 0)
                {
                    int maxGlyphHeight = glyphs.Max(g => g.Height);
                    glyphs.Add(new GlyphEntry
                    {
                        Code = " ",
                        Width = spaceWidth,
                        Height = maxGlyphHeight,
                        Data = new byte[((spaceWidth + 7) / 8) * maxGlyphHeight]
                    });
                }

                Directory.CreateDirectory(Path.GetDirectoryName(OutputFnt) ?? ".");
                using (var fs = File.Open(OutputFnt, FileMode.Create, FileAccess.Write))
                using (var bw = new BinaryWriter(fs))
                {
                    // Header
                    bw.Write(System.Text.Encoding.ASCII.GetBytes("ZEBRAFNT1")); // 8 bytes
                    bw.Write((int)glyphs.Count);
                    bw.Write((int)StartAscii);

                    foreach (var g in glyphs)
                    {
                        bw.Write((byte)Encoding.ASCII.GetBytes(g.Code)[0]);
                        bw.Write((byte)g.Width);
                        bw.Write((byte)g.Height);
                        bw.Write((sbyte)g.XOffset);
                        bw.Write((sbyte)g.YOffset);
                        bw.Write((int)g.Data.Length);
                        bw.Write(g.Data);
                    }
                }

                // Write JSON manifest
                int maxWidth = glyphs.Where(g => g.Code != " ").Max(g => g.Width);
                int maxHeight = glyphs.Max(g => g.Height);

                var manifest = new
                {
                    isScalable = suffix == "0",
                    width = maxWidth,
                    height = maxHeight,
                    baseline = 0,
                    space,
                    chars = glyphs.ToDictionary(g => g.Code, g => new
                    {
                        code = g.Code,
                        width = g.Width,
                        height = g.Height,
                        xOffset = g.XOffset,
                        yOffset = g.YOffset,
                        x = g.X,
                        y = g.Y,
                        bytes = g.BytesAsText()
                    })
                }; ;
                Directory.CreateDirectory(Path.GetDirectoryName(OutputJson) ?? ".");
                File.WriteAllText(OutputJson, JsonSerializer.Serialize(manifest, JsonSerializerOptions));

                Console.WriteLine($"Wrote {OutputFnt} ({glyphs.Count} glyphs) and {OutputJson}");
            }
        }

        static readonly JsonSerializerOptions JsonSerializerOptions = new() { WriteIndented = true,
           };

        private static string InferSuffix(string pngPath)
        {
            string name = Path.GetFileNameWithoutExtension(pngPath);
            int separator = name.LastIndexOf('_');
            return separator >= 0 && separator + 1 < name.Length
                ? name[(separator + 1)..]
                : "0";
        }

        private static string FindRepoRoot()
        {
            // crude: assume working directory is repo root under bin/... so walk up until .git or solution file
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; i < 8; i++)
            {
                if (dir == null) break;
                if (dir.GetFiles("ZPLRender.slnx").Length != 0 || dir.GetDirectories(".git").Length != 0) return dir.FullName;
                dir = dir.Parent;
            }
            return AppContext.BaseDirectory;
        }

        private static int Median(List<int> values)
        {
            if (values.Count == 0) return 0;
            int[] sorted = [.. values.Order()];
            int middle = sorted.Length / 2;
            return sorted.Length % 2 == 0
                ? (sorted[middle - 1] + sorted[middle]) / 2
                : sorted[middle];
        }

        private static bool[,] Binarize(Bitmap bmp)
        {
            int w = bmp.Width;
            int h = bmp.Height;
            var outp = new bool[h, w];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var c = bmp.GetPixel(x, y);
                    int lum = (int)(0.299 * c.R + 0.587 * c.G + 0.114 * c.B);
                    outp[y, x] = lum < 128; // black pixel true
                }
            }
            return outp;
        }

        private static List<(int top, int bottom)> DetectRows(bool[,] mono)
        {
            int h = mono.GetLength(0);
            //int w = mono.GetLength(1);
            var rows = new List<(int, int)>();
            int y = 0;
            while (y < h)
            {
                // find next non-empty row
                while (y < h && IsRowEmpty(mono, y)) y++;
                if (y >= h) break;
                int top = y;
                while (y < h && !IsRowEmpty(mono, y)) y++;
                int bottom = y - 1;
                rows.Add((top, bottom));
            }
            return rows;
        }

        private static bool IsRowEmpty(bool[,] mono, int y)
        {
            int w = mono.GetLength(1);
            for (int x = 0; x < w; x++) if (mono[y, x]) return false;
            return true;
        }

        private static List<(int left, int right)> SegmentRow(bool[,] mono, (int top, int bottom) row, int breakSize)
        {
            int w = mono.GetLength(1);
            var segments = new List<(int, int)>();
            int x = 0;
            while (x < w)
            {
                // find next non-empty column slice within row
                while (x < w && IsColEmptyInRow(mono, x, row)) x++;
                if (x >= w) break;
                int left = x;

                bool areColsNotEmpty(int col)
                {
                    for (int i = 0; i < breakSize; i++)
                    {
                        if (col + i >= w) return false;
                        if (!IsColEmptyInRow(mono, col + i, row)) return true;
                    }
                    return false;
                }

                while ( (x+breakSize) < w && 
                   areColsNotEmpty(x)
                    ) x++;
                int right = x - 1;
                segments.Add((left, right));
            }
            return segments;
        }

        private static bool IsColEmptyInRow(bool[,] mono, int x, (int top, int bottom) row)
        {
            for (int y = row.top; y <= row.bottom; y++) if (mono[y, x]) return false;
            return true;
        }

        private static int ComputeRowBaseline(bool[,] mono, (int top, int bottom) row, List<(int left, int right)> segments)
        {
            //int baseline = row.top; // default
            int maxBottom = int.MinValue;
            foreach (var seg in segments)
            {                
                int bottommost = FindBottommostInSegment(mono, row, seg);
                if (bottommost > maxBottom) maxBottom = bottommost;
            }
            if (maxBottom == int.MinValue) return row.bottom; // no pixels? use bottom
            return maxBottom;
        }

        private static int FindBottommostInSegment(bool[,] mono, (int top, int bottom) row, (int left, int right) seg)
        {
            for (int y = row.bottom; y >= row.top; y--)
            {
                for (int x = seg.left; x <= seg.right; x++) if (mono[y, x]) return y;
            }
            return int.MinValue;
        }

        private static GlyphEntry ExtractGlyph(bool[,] mono, (int left, int right) seg, (int top, int bottom) row, int rowBaseline, string code)
        {
            // find glyph bounding box within seg (trim top/bottom white)
            int top = row.top; int bottom = row.bottom;
            // trim top
            int glyphTop = top;
            for (int y = top; y <= bottom; y++)
            {
                bool any = false;
                for (int x = seg.left; x <= seg.right; x++) if (mono[y, x]) { any = true; break; }
                if (any) { glyphTop = y; break; }
            }
            // trim bottom
            int glyphBottom = bottom;
            for (int y = bottom; y >= glyphTop; y--)
            {
                bool any = false;
                for (int x = seg.left; x <= seg.right; x++) if (mono[y, x]) { any = true; break; }
                if (any) { glyphBottom = y; break; }
            }

            int width = seg.right - seg.left + 1;
            int height = glyphBottom - glyphTop + 1;
            if (height <= 0) height = 1;

            // pack bits MSB-left per row
            int bytesPerRow = (width + 7) / 8;
            var data = new byte[bytesPerRow * height];
            for (int y = 0; y < height; y++)
            {
                for (int bx = 0; bx < bytesPerRow; bx++)
                {
                    byte b = 0;
                    for (int bit = 0; bit < 8; bit++)
                    {
                        int x = seg.left + bx * 8 + bit;
                        int yy = glyphTop + y;
                        if (x <= seg.right && yy <= row.bottom && mono[yy, x])
                        {
                            b |= (byte)(1 << (7 - bit));
                        }
                    }
                    data[y * bytesPerRow + bx] = b;
                }
            }

            // compute yOffset such that baseline aligns: yOffset = rowBaseline - glyphBottom
            int yOffset = rowBaseline - glyphBottom;
            var g = new GlyphEntry
            {
                Code = code,
                X = seg.left,
                Y = glyphTop,
                Width = width,
                Height = height,
                XOffset = 0,
                YOffset = yOffset,
                Data = data
            };
            return g;
        }
    }
}

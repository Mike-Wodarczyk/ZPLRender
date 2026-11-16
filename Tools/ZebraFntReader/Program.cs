using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace ZebraFntReader
{
    internal static class Program
    {

        readonly static JsonSerializerOptions JsonSerializerOptions = new() { WriteIndented = true };


        private static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.Error.WriteLine("Usage:\n  ZebraFntReader tojson <in.fnt> <out.json>\n  ZebraFntReader fromjson <in.json> <out.fnt>\n  ZebraFntReader <in.fnt>  (prints human-readable)");
                return 2;
            }

            try
            {
                var cmd = args[0].ToLowerInvariant();
                if (cmd == "tojson")
                {
                    if (args.Length < 3) { Console.Error.WriteLine("tojson requires input and output"); return 2; }
                    var inPath = args[1];
                    var outPath = args[2];
                    using var fs = File.OpenRead(inPath);
                    using var br = new BinaryReader(fs);
                    var doc = ReadFnt(br);
                    var jsonDoc = ToJsonDocument(doc);
                    var json = System.Text.Json.JsonSerializer.Serialize(jsonDoc, JsonSerializerOptions);
                    File.WriteAllText(outPath, json);
                    Console.WriteLine($"Wrote JSON to {outPath}");
                    return 0;
                }
                else if (cmd == "fromjson")
                {
                    if (args.Length < 3) { Console.Error.WriteLine("fromjson requires input json and output fnt"); return 2; }
                    var inJson = args[1];
                    var outFnt = args[2];
                    var text = File.ReadAllText(inJson);
                    var jsonDoc = System.Text.Json.JsonSerializer.Deserialize<JsonDocument>(text);
                    if (jsonDoc == null) { Console.Error.WriteLine("Invalid JSON"); return 1; }
                    WriteFntFromJson(jsonDoc, outFnt);
                    Console.WriteLine($"Wrote FNT to {outFnt}");
                    return 0;
                }
                else
                {
                    // treat as input fnt, print human readable
                    var path = args[0];
                    using var fs = File.OpenRead(path);
                    using var br = new BinaryReader(fs);
                    var doc = ReadFnt(br);
                    PrintDocument(doc);
                    return 0;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("Error: " + ex.Message);
                Console.Error.WriteLine("Error: " + ex.StackTrace);
                return 1;
            }
        }

        private static void PrintDocument(FontDocument doc)
        {
            Console.Out.WriteLine($"Magic: {doc.Magic}");
            Console.Out.WriteLine($"StartAscii: {doc.StartAscii}");
            Console.Out.WriteLine();
            if (doc.Glyphs is null)
            {
                Console.Out.WriteLine("No glyphs");
                return;
            }
            foreach (var g in doc.Glyphs)
            {
                string ch = (g.Code >= 32 && g.Code <= 126) ? ((char)g.Code).ToString() : "";
                Console.Out.WriteLine($"Code={g.Code} {(string.IsNullOrEmpty(ch) ? "" : $"('{ch}')")} Width={g.Width} Height={g.Height} XOffset={g.XOffset} YOffset={g.YOffset} DataLength={g.Data.Length}");
                foreach (var line in g.Bitmap)
                {
                    // ensure CRLF
                    Console.Out.Write(line);
                    Console.Out.Write("\r\n");
                }
                Console.Out.WriteLine();
            }
        }

        private static FontDocument ReadFnt(BinaryReader br)
        {
            var magicBytes = br.ReadBytes(9);
            string magic = Encoding.ASCII.GetString(magicBytes).Trim('\0');
            int glyphCount = br.ReadInt32();
            int startAscii = br.ReadInt32();

            var doc = new FontDocument { Magic = magic, StartAscii = startAscii };
            var glyphs = new System.Collections.Generic.List<FontGlyph>();
            for (int i = 0; i < glyphCount; i++)
            {
                int code = br.ReadByte();
                int width = br.ReadByte();
                int height = br.ReadByte();
                sbyte xOffset = br.ReadSByte();
                sbyte yOffset = br.ReadSByte();
                int dataLen = br.ReadInt32();
                var data = br.ReadBytes(dataLen);

                int bytesPerRow = (width + 7) / 8;
                var bitmap = new string[height];
                for (int y = 0; y < height; y++)
                {
                    var sb = new StringBuilder();
                    for (int x = 0; x < width; x++)
                    {
                        int bx = x / 8;
                        int bit = 7 - (x % 8);
                        byte b = data[y * bytesPerRow + bx];
                        int bitVal = (b >> bit) & 1;
                        sb.Append(bitVal == 1 ? '*' : '.');
                    }
                    bitmap[y] = sb.ToString();
                }

                glyphs.Add(new FontGlyph
                {
                    Code = code,
                    Width = width,
                    Height = height,
                    XOffset = xOffset,
                    YOffset = yOffset,
                    Data = data,
                    Bitmap = bitmap
                });
            }

            doc.Glyphs = [.. glyphs];
            return doc;
        }

        private static JsonDocument ToJsonDocument(FontDocument doc)
        {
            var j = new JsonDocument
            {
                Magic = doc.Magic,
                StartAscii = doc.StartAscii
            };
            var list = new System.Collections.Generic.List<JsonGlyph>();
            foreach (var g in doc.Glyphs ?? [])
            {
                var ch = CodeToCharString(g.Code);
                list.Add(new JsonGlyph
                {
                    Char = ch,
                    Width = g.Width,
                    Height = g.Height,
                    XOffset = g.XOffset,
                    YOffset = g.YOffset,
                    Bitmap = g.Bitmap
                });
            }
            j.Glyphs = [.. list];
            return j;
        }

        private static void WriteFntFromJson(JsonDocument doc, string outFnt)
        {
            var glyphs = doc.Glyphs ?? [];
            int glyphCount = glyphs.Length;
            int startAscii = doc.StartAscii;

            using var fs = File.Open(outFnt, FileMode.Create, FileAccess.Write);
            using var bw = new BinaryWriter(fs);
            // magic 9 bytes
            var magicBytes = new byte[9];
            var mb = Encoding.ASCII.GetBytes(doc.Magic ?? "ZEBRAFNT1");
            Array.Copy(mb, magicBytes, Math.Min(mb.Length, 9));
            bw.Write(magicBytes);
            bw.Write(glyphCount);
            bw.Write(startAscii);

            foreach (var g in glyphs)
            {
                Console.WriteLine(g.Char);
                int width = g.Width;
                int height = g.Height;
                int bytesPerRow = (width + 7) / 8;
                var data = new byte[bytesPerRow * height];
                for (int y = 0; y < height; y++)
                {
                    var line = g.Bitmap[y];
                    for (int x = 0; x < width; x++)
                    {
                        int bx = x / 8;
                        int bit = 7 - (x % 8);
                        if (line[x] == '*') data[y * bytesPerRow + bx] |= (byte)(1 << bit);
                    }
                }

                int code = ParseCharToCode(g.Char);
                bw.Write((byte)code);
                bw.Write((byte)width);
                bw.Write((byte)height);
                bw.Write((sbyte)g.XOffset);
                bw.Write((sbyte)g.YOffset);
                bw.Write(data.Length);
                bw.Write(data);
            }
        }

        private class FontDocument
        {
            public string? Magic { get; set; }
            public int StartAscii { get; set; }
            public FontGlyph[]? Glyphs { get; set; }
        }

        private class FontGlyph
        {
            public int Code { get; set; }
            public int Width { get; set; }
            public int Height { get; set; }
            public int XOffset { get; set; }
            public int YOffset { get; set; }
            public byte[] Data { get; set; } = [];
            public string[] Bitmap { get; set; } = [];
        }

        private class JsonDocument
        {
            public string? Magic { get; set; }
            public int StartAscii { get; set; }
            public JsonGlyph[]? Glyphs { get; set; }
        }

        private class JsonGlyph
        {
            public string Char { get; set; } = " ";
            public int Width { get; set; }
            public int Height { get; set; }
            public int XOffset { get; set; }
            public int YOffset { get; set; }
            public string[] Bitmap { get; set; } = [];
        }

        private static string CodeToCharString(int code)
        {
            if (code >= 32 && code <= 126) return ((char)code).ToString();
            return "\\u" + code.ToString("X4");
        }

        private static int ParseCharToCode(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            if (s.StartsWith("\\u", StringComparison.OrdinalIgnoreCase))
            {
                var hex = s[2..];
                if (int.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out var v)) return v;
                return 0;
            }
            return (int)s[0];
        }
    }
}

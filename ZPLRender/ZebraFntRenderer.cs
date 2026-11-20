using MonochromeBitmap;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ZPLRender;

/// <summary>
/// Renders text using a Zebra .FNT (~DB download bitmap font) file directly onto a MonoBitmap.
/// Header:  ~DBd:o.x,orientation,cellHeight,cellWidth,baseline,spaceWidth,charCount,copyright
/// Glyphs:  #xxxx.height.width.xOffset.yOffset.advance.hexData  (xxxx = hex code point, rows padded to whole bytes)
/// </summary>
public static class ZebraFntRenderer
{
    private sealed record Glyph(int Height, int Width, int XOffset, int YOffset, int Advance, byte[] Data);

    private static readonly Regex GlyphStart = new(@"#[0-9A-Fa-f]{4}\.", RegexOptions.Compiled);

    public static MonoBitmap Render(string text, string fntFilePath, int extraSpacing = 0)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(fntFilePath);
        if (!File.Exists(fntFilePath))
        {
            throw new FileNotFoundException("Font file was not found.", fntFilePath);
        }
        return RenderFromContent(text, File.ReadAllText(fntFilePath, Encoding.Latin1), extraSpacing);
    }

    public static MonoBitmap RenderFromContent(string text, string fntContent, int extraSpacing = 0)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(fntContent);

        int dbIndex = fntContent.IndexOf("~DB", StringComparison.OrdinalIgnoreCase);
        if (dbIndex < 0)
        {
            throw new InvalidDataException("FNT content does not contain a ~DB header.");
        }
        Match firstGlyph = GlyphStart.Match(fntContent, dbIndex);
        string header = firstGlyph.Success
            ? fntContent[dbIndex..firstGlyph.Index]
            : fntContent[dbIndex..];
        string[] fields = header.Split(',');
        if (fields.Length < 7
            || !int.TryParse(fields[2].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int cellHeight)
            || !int.TryParse(fields[5].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int spaceWidth)
            || cellHeight <= 0)
        {
            throw new InvalidDataException("FNT header is invalid.");
        }

        Dictionary<int, Glyph> glyphs = ParseGlyphs(fntContent, firstGlyph);

        List<(Glyph? Glyph, int X)> placements = [];
        int penX = 0;
        int maxRight = 0;
        foreach (Rune rune in text.EnumerateRunes())
        {
            if (glyphs.TryGetValue(rune.Value, out Glyph? glyph))
            {
                placements.Add((glyph, penX));
                maxRight = Math.Max(maxRight, penX + Math.Max(glyph.XOffset + glyph.Width, 0));
                penX += glyph.Advance + extraSpacing;
            }
            else if (rune.Value == ' ')
            {
                penX += spaceWidth + extraSpacing;
            }
            else
            {
                //throw new ArgumentException($"Character '{rune}' not found in font.", nameof(text));
            }
        }

        MonoBitmap bitmap = new(Math.Max(Math.Max(maxRight, penX - extraSpacing), 1), cellHeight);
        foreach ((Glyph? glyph, int x) in placements)
        {
            DrawGlyph(bitmap, glyph!, x + glyph!.XOffset, glyph.YOffset);
        }
        return bitmap;
    }

    private static Dictionary<int, Glyph> ParseGlyphs(string content, Match first)
    {
        Dictionary<int, Glyph> glyphs = [];
        Match match = first;
        while (match.Success)
        {
            Match next = match.NextMatch();
            int end = next.Success ? next.Index : content.Length;
            int codePoint = int.Parse(content.AsSpan(match.Index + 1, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            string[] parts = content[(match.Index + 6)..end].Split('.', 6);
            if (parts.Length == 6
                && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int h)
                && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int w)
                && int.TryParse(parts[2], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int xo)
                && int.TryParse(parts[3], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int yo)
                && int.TryParse(parts[4], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int adv))
            {
                glyphs[codePoint] = new Glyph(h, w, xo, yo, adv, ParseHex(parts[5]));
            }
            match = next;
        }
        return glyphs;
    }

    private static byte[] ParseHex(string s)
    {
        List<byte> bytes = [];
        int high = -1;
        foreach (char c in s)
        {
            if (!Uri.IsHexDigit(c)) continue;
            int v = Convert.ToInt32(c.ToString(), 16);
            if (high < 0) high = v;
            else { bytes.Add((byte)((high << 4) | v)); high = -1; }
        }
        return [.. bytes];
    }

    private static void DrawGlyph(MonoBitmap bitmap, Glyph glyph, int left, int top)
    {
        int bytesPerRow = (glyph.Width + 7) / 8;
        for (int y = 0; y < glyph.Height; y++)
        {
            int dy = top + y;
            if (dy < 0 || dy >= bitmap.Height) continue;
            for (int x = 0; x < glyph.Width; x++)
            {
                int dx = left + x;
                if (dx < 0 || dx >= bitmap.Width) continue;
                int idx = y * bytesPerRow + x / 8;
                if (idx < glyph.Data.Length && (glyph.Data[idx] & (0x80 >> (x % 8))) != 0)
                {
                    bitmap.SetPixel(dx, dy);
                }
            }
        }
    }
}

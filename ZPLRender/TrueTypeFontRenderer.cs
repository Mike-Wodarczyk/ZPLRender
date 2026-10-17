using MonochromeBitmap;
using StbTrueTypeSharp;
using System.Text;

namespace ZPLRender;

public static class TrueTypeFontRenderer
{
    public static unsafe MonoBitmap Render(string text, string fontFilePath, float fontSizeInPoints)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(fontFilePath);
        if (!float.IsFinite(fontSizeInPoints) || fontSizeInPoints <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fontSizeInPoints), "Font size must be a positive finite number.");
        }
        if (!File.Exists(fontFilePath))
        {
            throw new FileNotFoundException("Font file was not found.", fontFilePath);
        }

        byte[] fontData = File.ReadAllBytes(fontFilePath);
        using StbTrueType.stbtt_fontinfo font = StbTrueType.CreateFont(fontData, 0)
            ?? throw new InvalidDataException("Font file does not contain a usable TrueType font.");

        float scale = StbTrueType.stbtt_ScaleForPixelHeight(font, fontSizeInPoints * (96f / 72f));
        int ascent;
        int descent;
        int lineGap;
        StbTrueType.stbtt_GetFontVMetrics(font, &ascent, &descent, &lineGap);
        float baselineOffset = ascent * scale;
        float lineHeight = (ascent - descent + lineGap) * scale;
        List<GlyphPlacement> glyphs = [];
        float penX = 0;
        float penY = baselineOffset;
        float minX = 0;
        float minY = 0;
        float maxX = 0;
        float maxY = lineHeight;
        int previousCodepoint = 0;

        foreach (Rune rune in text.EnumerateRunes())
        {
            int codepoint = rune.Value;
            if (codepoint == '\r')
            {
                continue;
            }
            if (codepoint == '\n')
            {
                maxX = Math.Max(maxX, penX);
                penX = 0;
                penY += lineHeight;
                maxY = Math.Max(maxY, penY - baselineOffset + lineHeight);
                previousCodepoint = 0;
                continue;
            }

            if (previousCodepoint != 0)
            {
                penX += StbTrueType.stbtt_GetCodepointKernAdvance(font, previousCodepoint, codepoint) * scale;
            }

            int x0;
            int y0;
            int x1;
            int y1;
            int advanceWidth;
            int leftSideBearing;
            StbTrueType.stbtt_GetCodepointBitmapBox(font, codepoint, scale, scale,
                &x0, &y0, &x1, &y1);
            StbTrueType.stbtt_GetCodepointHMetrics(font, codepoint,
                &advanceWidth, &leftSideBearing);
            int glyphWidth = x1 - x0;
            int glyphHeight = y1 - y0;
            glyphs.Add(new GlyphPlacement(codepoint, penX, penY, x0, y0, glyphWidth, glyphHeight));

            minX = Math.Min(minX, penX + x0);
            minY = Math.Min(minY, penY + y0);
            maxX = Math.Max(maxX, penX + x1);
            maxY = Math.Max(maxY, penY + y1);
            penX += advanceWidth * scale;
            maxX = Math.Max(maxX, penX);
            previousCodepoint = codepoint;
        }

        int originX = checked(1 - (int)Math.Floor(minX));
        int originY = checked(1 - (int)Math.Floor(minY));
        int width = Math.Max(1, checked((int)Math.Ceiling(maxX) + originX + 1));
        int height = Math.Max(1, checked((int)Math.Ceiling(maxY) + originY + 1));
        MonoBitmap bitmap = new(width, height);

        foreach (GlyphPlacement glyph in glyphs)
        {
            if (glyph.Width <= 0 || glyph.Height <= 0)
            {
                continue;
            }

            byte[] coverage = new byte[checked(glyph.Width * glyph.Height)];
            fixed (byte* buffer = coverage)
            {
                StbTrueType.stbtt_MakeCodepointBitmap(font, buffer, glyph.Width, glyph.Height, glyph.Width,
                    scale, scale, glyph.Codepoint);
            }

            int xOffset = checked((int)Math.Round(glyph.X + glyph.XOffset)) + originX;
            int yOffset = checked((int)Math.Round(glyph.Baseline + glyph.YOffset)) + originY;
            for (int y = 0; y < glyph.Height; y++)
            {
                for (int x = 0; x < glyph.Width; x++)
                {
                    if (coverage[y * glyph.Width + x] >= 128)
                    {
                        bitmap.SetPixel(xOffset + x, yOffset + y);
                    }
                }
            }
        }

        return bitmap;
    }

    private readonly record struct GlyphPlacement(
        int Codepoint,
        float X,
        float Baseline,
        int XOffset,
        int YOffset,
        int Width,
        int Height);
}

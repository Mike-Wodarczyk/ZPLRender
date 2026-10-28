using MonochromeBitmap;
using System.Text;

namespace ZPLRender;

public static class TrueTypeFontRenderer
{
    private const int SamplesPerAxis = 4;

    public static MonoBitmap Render(string text, string fontFilePath, float fontSizeInPoints)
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

        return RenderFromFontBytes(text, File.ReadAllBytes(fontFilePath), fontSizeInPoints);
    }

    public static MonoBitmap RenderFromFontBytes(string text, byte[] fontData, float fontSizeInPoints)
    {
        TrueTypeOutlineFont font = TrueTypeOutlineFont.Load(fontData);
        float scale = fontSizeInPoints * (96f / 72f) / font.UnitsPerEm;
        float lineHeight = (font.Ascent - font.Descent + font.LineGap) * scale;
        if (!float.IsFinite(lineHeight) || lineHeight <= 0)
        {
            throw new InvalidDataException("Font has invalid vertical metrics.");
        }

        List<List<PointF>> contours = [];
        float penX = 0;
        float penY = font.Ascent * scale;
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
                maxY = Math.Max(maxY, penY - font.Ascent * scale + lineHeight);
                previousCodepoint = 0;
                continue;
            }

            int glyphIndex = font.GetGlyphIndex(codepoint);
            if (previousCodepoint != 0)
            {
                penX += font.GetKerning(previousCodepoint, codepoint) * scale;
            }

            foreach (IReadOnlyList<TrueTypeOutlineFont.Point> sourceContour in font.GetGlyphContours(glyphIndex))
            {
                List<PointF> flattened = FlattenContour(sourceContour, penX, penY, scale);
                if (flattened.Count >= 3)
                {
                    minX = Math.Min(minX, flattened.Min(point => point.X));
                    minY = Math.Min(minY, flattened.Min(point => point.Y));
                    maxX = Math.Max(maxX, flattened.Max(point => point.X));
                    maxY = Math.Max(maxY, flattened.Max(point => point.Y));
                    contours.Add(flattened);
                }
            }

            penX += font.GetAdvanceWidth(glyphIndex) * scale;
            maxX = Math.Max(maxX, penX);
            previousCodepoint = codepoint;
        }

        int originX = checked(1 - (int)Math.Floor(minX));
        int originY = checked(1 - (int)Math.Floor(minY));
        int width = Math.Max(1, checked((int)Math.Ceiling(maxX) + originX + 1));
        int height = Math.Max(1, checked((int)Math.Ceiling(maxY) + originY + 1));
        if ((long)width * height > 16_777_216)
        {
            throw new ArgumentOutOfRangeException(nameof(text), "Rendered text exceeds the maximum supported bitmap size.");
        }
        MonoBitmap bitmap = new(width, height);

        foreach (List<PointF> contour in contours)
        {
            for (int index = 0; index < contour.Count; index++)
            {
                PointF point = contour[index];
                contour[index] = new PointF(point.X + originX, point.Y + originY);
            }
        }

        byte[] coverage = new byte[checked(width * height)];
        for (int y = 0; y < height; y++)
        {
            for (int sampleY = 0; sampleY < SamplesPerAxis; sampleY++)
            {
                float scanY = y + (sampleY + 0.5f) / SamplesPerAxis;
                List<Crossing> crossings = [];
                foreach (List<PointF> contour in contours)
                {
                    PointF previous = contour[^1];
                    foreach (PointF current in contour)
                    {
                        if (previous.Y <= scanY && current.Y > scanY)
                        {
                            float x = previous.X + (scanY - previous.Y)
                                * (current.X - previous.X) / (current.Y - previous.Y);
                            crossings.Add(new Crossing(x, -1));
                        }
                        else if (previous.Y > scanY && current.Y <= scanY)
                        {
                            float x = previous.X + (scanY - previous.Y)
                                * (current.X - previous.X) / (current.Y - previous.Y);
                            crossings.Add(new Crossing(x, 1));
                        }

                        previous = current;
                    }
                }

                crossings.Sort(static (first, second) => first.X.CompareTo(second.X));
                int winding = 0;
                float intervalStart = 0;
                foreach (Crossing crossing in crossings)
                {
                    int previousWinding = winding;
                    winding += crossing.WindingDelta;
                    if (previousWinding == 0 && winding != 0)
                    {
                        intervalStart = crossing.X;
                    }
                    else if (previousWinding != 0 && winding == 0)
                    {
                        AddCoverage(coverage, width, y, intervalStart, crossing.X);
                    }
                }
            }
        }

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (coverage[y * width + x] >= SamplesPerAxis * SamplesPerAxis / 2)
                {
                    bitmap.SetPixel(x, y);
                }
            }
        }

        return bitmap;
    }

    private static List<PointF> FlattenContour(
        IReadOnlyList<TrueTypeOutlineFont.Point> points,
        float penX,
        float baselineY,
        float scale)
    {
        int count = points.Count;
        if (count < 2)
        {
            return [];
        }

        TrueTypeOutlineFont.Point first = points[0];
        TrueTypeOutlineFont.Point last = points[^1];
        TrueTypeOutlineFont.Point start;
        int index;
        if (first.OnCurve)
        {
            start = first;
            index = 0;
        }
        else if (last.OnCurve)
        {
            start = last;
            index = count - 1;
        }
        else
        {
            start = Midpoint(last, first);
            index = -1;
        }

        PointF ToCanvas(TrueTypeOutlineFont.Point point) =>
            new(penX + point.X * scale, baselineY - point.Y * scale);

        List<PointF> result = [ToCanvas(start)];
        TrueTypeOutlineFont.Point current = start;
        int consumed = 0;
        int nextIndex = index < 0 ? 0 : (index + 1) % count;

        while (consumed < count)
        {
            TrueTypeOutlineFont.Point point = points[nextIndex];
            if (point.OnCurve)
            {
                if (!SamePosition(current, point))
                {
                    result.Add(ToCanvas(point));
                }
                current = point;
                nextIndex = (nextIndex + 1) % count;
                consumed++;
                continue;
            }

            int followingIndex = (nextIndex + 1) % count;
            TrueTypeOutlineFont.Point following = points[followingIndex];
            bool followingOnCurve = following.OnCurve;
            TrueTypeOutlineFont.Point end = followingOnCurve ? following : Midpoint(point, following);
            FlattenQuadratic(current, point, end, ToCanvas, result, 0);
            current = end;

            if (followingOnCurve && consumed + 1 < count)
            {
                nextIndex = (followingIndex + 1) % count;
                consumed += 2;
            }
            else
            {
                nextIndex = followingIndex;
                consumed++;
            }
        }

        return result;
    }

    private static void FlattenQuadratic(
        TrueTypeOutlineFont.Point start,
        TrueTypeOutlineFont.Point control,
        TrueTypeOutlineFont.Point end,
        Func<TrueTypeOutlineFont.Point, PointF> toCanvas,
        List<PointF> result,
        int depth)
    {
        PointF startPixel = toCanvas(start);
        PointF controlPixel = toCanvas(control);
        PointF endPixel = toCanvas(end);
        float dx = endPixel.X - startPixel.X;
        float dy = endPixel.Y - startPixel.Y;
        float controlDistance = Math.Abs(dy * controlPixel.X - dx * controlPixel.Y
            + endPixel.X * startPixel.Y - endPixel.Y * startPixel.X)
            / Math.Max(0.0001f, MathF.Sqrt(dx * dx + dy * dy));

        if (depth >= 10 || controlDistance <= 0.2f)
        {
            result.Add(endPixel);
            return;
        }

        TrueTypeOutlineFont.Point startControlMidpoint = Midpoint(start, control);
        TrueTypeOutlineFont.Point controlEndMidpoint = Midpoint(control, end);
        TrueTypeOutlineFont.Point curveMidpoint = Midpoint(startControlMidpoint, controlEndMidpoint);
        FlattenQuadratic(start, startControlMidpoint, curveMidpoint, toCanvas, result, depth + 1);
        FlattenQuadratic(curveMidpoint, controlEndMidpoint, end, toCanvas, result, depth + 1);
    }

    private static void AddCoverage(byte[] coverage, int width, int y, float left, float right)
    {
        int firstPixel = Math.Max(0, (int)MathF.Floor(left));
        int lastPixel = Math.Min(width - 1, (int)MathF.Ceiling(right));
        for (int x = firstPixel; x <= lastPixel; x++)
        {
            int count = 0;
            for (int sampleX = 0; sampleX < SamplesPerAxis; sampleX++)
            {
                float sample = x + (sampleX + 0.5f) / SamplesPerAxis;
                if (sample >= left && sample < right)
                {
                    count++;
                }
            }
            coverage[y * width + x] += (byte)count;
        }
    }

    private static TrueTypeOutlineFont.Point Midpoint(
        TrueTypeOutlineFont.Point first,
        TrueTypeOutlineFont.Point second) =>
        new((first.X + second.X) * 0.5f, (first.Y + second.Y) * 0.5f, true, false);

    private static bool SamePosition(TrueTypeOutlineFont.Point first, TrueTypeOutlineFont.Point second) =>
        first.X == second.X && first.Y == second.Y;

    private readonly record struct PointF(float X, float Y);
    private readonly record struct Crossing(float X, int WindingDelta);
}

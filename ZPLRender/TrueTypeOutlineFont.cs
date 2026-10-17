using System.Buffers.Binary;

namespace ZPLRender;

internal sealed class TrueTypeOutlineFont
{
    private readonly byte[] _data;
    private readonly Table _cmap;
    private readonly Table _head;
    private readonly Table _hhea;
    private readonly Table _hmtx;
    private readonly Table _loca;
    private readonly Table _glyf;
    private readonly Table _kern;
    private readonly int _glyphCount;
    private readonly int _horizontalMetricCount;
    private readonly int _locationFormat;
    private readonly Dictionary<int, IReadOnlyList<Point>> _outlineCache = [];
    private readonly Dictionary<int, int> _kerning = [];
    private readonly int _cmapOffset;
    private readonly int _cmapLength;
    private readonly int _cmapFormat;

    private TrueTypeOutlineFont(byte[] data, Dictionary<string, Table> tables)
    {
        _data = data;
        _cmap = GetRequiredTable(tables, "cmap");
        _head = GetRequiredTable(tables, "head");
        _hhea = GetRequiredTable(tables, "hhea");
        _hmtx = GetRequiredTable(tables, "hmtx");
        _loca = GetRequiredTable(tables, "loca");
        _glyf = GetRequiredTable(tables, "glyf");
        _kern = tables.GetValueOrDefault("kern");
        Table maxp = GetRequiredTable(tables, "maxp");

        RequireWithin(_head.Offset, _head.Length, 0, 54);
        RequireWithin(_hhea.Offset, _hhea.Length, 0, 36);
        RequireWithin(maxp.Offset, maxp.Length, 0, 6);
        if (ReadUInt32(_head.Offset + 12) != 0x5F0F3CF5)
        {
            throw new InvalidDataException("Font header table has an invalid magic number.");
        }
        _glyphCount = ReadUInt16(maxp.Offset + 4);
        _horizontalMetricCount = ReadUInt16(_hhea.Offset + 34);
        _locationFormat = ReadInt16(_head.Offset + 50);
        UnitsPerEm = ReadUInt16(_head.Offset + 18);
        Ascent = ReadInt16(_hhea.Offset + 4);
        Descent = ReadInt16(_hhea.Offset + 6);
        LineGap = ReadInt16(_hhea.Offset + 8);

        if (_glyphCount == 0 || _horizontalMetricCount == 0 || _horizontalMetricCount > _glyphCount
            || UnitsPerEm == 0 || _locationFormat is not (0 or 1))
        {
            throw new InvalidDataException("Font has invalid TrueType metrics.");
        }

        long requiredLocations = (_glyphCount + 1L) * (_locationFormat == 0 ? 2 : 4);
        RequireWithin(_loca.Offset, _loca.Length, 0, requiredLocations);
        RequireWithin(_hmtx.Offset, _hmtx.Length, 0, (_horizontalMetricCount - 1L) * 4 + 4);

        (_cmapOffset, _cmapLength, _cmapFormat) = SelectCmap();
        LoadKerning();
    }

    public int UnitsPerEm { get; }
    public int Ascent { get; }
    public int Descent { get; }
    public int LineGap { get; }

    public static TrueTypeOutlineFont Load(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length < 12)
        {
            throw new InvalidDataException("File is too short to contain a TrueType font.");
        }

        uint scalerType = ReadUInt32(data, 0);
        if (scalerType is not (0x00010000 or 0x74727565 or 0x4F54544F))
        {
            throw new InvalidDataException("Font file has an unsupported signature.");
        }

        int tableCount = ReadUInt16(data, 4);
        Require(data, 12, tableCount * 16L);
        Dictionary<string, Table> tables = new(StringComparer.Ordinal);
        for (int i = 0; i < tableCount; i++)
        {
            int entry = 12 + i * 16;
            string tag = System.Text.Encoding.ASCII.GetString(data, entry, 4);
            uint offset = ReadUInt32(data, entry + 8);
            uint length = ReadUInt32(data, entry + 12);
            Require(data, offset, length);
            tables[tag] = new Table(checked((int)offset), checked((int)length));
        }

        return new TrueTypeOutlineFont(data, tables);
    }

    public int GetGlyphIndex(int codepoint)
    {
        int glyph = _cmapFormat == 12
            ? GetFormat12Glyph(codepoint)
            : GetFormat4Glyph(codepoint);
        return glyph >= 0 && glyph < _glyphCount ? glyph : 0;
    }

    public int GetAdvanceWidth(int glyphIndex)
    {
        ValidateGlyphIndex(glyphIndex);
        int metric = Math.Min(glyphIndex, _horizontalMetricCount - 1);
        return ReadUInt16(_hmtx.Offset + metric * 4);
    }

    public int GetKerning(int leftCodepoint, int rightCodepoint)
    {
        int left = GetGlyphIndex(leftCodepoint);
        int right = GetGlyphIndex(rightCodepoint);
        return _kerning.GetValueOrDefault((left << 16) | right);
    }

    public IReadOnlyList<IReadOnlyList<Point>> GetGlyphContours(int glyphIndex)
    {
        ValidateGlyphIndex(glyphIndex);
        IReadOnlyList<Point> points = ReadGlyphPoints(glyphIndex, 0);
        if (points.Count == 0)
        {
            return [];
        }

        List<IReadOnlyList<Point>> contours = [];
        int start = 0;
        for (int i = 0; i < points.Count; i++)
        {
            if (points[i].EndOfContour)
            {
                contours.Add(points.Skip(start).Take(i - start + 1).ToArray());
                start = i + 1;
            }
        }
        if (start != points.Count)
        {
            throw new InvalidDataException("Glyph outline does not end at a contour boundary.");
        }
        return contours;
    }

    private IReadOnlyList<Point> ReadGlyphPoints(int glyphIndex, int depth)
    {
        ValidateGlyphIndex(glyphIndex);
        if (_outlineCache.TryGetValue(glyphIndex, out IReadOnlyList<Point>? cached))
        {
            return cached;
        }
        if (depth > 16)
        {
            throw new InvalidDataException("Composite glyph nesting is too deep.");
        }

        int start = GetGlyphLocation(glyphIndex);
        int end = GetGlyphLocation(glyphIndex + 1);
        if (start > _glyf.Length || end > _glyf.Length)
        {
            throw new InvalidDataException("Glyph location exceeds the outline table.");
        }
        if (start == end)
        {
            return _outlineCache[glyphIndex] = [];
        }
        if (end < start)
        {
            throw new InvalidDataException("Glyph locations are not in ascending order.");
        }
        int offset = checked(_glyf.Offset + start);
        int length = end - start;
        Require(offset, length);
        RequireWithin(offset, length, 0, 10);
        int contourCount = ReadInt16(offset);
        IReadOnlyList<Point> points = contourCount >= 0
            ? ReadSimpleGlyph(offset, length, contourCount)
            : ReadCompositeGlyph(offset, length, depth);
        return _outlineCache[glyphIndex] = points;
    }

    private IReadOnlyList<Point> ReadSimpleGlyph(int offset, int length, int contourCount)
    {
        int cursor = offset + 10;
        RequireWithin(offset, length, cursor - offset, contourCount * 2L + 2);
        int[] contourEnds = new int[contourCount];
        for (int i = 0; i < contourCount; i++)
        {
            contourEnds[i] = ReadUInt16(cursor);
            cursor += 2;
            if (i > 0 && contourEnds[i] <= contourEnds[i - 1])
            {
                throw new InvalidDataException("Glyph contour endpoints are invalid.");
            }
        }

        int pointCount = contourCount == 0 ? 0 : contourEnds[^1] + 1;
        int instructionLength = ReadUInt16(cursor);
        cursor += 2;
        RequireWithin(offset, length, cursor - offset, instructionLength);
        cursor += instructionLength;

        byte[] flags = new byte[pointCount];
        int flagIndex = 0;
        while (flagIndex < pointCount)
        {
            RequireWithin(offset, length, cursor - offset, 1);
            byte flag = _data[cursor++];
            flags[flagIndex++] = flag;
            if ((flag & 0x08) != 0)
            {
                RequireWithin(offset, length, cursor - offset, 1);
                int repeat = _data[cursor++];
                if (repeat > pointCount - flagIndex)
                {
                    throw new InvalidDataException("Glyph point flags repeat past the end of the contour.");
                }
                Array.Fill(flags, flag, flagIndex, repeat);
                flagIndex += repeat;
            }
        }

        int[] xs = new int[pointCount];
        int coordinate = 0;
        for (int i = 0; i < pointCount; i++)
        {
            byte flag = flags[i];
            if ((flag & 0x02) != 0)
            {
                RequireWithin(offset, length, cursor - offset, 1);
                int delta = _data[cursor++];
                coordinate += (flag & 0x10) != 0 ? delta : -delta;
            }
            else if ((flag & 0x10) == 0)
            {
                RequireWithin(offset, length, cursor - offset, 2);
                coordinate += ReadInt16(cursor);
                cursor += 2;
            }
            xs[i] = coordinate;
        }

        int[] ys = new int[pointCount];
        coordinate = 0;
        for (int i = 0; i < pointCount; i++)
        {
            byte flag = flags[i];
            if ((flag & 0x04) != 0)
            {
                RequireWithin(offset, length, cursor - offset, 1);
                int delta = _data[cursor++];
                coordinate += (flag & 0x20) != 0 ? delta : -delta;
            }
            else if ((flag & 0x20) == 0)
            {
                RequireWithin(offset, length, cursor - offset, 2);
                coordinate += ReadInt16(cursor);
                cursor += 2;
            }
            ys[i] = coordinate;
        }

        List<Point> result = new(pointCount);
        int endIndex = 0;
        for (int i = 0; i < pointCount; i++)
        {
            bool endOfContour = endIndex < contourEnds.Length && contourEnds[endIndex] == i;
            if (endOfContour)
            {
                endIndex++;
            }
            result.Add(new Point(xs[i], ys[i], (flags[i] & 0x01) != 0, endOfContour));
        }
        return result;
    }

    private IReadOnlyList<Point> ReadCompositeGlyph(int offset, int length, int depth)
    {
        const int ArgWords = 0x0001;
        const int ArgsAreXY = 0x0002;
        const int RoundXY = 0x0004;
        const int HaveScale = 0x0008;
        const int MoreComponents = 0x0020;
        const int HaveXYScale = 0x0040;
        const int HaveMatrix = 0x0080;
        const int HaveInstructions = 0x0100;
        const int ScaledComponentOffset = 0x0800;

        int cursor = offset + 10;
        List<Point> points = [];
        int flags;
        do
        {
            RequireWithin(offset, length, cursor - offset, 4);
            flags = ReadUInt16(cursor);
            int componentGlyph = ReadUInt16(cursor + 2);
            cursor += 4;

            int argument1;
            int argument2;
            if ((flags & ArgWords) != 0)
            {
                RequireWithin(offset, length, cursor - offset, 4);
                argument1 = (flags & ArgsAreXY) != 0 ? ReadInt16(cursor) : ReadUInt16(cursor);
                argument2 = (flags & ArgsAreXY) != 0 ? ReadInt16(cursor + 2) : ReadUInt16(cursor + 2);
                cursor += 4;
            }
            else
            {
                RequireWithin(offset, length, cursor - offset, 2);
                argument1 = (flags & ArgsAreXY) != 0 ? unchecked((sbyte)_data[cursor]) : _data[cursor];
                argument2 = (flags & ArgsAreXY) != 0 ? unchecked((sbyte)_data[cursor + 1]) : _data[cursor + 1];
                cursor += 2;
            }

            float xx = 1, xy = 0, yx = 0, yy = 1;
            if ((flags & HaveScale) != 0)
            {
                RequireWithin(offset, length, cursor - offset, 2);
                xx = yy = ReadF2Dot14(cursor);
                cursor += 2;
            }
            else if ((flags & HaveXYScale) != 0)
            {
                RequireWithin(offset, length, cursor - offset, 4);
                xx = ReadF2Dot14(cursor);
                yy = ReadF2Dot14(cursor + 2);
                cursor += 4;
            }
            else if ((flags & HaveMatrix) != 0)
            {
                RequireWithin(offset, length, cursor - offset, 8);
                xx = ReadF2Dot14(cursor);
                yx = ReadF2Dot14(cursor + 2);
                xy = ReadF2Dot14(cursor + 4);
                yy = ReadF2Dot14(cursor + 6);
                cursor += 8;
            }

            IReadOnlyList<Point> component = ReadGlyphPoints(componentGlyph, depth + 1);
            List<Point> transformed = new(component.Count);
            foreach (Point point in component)
            {
                transformed.Add(point with
                {
                    X = point.X * xx + point.Y * xy,
                    Y = point.X * yx + point.Y * yy
                });
            }

            float translateX = 0;
            float translateY = 0;
            if ((flags & ArgsAreXY) != 0)
            {
                translateX = argument1;
                translateY = argument2;
                if ((flags & ScaledComponentOffset) != 0)
                {
                    (translateX, translateY) =
                        (translateX * xx + translateY * xy, translateX * yx + translateY * yy);
                }
                if ((flags & RoundXY) != 0)
                {
                    translateX = MathF.Round(translateX);
                    translateY = MathF.Round(translateY);
                }
            }
            else
            {
                if (argument1 >= points.Count || argument2 >= transformed.Count)
                {
                    throw new InvalidDataException("Composite glyph point attachment is invalid.");
                }
                translateX = points[argument1].X - transformed[argument2].X;
                translateY = points[argument1].Y - transformed[argument2].Y;
            }

            foreach (Point point in transformed)
            {
                points.Add(point with { X = point.X + translateX, Y = point.Y + translateY });
            }
            if (points.Count > 1_000_000)
            {
                throw new InvalidDataException("Composite glyph contains too many outline points.");
            }
        } while ((flags & MoreComponents) != 0);

        if ((flags & HaveInstructions) != 0)
        {
            RequireWithin(offset, length, cursor - offset, 2);
            int instructionLength = ReadUInt16(cursor);
            cursor += 2;
            RequireWithin(offset, length, cursor - offset, instructionLength);
        }
        return points;
    }

    private (int Offset, int Length, int Format) SelectCmap()
    {
        Require(_cmap.Offset, 4);
        int count = ReadUInt16(_cmap.Offset + 2);
        RequireWithin(_cmap.Offset, _cmap.Length, 4, count * 8L);
        int format12 = -1;
        int format4 = -1;
        for (int i = 0; i < count; i++)
        {
            int record = _cmap.Offset + 4 + i * 8;
            int platform = ReadUInt16(record);
            int encoding = ReadUInt16(record + 2);
            uint relativeOffset = ReadUInt32(record + 4);
            RequireWithin(_cmap.Offset, _cmap.Length, relativeOffset, 2);
            int offset = checked(_cmap.Offset + (int)relativeOffset);
            int format = ReadUInt16(offset);
            if (format == 12 && (platform == 0 || (platform == 3 && encoding == 10)))
            {
                format12 = offset;
                break;
            }
            if (format == 4 && (platform == 0 || (platform == 3 && encoding == 1)))
            {
                format4 = offset;
            }
        }

        if (format12 >= 0)
        {
            RequireWithin(_cmap.Offset, _cmap.Length, format12 - _cmap.Offset, 16);
            uint length = ReadUInt32(format12 + 4);
            RequireWithin(_cmap.Offset, _cmap.Length, format12 - _cmap.Offset, length);
            Require(format12, length);
            int groups = checked((int)ReadUInt32(format12 + 12));
            if (length < 16L + groups * 12L)
            {
                throw new InvalidDataException("Unicode character map groups are truncated.");
            }
            return (format12, checked((int)length), 12);
        }
        if (format4 >= 0)
        {
            RequireWithin(_cmap.Offset, _cmap.Length, format4 - _cmap.Offset, 8);
            int length = ReadUInt16(format4 + 2);
            RequireWithin(_cmap.Offset, _cmap.Length, format4 - _cmap.Offset, length);
            Require(format4, length);
            int segments = ReadUInt16(format4 + 6) / 2;
            if (segments == 0 || (ReadUInt16(format4 + 6) & 1) != 0 || length < 16L + segments * 8L)
            {
                throw new InvalidDataException("Unicode character map segments are invalid.");
            }
            return (format4, length, 4);
        }
        throw new InvalidDataException("Font has no supported Unicode character map.");
    }

    private int GetFormat12Glyph(int codepoint)
    {
        int groupCount = checked((int)ReadUInt32(_cmapOffset + 12));
        int low = 0;
        int high = groupCount - 1;
        while (low <= high)
        {
            int middle = low + (high - low) / 2;
            int relativeGroup = checked(16 + middle * 12);
            RequireWithin(_cmapOffset, _cmapLength, relativeGroup, 12);
            int group = _cmapOffset + relativeGroup;
            uint first = ReadUInt32(group);
            uint last = ReadUInt32(group + 4);
            if ((uint)codepoint < first)
            {
                high = middle - 1;
            }
            else if ((uint)codepoint > last)
            {
                low = middle + 1;
            }
            else
            {
                return checked((int)(ReadUInt32(group + 8) + (uint)codepoint - first));
            }
        }
        return 0;
    }

    private int GetFormat4Glyph(int codepoint)
    {
        if (codepoint > 0xFFFF)
        {
            return 0;
        }

        int segmentCount = ReadUInt16(_cmapOffset + 6) / 2;
        int endCodes = _cmapOffset + 14;
        int startCodes = endCodes + segmentCount * 2 + 2;
        int deltas = startCodes + segmentCount * 2;
        int rangeOffsets = deltas + segmentCount * 2;
        for (int i = 0; i < segmentCount; i++)
        {
            int end = ReadUInt16(endCodes + i * 2);
            if (codepoint > end)
            {
                continue;
            }

            int start = ReadUInt16(startCodes + i * 2);
            if (codepoint < start)
            {
                return 0;
            }

            int delta = ReadInt16(deltas + i * 2);
            int rangeAddress = rangeOffsets + i * 2;
            int range = ReadUInt16(rangeAddress);
            if (range == 0)
            {
                return (codepoint + delta) & 0xFFFF;
            }

            int relativeGlyphAddress = checked(rangeAddress - _cmapOffset + range + 2 * (codepoint - start));
            RequireWithin(_cmapOffset, _cmapLength, relativeGlyphAddress, 2);
            int glyphAddress = _cmapOffset + relativeGlyphAddress;
            int glyph = ReadUInt16(glyphAddress);
            return glyph == 0 ? 0 : (glyph + delta) & 0xFFFF;
        }
        return 0;
    }

    private void LoadKerning()
    {
        if (_kern.Length < 4)
        {
            return;
        }

        int cursor = _kern.Offset + 4;
        int tableEnd = _kern.Offset + _kern.Length;
        int subtableCount = ReadUInt16(_kern.Offset + 2);
        for (int i = 0; i < subtableCount && cursor + 6 <= tableEnd; i++)
        {
            int length = ReadUInt16(cursor + 2);
            if (length < 6)
            {
                throw new InvalidDataException("Font kerning subtable has an invalid length.");
            }
            int coverage = ReadUInt16(cursor + 4);
            RequireWithin(_kern.Offset, _kern.Length, cursor - _kern.Offset, length);
            if (ReadUInt16(cursor) == 0 && (coverage & 0x0001) != 0 && (coverage >> 8) == 0
                && length >= 14)
            {
                int pairCount = ReadUInt16(cursor + 6);
                RequireWithin(cursor, length, 14, pairCount * 6L);
                for (int pair = 0; pair < pairCount; pair++)
                {
                    int entry = cursor + 14 + pair * 6;
                    int key = (ReadUInt16(entry) << 16) | ReadUInt16(entry + 2);
                    _kerning[key] = ReadInt16(entry + 4);
                }
            }
            cursor += length;
        }
    }

    private int GetGlyphLocation(int glyphIndex)
    {
        long address = _loca.Offset + (long)glyphIndex * (_locationFormat == 0 ? 2 : 4);
        return _locationFormat == 0
            ? ReadUInt16(checked((int)address)) * 2
            : checked((int)ReadUInt32(checked((int)address)));
    }

    private float ReadF2Dot14(int offset) => ReadInt16(offset) / 16384f;

    private int ReadUInt16(int offset) => ReadUInt16(_data, offset);
    private int ReadInt16(int offset) => ReadInt16(_data, offset);
    private uint ReadUInt32(int offset) => ReadUInt32(_data, offset);

    private static int ReadUInt16(byte[] data, int offset)
    {
        Require(data, offset, 2);
        return BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(offset, 2));
    }

    private static int ReadInt16(byte[] data, int offset)
    {
        Require(data, offset, 2);
        return BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(offset, 2));
    }

    private static uint ReadUInt32(byte[] data, int offset)
    {
        Require(data, offset, 4);
        return BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset, 4));
    }

    private static void RequireWithin(int tableOffset, int tableLength, long relativeOffset, long count)
    {
        if (relativeOffset < 0 || count < 0 || relativeOffset > tableLength - count)
        {
            throw new InvalidDataException("Font table data is truncated or invalid.");
        }
        _ = checked(tableOffset + checked((int)relativeOffset));
    }

    private void Require(int offset, long count) => Require(_data, offset, count);

    private static void Require(byte[] data, long offset, long count)
    {
        if (offset < 0 || count < 0 || offset > data.Length - count)
        {
            throw new InvalidDataException("Font file is truncated or contains an invalid table offset.");
        }
    }

    private static Table GetRequiredTable(Dictionary<string, Table> tables, string name) =>
        tables.TryGetValue(name, out Table table)
            ? table
            : throw new InvalidDataException($"Font is missing the required '{name}' table.");

    private void ValidateGlyphIndex(int glyphIndex)
    {
        if ((uint)glyphIndex >= (uint)_glyphCount)
        {
            throw new InvalidDataException("Character map references an invalid glyph.");
        }
    }

    private readonly record struct Table(int Offset, int Length);

    internal readonly record struct Point(float X, float Y, bool OnCurve, bool EndOfContour);
}

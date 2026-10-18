using MonochromeBitmap;

namespace ZPLRender.Commands;

internal static class GraphicCommandDrawing
{
    internal static void Draw(
        MonoBitmap bitmap,
        GlobalSettings settings,
        int width,
        int height,
        char color,
        Func<int, int, bool> contains)
    {
        bool rotated = settings.CurrentFieldOrientation is 'R' or 'B';
        int renderedWidth = rotated ? height : width;
        int renderedHeight = rotated ? width : height;
        long originX = settings.CurrentFieldOriginX;
        long originY = settings.CurrentFieldOriginY;
        int xStart = (int)Math.Min(renderedWidth, Math.Max(0, -originX));
        int yStart = (int)Math.Min(renderedHeight, Math.Max(0, -originY));
        int xEnd = (int)Math.Min(renderedWidth, bitmap.Width - originX);
        int yEnd = (int)Math.Min(renderedHeight, bitmap.Height - originY);

        for (int y = yStart; y < yEnd; y++)
        {
            for (int x = xStart; x < xEnd; x++)
            {
                (int sourceX, int sourceY) = settings.CurrentFieldOrientation switch
                {
                    'R' => (y, height - 1 - x),
                    'I' => (width - 1 - x, height - 1 - y),
                    'B' => (width - 1 - y, x),
                    _ => (x, y)
                };
                if (!contains(sourceX, sourceY))
                {
                    continue;
                }

                int destinationX = (int)(originX + x);
                int destinationY = (int)(originY + y);
                bool current = bitmap.GetPixelBool(destinationX, destinationY);
                bitmap.SetPixel(destinationX, destinationY,
                    settings.CurrentFieldReverse ? !current : color == 'B');
            }
        }
    }

    internal static bool TryParseCircle(
        string command,
        GlobalSettings settings,
        out int diameter,
        out int thickness,
        out char color)
    {
        diameter = thickness = 0;
        color = 'B';
        string[] parts = settings.SplitParameters(command, 3);
        if (parts.Length is < 1 or > 3 ||
            !int.TryParse(parts[0], out diameter) ||
            diameter <= 0)
        {
            return false;
        }

        thickness = 1;
        if (parts.Length > 1 && parts[1].Length > 0 &&
            (!int.TryParse(parts[1], out thickness) || thickness <= 0))
        {
            return false;
        }

        if (parts.Length > 2 && parts[2].Length > 0)
        {
            if (parts[2].Length != 1 || !"BW".Contains(parts[2][0]))
            {
                return false;
            }

            color = parts[2][0];
        }

        return true;
    }

    internal static bool TryParseShape(
        string command,
        GlobalSettings settings,
        out int width,
        out int height,
        out int thickness,
        out char color)
    {
        width = height = thickness = 0;
        color = 'B';
        string[] parts = settings.SplitParameters(command, 3);
        if (parts.Length is < 2 or > 4 ||
            !int.TryParse(parts[0], out width) ||
            width <= 0 ||
            !int.TryParse(parts[1], out height) ||
            height <= 0)
        {
            return false;
        }

        thickness = 1;
        if (parts.Length > 2 && parts[2].Length > 0 &&
            (!int.TryParse(parts[2], out thickness) || thickness <= 0))
        {
            return false;
        }

        if (parts.Length > 3 && parts[3].Length > 0)
        {
            if (parts[3].Length != 1 || !"BW".Contains(parts[3][0]))
            {
                return false;
            }

            color = parts[3][0];
        }

        return true;
    }
}

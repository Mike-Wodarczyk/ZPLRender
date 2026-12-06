using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class GraphicEllipseCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "GE", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        if (!GraphicCommandDrawing.TryParseShape(command, settings, out int width, out int height, out int thickness, out char color))
        {
            settings.RecipeErrors.Add($"Invalid ^GE command: {command}");
            return;
        }

        double radiusX = width / 2.0;
        double radiusY = height / 2.0;
        double innerRadiusX = Math.Max(0, radiusX - thickness);
        double innerRadiusY = Math.Max(0, radiusY - thickness);
        GraphicCommandDrawing.Draw(bitmap, settings, width, height, color, (x, y) =>
        {
            double dx = (x + 0.5 - radiusX) / radiusX;
            double dy = (y + 0.5 - radiusY) / radiusY;
            if (dx * dx + dy * dy > 1)
            {
                return false;
            }

            if (innerRadiusX == 0 || innerRadiusY == 0)
            {
                return true;
            }

            double innerX = (x + 0.5 - radiusX) / innerRadiusX;
            double innerY = (y + 0.5 - radiusY) / innerRadiusY;
            return innerX * innerX + innerY * innerY >= 1;
        });
    }
}

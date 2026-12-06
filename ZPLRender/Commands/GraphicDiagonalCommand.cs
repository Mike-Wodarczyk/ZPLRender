using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class GraphicDiagonalCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "GD", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        if (!GraphicCommandDrawing.TryParseShape(command, settings, out int width, out int height, out int thickness, out char color))
        {
            settings.RecipeErrors.Add($"Invalid ^GD command: {command}");
            return;
        }

        double endX = width - 0.5;
        double endY = height - 0.5;
        double lengthSquared = endX * endX + endY * endY;
        double radiusSquared = thickness * (double)thickness / 4;
        GraphicCommandDrawing.Draw(bitmap, settings, width, height, color, (x, y) =>
        {
            double pixelX = x + 0.5;
            double pixelY = y + 0.5;
            double position = Math.Clamp((pixelX * endX + pixelY * endY) / lengthSquared, 0, 1);
            double dx = pixelX - position * endX;
            double dy = pixelY - position * endY;
            return dx * dx + dy * dy <= radiusSquared;
        });
    }
}

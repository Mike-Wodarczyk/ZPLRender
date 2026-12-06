using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class GraphicCircleCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "GC", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        if (!GraphicCommandDrawing.TryParseCircle(command, settings, out int diameter, out int thickness, out char color))
        {
            settings.RecipeErrors.Add($"Invalid ^GC command: {command}");
            return;
        }

        double radius = diameter / 2.0;
        double innerRadius = Math.Max(0, radius - thickness);
        GraphicCommandDrawing.Draw(bitmap, settings, diameter, diameter, color, (x, y) =>
        {
            double dx = x + 0.5 - radius;
            double dy = y + 0.5 - radius;
            double distanceSquared = dx * dx + dy * dy;
            return distanceSquared <= radius * radius &&
                   (innerRadius == 0 || distanceSquared >= innerRadius * innerRadius);
        });
    }
}

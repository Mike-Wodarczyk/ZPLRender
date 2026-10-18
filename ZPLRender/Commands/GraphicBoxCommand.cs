using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class GraphicBoxCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith("^GB", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = command[3..].Split(',');
        if (parts.Length >= 3 &&
            int.TryParse(parts[0], out int width) &&
            int.TryParse(parts[1], out int height) &&
            int.TryParse(parts[2], out int borderWidth))
        {
            if (settings.CurrentFieldOrientation is 'R' or 'B')
            {
                (width, height) = (height, width);
            }
            bitmap.FillRect(settings.CurrentFieldOriginX, settings.CurrentFieldOriginY, width, borderWidth);
            bitmap.FillRect(settings.CurrentFieldOriginX, settings.CurrentFieldOriginY, borderWidth, height);
            bitmap.FillRect(settings.CurrentFieldOriginX + width - borderWidth, settings.CurrentFieldOriginY, borderWidth, height);
            bitmap.FillRect(settings.CurrentFieldOriginX, settings.CurrentFieldOriginY + height - borderWidth, width, borderWidth);
        }
        else
        {
            settings.RecipeErrors.Add($"Invalid ^GB command: {command}");
        }
    }
}

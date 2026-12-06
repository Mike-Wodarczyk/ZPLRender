using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldTextOriginCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix + "FT", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        if (parts.Length == 2 && int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
        {
            settings.CurrentFieldTextOriginX = x;
            settings.CurrentFieldTextOriginY = y;
            settings.CurrentFieldOriginX = x;
            settings.CurrentFieldOriginY = y;
            settings.CurrentFieldTextOriginIsBaseline = true;
        }
        else
        {
            settings.RecipeErrors.Add($"Invalid ^FT command: {command}");
        }
    }
}

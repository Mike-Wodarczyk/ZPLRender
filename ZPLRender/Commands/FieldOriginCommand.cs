using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldOriginCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix + "FO", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        if (parts.Length == 2 && int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
        {
            settings.CurrentFieldOriginX = x;
            settings.CurrentFieldOriginY = y;
            settings.CurrentFieldTextOriginX = x;
            settings.CurrentFieldTextOriginY = y;
            settings.CurrentFieldTextOriginIsBaseline = false;
        }
        else
        {
            settings.RecipeErrors.Add($"Invalid ^FO command: {command}");
        }
    }
}

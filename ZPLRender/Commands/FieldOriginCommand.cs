using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldOriginCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith("^FO", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = command[3..].Split(',');
        if (parts.Length == 2 && int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
        {
            settings.CurrentFieldOriginX = x;
            settings.CurrentFieldOriginY = y;
        }
        else
        {
            settings.RecipeErrors.Add($"Invalid ^FO command: {command}");
        }
    }
}

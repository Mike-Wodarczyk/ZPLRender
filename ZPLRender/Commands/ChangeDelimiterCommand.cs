using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class ChangeDelimiterCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "CD", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        if (command.Length == 4)
        {
            settings.CurrentDelimiter = command[3];
        }
        else
        {
            settings.RecipeErrors.Add($"Invalid ^CD command: {command}");
        }
    }
}

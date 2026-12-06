using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class ControlPrefixCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix +  "CT", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        if (command.Length == 4)
        {
            settings.CurrentControlPrefix = command[3];
        }
        else
        {
            settings.RecipeErrors.Add($"Invalid ^CT command: {command}");
        }
    }
}

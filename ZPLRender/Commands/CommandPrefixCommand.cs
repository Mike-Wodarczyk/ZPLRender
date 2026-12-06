using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class CommandPrefixCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith( settings.CurrentCommandPrefix +  "CC", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        if (command.Length == 4)
        {
            settings.CurrentCommandPrefix = command[3];
        }
        else
        {
            settings.RecipeErrors.Add($"Invalid ^CC command: {command}");
        }
    }
}

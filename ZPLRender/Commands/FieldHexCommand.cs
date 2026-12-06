using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldHexCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "FH", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        if (command.Length > 4)
        {
            settings.RecipeErrors.Add($"Invalid ^FH command: {command}");
            return;
        }

        settings.CurrentFieldHexIndicator = command.Length == 4 ? command[3] : '_';
    }
}

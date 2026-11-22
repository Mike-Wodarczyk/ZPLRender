using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldOrientationCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith("^FW", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string orientation = command[3..];
        if (orientation.Length > 1 || (orientation.Length == 1 && !"NRIB".Contains(orientation[0])))
        {
            settings.RecipeErrors.Add($"Invalid ^FW command: {command}");
            return;
        }

        settings.CurrentFieldOrientation = orientation.Length == 0 ? 'N' : orientation[0];
        if (!settings.HasFieldFont)
            settings.CurrentFontOrientation = settings.CurrentFieldOrientation;
    }
}

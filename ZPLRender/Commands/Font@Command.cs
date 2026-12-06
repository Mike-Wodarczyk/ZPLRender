using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FontAtCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "A", StringComparison.Ordinal) && command.StartsWith(settings.CurrentCommandPrefix + "A@", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        if (parts.Length > 0 && parts[0].Length > 2)
        {
            settings.RecipeErrors.Add($"Invalid ^A@ command: {command}");
            return;
        }
       
        settings.CurrentFontOrientation = settings.CurrentFieldOrientation;
        if (parts[0].Length >= 1)
        {
            char orientation = parts[0][0];
            if (!"NRIB".Contains(orientation))
            {
                settings.RecipeErrors.Add($"Invalid ^A@ command: {command}");
                return;
            }
            settings.CurrentFontOrientation = orientation;
        }

        if (parts.Length >= 2)
        {
            if (int.TryParse(parts[1], out int fontHeight))
            {
                settings.CurrentFontHeight = fontHeight;
            }
            else
            {
                settings.RecipeErrors.Add($"Invalid ^A@ command: {command}");
                return;
            }
        }

        if (parts.Length >= 3)
        {
            if (int.TryParse(parts[2], out int fontWidth))
            {
                settings.CurrentFontWidth = fontWidth;
            }
            else
            {
                settings.RecipeErrors.Add($"Invalid ^A@ command: {command}");
                return;
            }
        }

        if (parts.Length >= 4)
        {
            settings.CurrentFontFile = parts[3];
        }

        settings.Operation = "TextFile";
    }
}

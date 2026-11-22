using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FontCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith("^A", StringComparison.Ordinal) && !command.StartsWith("^A@", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 2);
        if (parts[0].Length is < 1 or > 2)
        {
            settings.RecipeErrors.Add($"Invalid ^A0 command: {command}");
            return;
        }

        settings.CurrentFont = parts[0][..1];
        settings.CurrentFontOrientation = settings.CurrentFieldOrientation;
        if (!settings.HasFontDefaults && settings.CurrentFont[0] is >= '1' and <= '9')
        {
            settings.CurrentFontHeight = 12;
            settings.CurrentFontWidth = 0;
        }
        if (parts[0].Length >= 2)
        {
            char orientation = parts[0][1];
            if (!"NRIB".Contains(orientation))
            {
                settings.RecipeErrors.Add($"Invalid ^A0 command: {command}");
                return;
            }
            settings.CurrentFontOrientation = orientation;
        }

        if (parts.Length >= 2 && parts[1].Length > 0)
        {
            if (int.TryParse(parts[1], out int fontHeight))
            {
                settings.CurrentFontHeight = fontHeight;
                if (parts.Length < 3 || parts[2].Length == 0)
                    settings.CurrentFontWidth = 0;
            }
            else
            {
                settings.RecipeErrors.Add($"Invalid ^A0 command: {command}");
                return;
            }
        }

        if (parts.Length >= 3 && parts[2].Length > 0)
        {
            if (int.TryParse(parts[2], out int fontWidth))
            {
                settings.CurrentFontWidth = fontWidth;
                if (parts.Length >= 2 && parts[1].Length == 0)
                    settings.CurrentFontHeight = 0;
            }
            else
            {
                settings.RecipeErrors.Add($"Invalid ^A0 command: {command}");
                return;
            }
        }

        settings.HasFieldFont = true;
        settings.Operation = "Text";
    }
}

using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FontCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith("^A", StringComparison.Ordinal) && !command.StartsWith("^A@", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 2);
        if (parts.Length > 0 && parts[0].Length > 2)
        {
            settings.RecipeErrors.Add($"Invalid ^A0 command: {command}");
            return;
        }

        settings.CurrentFont = parts[0][..1];
        settings.CurrentFontOrientation = settings.CurrentFieldOrientation;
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

        if (parts.Length >= 2)
        {
            if (int.TryParse(parts[1], out int fontHeight))
            {
                settings.CurrentFontHeight = fontHeight;
            }
            else
            {
                settings.RecipeErrors.Add($"Invalid ^A0 command: {command}");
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
                settings.RecipeErrors.Add($"Invalid ^A0 command: {command}");
                return;
            }
        }

        if (settings.FontIdentifiers.TryGetValue(parts[0][..1], out string? fontIdentifier))
        {
            int driveSeparator = fontIdentifier.IndexOf(':');
            string fontFile = driveSeparator >= 0
                ? fontIdentifier[(driveSeparator + 1)..]
                : fontIdentifier;
            if (fontFile.Length == 1)
            {
                settings.CurrentFont = fontFile;
                settings.Operation = "Text";
            }
            else
            {
                settings.CurrentFontFile = fontFile;
                settings.Operation = "TextFile";
            }
        }
        else
        {
            settings.Operation = "Text";
        }
    }
}

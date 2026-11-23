using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class ChangeFontDefaultsCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith("~CF", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        int fontHeight = 9;
        int fontWidth = 5;
        if (parts.Length is < 1 or > 3 || parts[0].Length != 1 ||
            (parts.Length > 1 && (!int.TryParse(parts[1], out fontHeight) || fontHeight <= 0)) ||
            (parts.Length > 2 && (!int.TryParse(parts[2], out fontWidth) || fontWidth <= 0)))
        {
            settings.RecipeErrors.Add($"Invalid ~CF command: {command}");
            return;
        }

        settings.CurrentFont = parts[0];
        settings.CurrentFontHeight = fontHeight;
        settings.CurrentFontWidth = fontWidth;
        settings.CurrentFontOrientation = settings.CurrentFieldOrientation;
        if (settings.FontIdentifiers.TryGetValue(parts[0], out string? fontIdentifier))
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

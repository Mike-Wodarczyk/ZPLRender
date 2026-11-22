using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class ChangeFontDefaultsCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith("^CF", StringComparison.Ordinal) || command.StartsWith("~CF", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        bool legacy = command[0] == '~';
        string font = parts[0].Length == 0 ? "A" : parts[0];
        int fontHeight = legacy ? 9 : 0;
        int fontWidth = legacy ? 5 : 0;
        if (parts.Length > 3 || font.Length != 1 || !char.IsAsciiLetterUpper(font[0]) && !char.IsAsciiDigit(font[0]) ||
            (parts.Length > 1 && parts[1].Length > 0 && (!int.TryParse(parts[1], out fontHeight) || fontHeight < 0 || fontHeight > 32000)) ||
            (parts.Length > 2 && parts[2].Length > 0 && (!int.TryParse(parts[2], out fontWidth) || fontWidth < 0 || fontWidth > 32000)) ||
            (legacy && (parts[0].Length == 0 || parts.Length > 1 && (parts[1].Length == 0 || fontHeight == 0) ||
                parts.Length > 2 && (parts[2].Length == 0 || fontWidth == 0))))
        {
            settings.RecipeErrors.Add($"Invalid {(legacy ? "~CF" : "^CF")} command: {command}");
            return;
        }

        if (fontHeight == 0 && fontWidth == 0)
        {
            fontHeight = font[0] is >= '1' and <= '9' ? 12 : 9;
            fontWidth = font[0] is >= '1' and <= '9' ? 0 : 5;
        }
        settings.DefaultFont = settings.CurrentFont = font;
        settings.DefaultTextHeight = fontHeight;
        settings.DefaultTextWidth = fontWidth;
        settings.HasFontDefaults = true;
        settings.CurrentFontHeight = fontHeight;
        settings.CurrentFontWidth = fontWidth;
        settings.CurrentFontOrientation = settings.CurrentFieldOrientation;
        settings.Operation = "Text";
    }
}

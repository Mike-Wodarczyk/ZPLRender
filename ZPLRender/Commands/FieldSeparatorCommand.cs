using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldSeparatorCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith("^FS", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        settings.CurrentFieldBlock = null;
        settings.CurrentFont = settings.DefaultFont;
        settings.CurrentFontHeight = settings.DefaultTextHeight;
        settings.CurrentFontWidth = settings.DefaultTextWidth;
        settings.CurrentFontOrientation = settings.CurrentFieldOrientation;
        settings.HasFieldFont = false;
        settings.Operation = "Text";
        // settings.CurrentFieldReverse = false;
    }
}

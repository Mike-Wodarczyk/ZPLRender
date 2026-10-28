using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldDataTextFileCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith("^FD", StringComparison.Ordinal) && settings.Operation == "TextFile";

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        settings.Renderer.DrawFieldText(bitmap, command, settings);

        string text = command[3..];
        if (settings.TrueTypeFonts.ContainsKey(settings.CurrentFont))
        {
            TrueTypeFontFile ttf = settings.TrueTypeFonts[settings.CurrentFont];
            MonoBitmap textBM = TrueTypeFontRenderer.RenderFromFontBytes(text, ttf.Bytes, settings.CurrentFontHeight > 0 ? settings.CurrentFontHeight : settings.DefaultFontHeight);

            if (settings.CurrentFontOrientation == 'R')
            {
                textBM.Rotate(270);
            }
            else if (settings.CurrentFontOrientation == 'I')
            {
                textBM.Rotate(90);
            }
            else if (settings.CurrentFontOrientation == 'B')
            {
                textBM.Rotate(180);
            }

            bitmap.Add(textBM, settings.CurrentFieldOriginX, settings.CurrentFieldOriginY);
        }

    }
}

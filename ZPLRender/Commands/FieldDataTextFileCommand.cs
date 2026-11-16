using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldDataTextFileCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith("^FD", StringComparison.Ordinal) && settings.Operation == "TextFile"; // ^A@ command

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        settings.Renderer.DrawFieldText(bitmap, command, settings);

        string text = command[3..];
        if (settings.TrueTypeFonts.ContainsKey(settings.CurrentFont))
        {
            TrueTypeFontFile ttf = settings.TrueTypeFonts[settings.CurrentFont];
            MonoBitmap textBM = TrueTypeFontRenderer.RenderFromFontBytes(text, ttf.Bytes, settings.CurrentFontHeight > 0 ? settings.CurrentFontHeight : settings.DefaultFontHeight);
            int x = settings.CurrentFieldTextOriginX;
            int y = settings.CurrentFieldTextOriginY;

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
                x -= textBM.Height;
            }

            bitmap.Add(textBM, x, y);
        }

    }
}

using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldDataTextFileCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith("^FD", StringComparison.Ordinal) && settings.Operation == "TextFile"; // ^A@ command

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string text = command[3..];
        if (settings.TrueTypeFonts.TryGetValue(settings.CurrentFontFile, out TrueTypeFontFile? ttf))
        {
            MonoBitmap textBM = TrueTypeFontRenderer.RenderFromFontBytes(text, ttf.Bytes, 
                settings.CurrentFontHeight > 0 ? settings.CurrentFontHeight : settings.DefaultFontHeight,
                settings.CurrentFieldBlock);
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
        else
        {
            settings.Renderer.DrawFieldText(bitmap, command, settings);
        }
    }
}

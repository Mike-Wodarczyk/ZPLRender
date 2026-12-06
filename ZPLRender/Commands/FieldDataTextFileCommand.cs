using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldDataTextFileCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "FD", StringComparison.Ordinal) && settings.Operation == "TextFile"; // ^A@ command

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string text = command[3..];
        if (settings.TrueTypeFonts.TryGetValue(settings.CurrentFontFile, out TrueTypeFontFile? ttf))
        {
            int fontHeight = settings.CurrentFontHeight > 0 ? settings.CurrentFontHeight : settings.DefaultFontHeight;
            int lineHeight = fontHeight + ( settings.CurrentFieldBlock is not null ? settings.CurrentFieldBlock.LineSpacing : 0);
            fontHeight *= 2;
            fontHeight /= 3;
            MonoBitmap textBM = TrueTypeFontRenderer.RenderFromFontBytes(text, ttf.Bytes, 
                fontHeight,
                settings.CurrentFieldBlock);
            int x = settings.CurrentFieldTextOriginX;
            int y = settings.CurrentFieldTextOriginY;

            if (settings.CurrentFontOrientation == 'N' && settings.CurrentFieldTextOriginIsBaseline)
            {
                y -= fontHeight;
            }

            if (settings.CurrentFontOrientation == 'B')
            {
                textBM = textBM.Rotate(270);
                y -= textBM.Height;
                if (settings.CurrentFieldTextOriginIsBaseline)
                {
                    x -= textBM.Width - lineHeight + fontHeight + (settings.CurrentFieldBlock?.LineSpacing ?? 0);
                }
            }
            else if (settings.CurrentFontOrientation == 'R')
            {
                textBM = textBM.Rotate(90);
                x -= textBM.Width;
                if (settings.CurrentFieldTextOriginIsBaseline)
                {
                    x += fontHeight;
                }
            }
            else if (settings.CurrentFontOrientation == 'I')
            {
                textBM = textBM.Rotate(180);
                y -= textBM.Height;
                x -= textBM.Width;
                if (settings.CurrentFieldTextOriginIsBaseline)
                {
                    y += fontHeight;
                }
            }

            if (settings.CurrentFieldReverse)
            {
                textBM.Invert();
            }
            if (settings.CurrentLabelReverse)
            {                
                bitmap.Xor(textBM, x, y);
            }
            else
            {
                bitmap.Add(textBM, x, y);
            }
            settings.CurrentFieldBlock = null;
        }
        else
        {
            ZPL2Bitmap.DrawFieldText(bitmap, command, settings);
        }
    }
}

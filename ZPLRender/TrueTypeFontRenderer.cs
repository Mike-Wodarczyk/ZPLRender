using MonochromeBitmap;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.Versioning;

namespace ZPLRender;

[SupportedOSPlatform("windows")]
public static class TrueTypeFontRenderer
{
    public static MonoBitmap Render(string text, string fontFilePath, float fontSizeInPoints)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(fontFilePath);
        if (!float.IsFinite(fontSizeInPoints) || fontSizeInPoints <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fontSizeInPoints), "Font size must be a positive finite number.");
        }
        if (!File.Exists(fontFilePath))
        {
            throw new FileNotFoundException("Font file was not found.", fontFilePath);
        }

        using PrivateFontCollection fonts = new();
        fonts.AddFontFile(fontFilePath);
        if (fonts.Families.Length == 0)
        {
            throw new InvalidDataException("Font file does not contain a usable font.");
        }

        using Font font = new(fonts.Families[0], fontSizeInPoints, FontStyle.Regular, GraphicsUnit.Point);
        using Bitmap measureBitmap = new(1, 1, PixelFormat.Format32bppArgb);
        measureBitmap.SetResolution(96, 96);
        using Graphics measureGraphics = Graphics.FromImage(measureBitmap);
        using StringFormat format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;

        SizeF textSize = measureGraphics.MeasureString(text, font, int.MaxValue, format);
        int width = Math.Max(1, (int)Math.Ceiling(textSize.Width) + 2);
        int height = Math.Max(1, (int)Math.Ceiling(textSize.Height) + 2);
        using Bitmap renderedText = new(width, height, PixelFormat.Format32bppArgb);
        renderedText.SetResolution(96, 96);

        using (Graphics graphics = Graphics.FromImage(renderedText))
        {
            graphics.Clear(Color.White);
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            graphics.DrawString(text, font, Brushes.Black, new PointF(1, 1), format);
        }

        MonoBitmap bitmap = new(width, height);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color pixel = renderedText.GetPixel(x, y);
                if (pixel.R + pixel.G + pixel.B < 384)
                {
                    bitmap.SetPixel(x, y);
                }
            }
        }

        return bitmap;
    }
}

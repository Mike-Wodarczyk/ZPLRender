using MonochromeBitmap;
using System.Text.Json.Serialization;

namespace ZPLRender
{
    public class LocalFont
    {
        [JsonPropertyName("width")]
        public int Width { get; set; }
        [JsonPropertyName("height")]
        public int Height { get; set; }
        [JsonPropertyName("chars")]
        public Dictionary<string, int[]> Chars { get; set; } = [];
        [JsonIgnore]
        private Dictionary<string, MonoBitmap> RenderedFontData { get; set; } = [];

        public MonoBitmap GetRenderedChar(string character)
        {
            if (RenderedFontData.ContainsKey(character))
            {
                return RenderedFontData[character];
            }
            else
            {
                if (Chars.ContainsKey(character))
                {
                    if (RenderedFontData.ContainsKey(character))
                    {
                        return RenderedFontData[character];
                    }
                    int[] bitmapData = Chars[character];
                    MonoBitmap charBitmap = new(Width, Height);
                    for (int y = 0; y < Height; y++)
                    {
                        for (int x = 0; x < Width; x++)
                        {
                            int bitIndex = y * Width + x;
                            if (bitIndex < bitmapData.Length && bitmapData[bitIndex] == 1)
                            {
                                charBitmap.SetPixel(x, y);
                            }
                        }
                    }
                    RenderedFontData[character] = charBitmap;
                    return charBitmap;
                }
                else
                {
                    throw new ArgumentException($"Character '{character}' not found in font.");
                }
            }
        }
    }
}

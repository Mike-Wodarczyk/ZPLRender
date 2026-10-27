using MonochromeBitmap;
using System.Text.Json.Serialization;

namespace ZPLRender
{
    public class LocalFont
    {
        public class CharacterData
        {
            [JsonPropertyName("width")]
            public int Width { get; set; } = -1;

            [JsonPropertyName("height")]
            public int Height { get; set; } = -1;

            [JsonPropertyName("baseline")]
            public int Baseline { get; set; } = -1;

            [JsonPropertyName("space")]
            public int Space { get; set; } = -1;

            [JsonPropertyName("bitmap")]
            public int[] Bitmap { get; set; } = [];
        }


        [JsonPropertyName("width")]
        public int Width { get; set; }
        [JsonPropertyName("height")]
        public int Height { get; set; }
        [JsonPropertyName("baseline")]

        public int Baseline { get; set; } = -1;
        [JsonPropertyName("space")]
        public int Space { get; set; } = 1;

        [JsonPropertyName("chars")]
        public Dictionary<string, CharacterData> Chars { get; set; } = [];
        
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
                    CharacterData charData = Chars[character];
                    int w = charData.Width > 0 ? charData.Width : Width;
                    int h = charData.Height > 0 ? charData.Height : Height;
                    MonoBitmap charBitmap = new(w, h);
                    for (int y = 0; y < charData.Height; y++)
                    {
                        for (int x = 0; x < charData.Width; x++)
                        {
                            int bitIndex = y * Width + x;
                            if (bitIndex < charData.Bitmap.Length && charData.Bitmap[bitIndex] == 1)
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

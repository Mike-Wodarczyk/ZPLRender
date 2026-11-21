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

            [JsonPropertyName("yOffset")]
            public int YOffset { get; set; } = 0;

            [JsonPropertyName("bitmap")]
            public int[] Bitmap { get; set; } = [];

            [JsonPropertyName("bytes")]
            public string[] Bytes { get; set; } = [];
        }

        [JsonPropertyName("isScalable")]
        public bool IsScalable { get; set; }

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
            if (RenderedFontData.TryGetValue(character, out MonoBitmap? value1))
            {
                return value1;
            }
            else
            {
                if (Chars.TryGetValue(character, out CharacterData? charData))
                {
                    int w = charData.Width > 0 ? charData.Width : Width;
                    int h = charData.Height > 0 ? charData.Height : Height;
                    MonoBitmap charBitmap = new(w, h);
                    if (charData.Bytes.Length > 0)
                    {
                        for (int y = 0; y < h; y++)
                        {
                            string line = y < charData.Bytes.Length ? charData.Bytes[y] : "";
                            for (int x = 0; x < w; x++)
                            {
                                char bit = x < line.Length ? line[x] : '0';
                                if (bit == '1')
                                {
                                    charBitmap.SetPixel(x, y);
                                }
                            }
                        }
                    }
                    else
                    {
                        for (int y = 0; y < h; y++)
                        {
                            for (int x = 0; x < w; x++)
                            {
                                int bitIndex = y * Width + x;
                                if (bitIndex < charData.Bitmap.Length && charData.Bitmap[bitIndex] == 1)
                                {
                                    charBitmap.SetPixel(x, y);
                                }
                            }
                        }
                    }
                    RenderedFontData[character] = charBitmap;
                    return charBitmap;
                }
                else
                {
                    return new MonoBitmap(1, 1);
                    throw new ArgumentException($"Character '{character}' not found in font.");
                }
            }
        }
    }
}

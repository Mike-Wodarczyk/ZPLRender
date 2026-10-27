using System.Text.Json;

namespace ZPLRender.Test
{
    [TestClass]
    public sealed class Font0Test
    {
        [TestMethod]
        public void Font0IncludesEveryPrintableAsciiCharacter()
        {
            using Stream stream = typeof(LocalFont).Assembly.GetManifestResourceStream("ZPLRender.Font_0.json")
                ?? throw new InvalidOperationException("Embedded Font_0.json resource was not found.");
            LocalFont font = JsonSerializer.Deserialize<LocalFont>(stream)
                ?? throw new InvalidOperationException("Font_0.json could not be deserialized.");

            string[] expectedCharacters = Enumerable.Range(32, 95)
                .Select(character => ((char)character).ToString())
                .ToArray();

            CollectionAssert.AreEqual(
                expectedCharacters,
                font.Chars.Keys.OrderBy(character => character, StringComparer.Ordinal).ToArray());
            Assert.AreEqual(5, font.Width);
            Assert.AreEqual(9, font.Height);

            foreach (LocalFont.CharacterData charData  in font.Chars.Values)
            {
                Assert.AreEqual(font.Width * font.Height, charData.Bitmap.Length);
                Assert.IsTrue(charData.Bitmap.All(pixel => pixel is 0 or 1));
            }
        }
    }
}

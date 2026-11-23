namespace ZPLRender.Test
{
    [TestClass]
    public sealed class CommandErrorTests
    {
        [TestMethod]
        [DataRow("^AABC", "Invalid ^A0 command: ^AABC")]
        [DataRow("^A0X,1,1", "Invalid ^A0 command: ^A0X,1,1")]
        [DataRow("^A0N,abc", "Invalid ^A0 command: ^A0N,abc")]
        [DataRow("^FO1", "Invalid ^FO command: ^FO1")]
        [DataRow("^CDab", "Invalid ^CD command: ^CDab")]
        [DataRow("^GB1,1", "Invalid ^GB command: ^GB1,1")]
        [DataRow("^GFA,1,1,1", "Invalid command ^GFA. Not enough parameters")]
        [DataRow("^GFA,x,1,1,00", "Invalid command ^GFA,x,1,1")]
        [DataRow("~CF0,abc,5", "Invalid ~CF command: ~CF0,abc,5")]
        [DataRow("~CF0,9,0", "Invalid ~CF command: ~CF0,9,0")]
        [DataRow("^CW0", "Invalid ^CW command: ^CW0")]
        [DataRow("^CW00,0", "Invalid ^CW command: ^CW00,0")]
        [DataRow("^CW#,0", "Invalid ^CW command: ^CW#,0")]
        public void InvalidSplitCommandParametersAreReported(string command, string expectedError)
        {
            ZPL2Bitmap renderer = new();

            renderer.Render($"^XA{command}^XZ", 10, 10);

            Assert.IsTrue(renderer.AnyErrors);
            CollectionAssert.Contains(renderer.Errors.ToArray(), expectedError);
        }

        [TestMethod]
        public void FxCommentIsIgnoredUntilNextCommand()
        {
            ZPL2Bitmap renderer = new();

            var bitmap = renderer.Render("^XA^FX not a command ^FO2,2^GB3,3,1^XZ", 10, 10);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.IsTrue(bitmap.GetPixelBool(2, 2));
        }

        [TestMethod]
        public void ChangeFontDefaultsSetsTheFontUsedByText()
        {
            ZPL2Bitmap renderer = new();

            var defaultFont = renderer.Render("^XA~CF0,18,10^FO0,0^FDAB^FS^XZ", 40, 25);
            var explicitFont = new ZPL2Bitmap().Render("^XA^FO0,0^A0N,18,10^FDAB^FS^XZ", 40, 25);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            for (int y = 0; y < defaultFont.Height; y++)
                for (int x = 0; x < defaultFont.Width; x++)
                    Assert.AreEqual(explicitFont[x, y], defaultFont[x, y], $"Pixel {x},{y}");
        }

        [TestMethod]
        public void ChangeFontDefaultsDoesNotTreatTextTildeAsACommand()
        {
            ZPL2Bitmap renderer = new();

            var defaultFont = renderer.Render("^XA~CF0,9,5^FO0,0^FD~^FS^XZ", 15, 12);
            var explicitFont = new ZPL2Bitmap().Render("^XA~CF0,9,5^FO0,0^A0N,9,5^FD~^FS^XZ", 15, 12);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            for (int y = 0; y < defaultFont.Height; y++)
                for (int x = 0; x < defaultFont.Width; x++)
                    Assert.AreEqual(explicitFont[x, y], defaultFont[x, y], $"Pixel {x},{y}");
        }

        [TestMethod]
        public void ChangeFontMapsAnIdentifierToAFont()
        {
            ZPL2Bitmap renderer = new();

            var mapped = renderer.Render("^XA^CWF,0^FO0,0^AFN,18,10^FDAB^FS^XZ", 40, 25);
            var explicit = new ZPL2Bitmap().Render("^XA^FO0,0^A0N,18,10^FDAB^FS^XZ", 40, 25);

            Assert.IsFalse(renderer.AnyErrors, string.Join(',', renderer.Errors));
            Assert.AreEqual(explicit.CountSetBits(), mapped.CountSetBits());
            for (int y = 0; y < mapped.Height; y++)
                for (int x = 0; x < mapped.Width; x++)
                    Assert.AreEqual(explicit[x, y], mapped[x, y], $"Pixel {x},{y}");
        }
    }
}

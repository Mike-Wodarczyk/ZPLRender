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
        [DataRow("^GB1,1", "Invalid ^GB command: ^GB1,1")]
        [DataRow("^GFA,1,1,1", "Invalid command ^GFA. Not enough parameters")]
        [DataRow("^GFA,x,1,1,00", "Invalid command ^GFA,x,1,1")]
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
    }
}

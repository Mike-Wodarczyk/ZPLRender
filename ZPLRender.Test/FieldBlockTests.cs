using MonochromeBitmap;

namespace ZPLRender.Test
{
    [TestClass]
    public sealed class FieldBlockTests
    {
        private static MonoBitmap Render(string zpl) => new ZPL2Bitmap().Render(zpl, 120, 80);

        private static void AssertSame(MonoBitmap a, MonoBitmap b)
        {
            for (int y = 0; y < a.Height; y++)
                for (int x = 0; x < a.Width; x++)
                    Assert.AreEqual(a[x, y], b[x, y], $"Pixel {x},{y}");
        }

        [TestMethod]
        public void FieldBlockWrapsTextAtWordBoundaries()
        {
            // width 60 with 7 dot steps => 8 chars per line; line height 10 + 2 spacing
            var block = Render("^XA^FO5,5^A0N,10,6^FB60,3,2,L^FDAB CD EFGH IJ^FS^XZ");
            var manual = Render("^XA^FO5,5^A0N,10,6^FDAB CD^FS^FO5,17^A0N,10,6^FDEFGH IJ^FS^XZ");
            AssertSame(manual, block);
        }

        [TestMethod]
        public void FieldBlockExplicitLineBreakAndMaxLines()
        {
            var block = Render("^XA^FO5,5^A0N,10,6^FB100,2,0^FDAB\\&CD\\&EF^FS^XZ");
            var manual = Render("^XA^FO5,5^A0N,10,6^FDAB^FS^FO5,15^A0N,10,6^FDCD^FS^XZ");
            AssertSame(manual, block);
        }

        [TestMethod]
        public void FieldBlockRightJustifies()
        {
            var block = Render("^XA^FO5,5^A0N,10,6^FB70,1,0,R^FDAB^FS^XZ");
            var manual = Render("^XA^FO61,5^A0N,10,6^FDAB^FS^XZ");
            AssertSame(manual, block);
        }

        [TestMethod]
        public void FieldBlockWrapsLongWordsUsingRenderedGlyphSpacing()
        {
            var block = Render("^XA^FO5,25^A0N,10,6^FB21,3,2,L^FDABCDE^FS^XZ");
            var manual = Render("^XA^FO5,25^A0N,10,6^FDABC^FS^FO5,37^A0N,10,6^FDDE^FS^XZ");
            AssertSame(manual, block);
        }

        [TestMethod]
        public void FieldBlockCenterAndHangingIndentApplyToEachLine()
        {
            var block = Render("^XA^FO5,25^A0N,10,6^FB70,2,2,C,8^FDAB\\&CD^FS^XZ");
            var manual = Render("^XA^FO33,25^A0N,10,6^FDAB^FS^FO37,37^A0N,10,6^FDCD^FS^XZ");
            AssertSame(manual, block);
        }

        [TestMethod]
        public void FieldBlockJustifiesWrappedLinesButNotFinalLines()
        {
            var block = Render("^XA^FO5,25^A0N,10,6^FB35,2,0,J^FDA B C D^FS^XZ");
            var manual = Render("^XA^FO5,25^A0N,10,6^FDA B C^FS^FO5,35^A0N,10,6^FDD^FS^XZ");
            AssertSame(manual, block);

            block = Render("^XA^FO5,25^A0N,10,6^FB38,2,0,J^FDA B C D^FS^XZ");
            manual = Render("^XA^FO5,25^A0N,10,6^FDA^FS^FO21,25^A0N,10,6^FDB^FS^FO36,25^A0N,10,6^FDC^FS^FO5,35^A0N,10,6^FDD^FS^XZ");
            AssertSame(manual, block);
        }

        [TestMethod]
        [DataRow('N', 60, 72)]
        [DataRow('R', 48, 60)]
        [DataRow('I', 60, 48)]
        [DataRow('B', 72, 60)]
        public void FieldBlockKeepsTextOriginAcrossOrientations(char orientation, int secondX, int secondY)
        {
            var block = Render($"^XA^FO60,60^A0{orientation},10,6^FB60,3,2,L^FDAB\\&CD^FS^XZ");
            var manual = Render($"^XA^FO60,60^A0{orientation},10,6^FDAB^FS^FO{secondX},{secondY}^A0{orientation},10,6^FDCD^FS^XZ");
            Assert.IsGreaterThan(0, block.CountSetBits());
            AssertSame(manual, block);
        }

        [TestMethod]
        public void ZeroWidthFieldBlockDoesNotChangeText()
        {
            var block = Render("^XA^FO5,25^A0N,10,6^FB0,2,3,R^FDAB CD^FS^XZ");
            var manual = Render("^XA^FO5,25^A0N,10,6^FDAB CD^FS^XZ");
            AssertSame(manual, block);
        }

        [TestMethod]
        public void FieldBlockUsesScaledWidthWhenFontWidthIsOmitted()
        {
            var block = Render("^XA^FO5,25^A0N,18,0^FB33,2,0,L^FDABCDE^FS^XZ");
            var manual = Render("^XA^FO5,25^A0N,18,0^FDABC^FS^FO5,43^A0N,18,0^FDDE^FS^XZ");
            AssertSame(manual, block);
        }

        [TestMethod]
        public void FieldBlockBlankLinesSpacingAndFieldSeparatorAreHonored()
        {
            var block = Render("^XA^FO5,25^A0N,10,6^FB60,3,-2,L^FDA\\&\\&B^FS^FO50,50^FDA B^FS^XZ");
            var manual = Render("^XA^FO5,25^A0N,10,6^FDA^FS^FO5,41^A0N,10,6^FDB^FS^FO50,50^FDA B^FS^XZ");
            AssertSame(manual, block);
        }

        [TestMethod]
        public void InvalidFieldBlockIsReported()
        {
            ZPL2Bitmap renderer = new();
            renderer.Render("^XA^FB10,0^XZ", 10, 10);
            Assert.IsTrue(renderer.AnyErrors);
        }
    }
}

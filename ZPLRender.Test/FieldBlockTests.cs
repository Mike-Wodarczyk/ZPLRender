using MonochromeBitmap;

namespace ZPLRender.Test
{
    [TestClass]
    public sealed class FieldBlockTests
    {
        private static MonoBitmap Render(string zpl) => new ZPL2Bitmap().Render(zpl, 812, 1218);

        [TestMethod]
        public void FieldBlockWrapsTextAtWordBoundaries()
        {
            // width 60 with 7 dot steps => 8 chars per line; line height 10 + 2 spacing
            var rendered = Render("^XA^FO5,5^A0N,40,24^FB120,3,2,L^FDAB CD EFGH IJ^FS^XZ");
            var reference = Render("^XA^FO5,5^A0N,40,24^FDAB CD^FS^FO5,47^A0N,40,24^FDEFGH IJ^FS^XZ");
            TestHelpers.AssertSame(rendered, reference, "FieldBlockWrapsTextAtWordBoundaries");
        }

        [TestMethod]
        public void FieldBlockExplicitLineBreakAndMaxLines()
        {
            var rendered = Render(@"^XA^FO5,5^A0N,40,24^FB100,2,0^FDAB\&CD\&EF^FS^XZ");
            var reference = Render(@"^XA^FO5,5^A0N,40,24^FDAB^FS^FO5,45^A0N,40,24^FDCD^FS^XZ");
            TestHelpers.AssertSame(rendered, reference, "FieldBlockExplicitLineBreakAndMaxLines");
        }

        [TestMethod]
        public void FieldBlockRightJustifies()
        {
            var rendered = Render("^XA^FO5,5^A0N,40,24^FB240,1,0,R^FDAB^FS^XZ");
            var reference = Render("^XA^FO212,5^A0N,40,24^FDAB^FS^XZ");
            TestHelpers.AssertSame(rendered, reference, "FieldBlockRightJustifies");
        }

        [TestMethod]
        public void FieldBlockWrapsLongWordsUsingRenderedGlyphSpacing()
        {
            var rendered = Render("^XA^FO5,25^A0N,10,6^FB21,3,2,L^FDABCDE^FS^XZ");
            var reference = Render("^XA^FO5,25^A0N,10,6^FDABC^FS^FO5,37^A0N,10,6^FDDE^FS^XZ");
            TestHelpers.AssertSame(rendered, reference, "FieldBlockWrapsLongWordsUsingRenderedGlyphSpacing");
        }

        [TestMethod]
        public void FieldBlockCenterAndHangingIndentApplyToEachLine()
        {
            var rendered = Render(@"^XA^FO5,25^A0N,40,24^FB70,2,2,C,8^FDAB\&CD^FS^XZ");
            var reference = Render(@"^XA^FO27,25^A0N,40,24^FDAB^FS^FO24,67^A0N,40,24^FDCD^FS^XZ");
            TestHelpers.AssertSame(rendered, reference, "FieldBlockCenterAndHangingIndentApplyToEachLine");
        }

        [TestMethod]
        public void FieldBlockJustifiesWrappedLinesButNotFinalLines()
        {
            var rendered = Render("^XA^FO5,25^A0N,40,24^FB100,2,0,J^FDA B C D^FS^XZ");
            var reference = Render("^XA^FO5,25^A0N,40,24^FDA B C^FS^FO5,65^A0N,40,24^FDD^FS^XZ");
            TestHelpers.AssertSame(rendered, reference, "FieldBlockJustifiesWrappedLinesButNotFinalLines");

        }

        [TestMethod]
        [DataRow('N', 60, 102,60)]
        [DataRow('R', 18, 60, 60)]
        [DataRow('I', 60, 104, 146)]
        [DataRow('B', 102, 60, 60)]
        public void FieldBlockKeepsTextOriginAcrossOrientations(char orientation, int secondX, int secondY, int thirdY)
        {
            var rendered = Render($@"^XA^FO60,60^A0{orientation},40,24^FB35,3,2,L^FDAB\&CD^FS^XZ");
            var reference = Render($"^XA^FO60,{thirdY}^A0{orientation},40,24^FDAB^FS^FO{secondX},{secondY}^A0{orientation},40,24^FDCD^FS^XZ");
            Assert.IsGreaterThan(0, rendered.CountSetBits());
            TestHelpers.AssertSame(rendered, reference, "FieldBlockKeepsTextOriginAcrossOrientations_" + orientation);
        }

        [TestMethod]
        public void ZeroWidthFieldBlockDoesNotChangeText()
        {
            var block = Render("^XA^FO5,25^A0N,10,6^FB0,2,3,R^FDAB CD^FS^XZ");
            var manual = Render("^XA^FO5,25^A0N,10,6^FDAB CD^FS^XZ");
            TestHelpers.AssertSame(manual, block);
        }

        [TestMethod]
        public void FieldBlockUsesScaledWidthWhenFontWidthIsOmitted()
        {
            var rendered = Render("^XA^FO5,25^A0N,18,0^FB33,2,0,L^FDABCDE^FS^XZ");
            var reference = Render("^XA^FO5,25^A0N,18,0^FDABC^FS^FO5,43^A0N,18,0^FDDE^FS^XZ");
            TestHelpers.AssertSame(rendered, reference, "FieldBlockUsesScaledWidthWhenFontWidthIsOmitted");
        }

        [TestMethod]
        public void FieldBlockBlankLinesSpacingAndFieldSeparatorAreHonored()
        {
            var rendered = Render(@"^XA^FO5,25^A0N,40,24^FB240,3,-2,L^FDA\&\&B^FS^A0N,80,48^FO50,50^FDA B^FS^FO5,20^GB1,10,1^FO1,25^GB10,1,1^XZ");
            var reference = MonoBitmap.ReadBmpFromFile(@"CompareImages\FieldBlockBlankLinesSpacingAndFieldSeparatorAreHonored.bmp");            

            TestHelpers.AssertSame(rendered, reference, "FieldBlockBlankLinesSpacingAndFieldSeparatorAreHonored");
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

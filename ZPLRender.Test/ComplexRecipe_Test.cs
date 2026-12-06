using MonochromeBitmap;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace ZPLRender.Test
{

    [TestClass]
    public class ComplexRecipe_Test
    {

        [TestMethod]
        public void TestComplexRecipe()
        {


            Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("ZPLRender.Test.smiley.bmp");
            if (s == null) Assert.Fail("Embedded resource 'smiley.bmp' not found. Ensure it is added to the project as an embedded resource.");
            MonoBitmap smiley = MonoBitmap.ReadBmpFromStream(s);          
            smiley = smiley.Rotate(270);
            string zplGraphic = ZebraConverter.ToDownloadGraphicFile(smiley,"R","SMILE.BMP");



            string con000Location = Assembly.GetExecutingAssembly().GetManifestResourceNames().Where(rn => rn.Contains("CON000.FNT", StringComparison.CurrentCultureIgnoreCase)).FirstOrDefault()
                ?? throw new InvalidDataException(String.Format("Embedded resource CON000.FNT not found"));
            using Stream strCon000 = Assembly.GetExecutingAssembly().GetManifestResourceStream(con000Location)
                ?? throw new InvalidDataException(String.Format("Embedded resource {0} could not be opened", con000Location));
            string con000cmd = FontFileToZebraCommand.LoadFontFileCommand("CON000.FNT", strCon000);




            string zpl = @$"^XA           
            {zplGraphic}
            {con000cmd}
            
^MMT
~JS^LT0^MNW^PON^PMN^LH0,0
^JMA
^LRN
^CI28
^MMT
^MTD
~SD15
^JZN
^PW812
^LL1218
^LS0
^FT9,200
^XGR:SMILE.GRF,2,2^FS


^FO180,1
^GB26,195,13^FS
^FT200,170
^LRY
^A@B,20,0,CON000.FNT
^FDTest Company^FS
^LRN


^FT157,1190^A@B,45,0,CON000.FNT
^FB950,3,0
^FDMy Product to cure world ills. Try to have enough text to flow to three lines.  Have I gotten there yet?^FS

^FT245,1190^A@B,34,0,CON000.FNT
^FDSKU:^FS
^FT249,1040^A@B,50,0,CON000.FNT
^FDZ123B456^FS


^BY3,2,121^FT744,590
^BUB,121,Y,N
^FD015363223485^FS

^FX HELP HERE
^FT778,1062^A@B,36,0,CON000.FNT
^FB280,1,0,C
^FD102536322383^FS

^BY3,3,121
^FT744,1090^BCB,121,N,N,N,A
^FD102536322383^FS

^FO616,700^GB135,450,8^FS

^FT481,1190^A@B,34,0,CON000.FNT
^FDLot#:^FS
^FT497,1040^A@B,60,0,CON000.FNT
^FDABC123^FS

^FT543,1190^A@B,34,0,CON000.FNT
^FDSerial#:^FS
^FT543,1030^A@B,34,0,CON000.FNT
^FD0003^SFdddddd^FS

^FT583,1190^A@B,34,0,CON000.FNT
^FDBest By:^FS
^FT583,1030^A@B,34,0,CON000.FNT
^FD2029-11-13^FS

^FT583,718^A@B,34,0,CON000.FNT
^FDMFG:^FS
^FT583,635^A@B,34,0,CON000.FNT
^FD2020-03-18^FS


^FO675,150^GB21,1,1^FS
^FO685,140^GB1,21,1^FS

^FT685,150
^A@B,200,0,CON000.FNT
^FB50,2,-70,L,0
^FDZZ^FS

^LRY
^FO700,4
^GB200,200,100^FS
^FT790,200
^A@B,90,0,CON000.FNT
^FB200,1,0,C,0
^FDUSA^FS
^LRN
 
^BY3,2,82
^FT351,1190
^BCB,,Y,N,N,D
^FD(10)000002(11)0253632238(21)ABC123^SF%%%%dddddd^FS
 
^FO10,192^GB192,1020,8^FS

^FO407,200^GB198,1012,8^FS

^FO597,200^GB218,1012,8^FS

^FO407,5^GB407,201,8^FS


^CI0
^PQ1
            ^XZ";


//            zpl = @$"^XA           

//^FO200,11
//^GB10,190,10^FS
//^FT220,170
//^LRY
//^A@B,20,0,CON000.FNT
//^FDTest Company^FS
//^LRN
//^PQ1
//            ^XZ";



            ZPL2Bitmap zpl2Bitmap = new();
            MonoBitmap bitmap = zpl2Bitmap.Render(zpl, 820, 1225);


            if (!string.IsNullOrEmpty(TestSettings.ImageOutputPath))
                bitmap.SavePng(Path.Combine(TestSettings.ImageOutputPath,@"ComplexRecipe_Test.png"));

            if (zpl2Bitmap.AnyErrors)
            {
                Assert.Fail(string.Join(',', zpl2Bitmap.Errors));
            }

        }


    }
}

using System;
using System.IO;
using MonochromeBitmap;

namespace SmileyGenerator
{
    internal static class Program
    {
        private static void Main()
        {
            var bm = new MonoBitmap(100, 100);
            // border thickness
            int t = 3;
            // draw border
            for (int i = 0; i < t; i++)
            {
                bm.DrawHorizontalLine(0, i, 100, true);
                bm.DrawHorizontalLine(0, 100 - 1 - i, 100, true);
                bm.DrawVerticalLine(i, 0, 100, true);
                bm.DrawVerticalLine(100 - 1 - i, 0, 100, true);
            }

            // eyes (6x6)
            bm.FillRect(30, 34, 6, 6, true);
            bm.FillRect(63, 34, 6, 6, true);

            // nose (small)
            bm.FillRect(48, 45, 4, 4, true);

            // mouth: a simple arc made of horizontal segments to look like a smile
            bm.DrawHorizontalLine(36, 62, 2, true);
            bm.DrawHorizontalLine(39, 63, 4, true);
            bm.DrawHorizontalLine(44, 64, 8, true);
            bm.DrawHorizontalLine(54, 64, 8, true);
            bm.DrawHorizontalLine(62, 63, 4, true);
            bm.DrawHorizontalLine(66, 62, 2, true);

            // Save into test project's Assets folder
            var assetsDir = Path.Combine("ZPLRender.Test", "Assets");
            Directory.CreateDirectory(assetsDir);

            var pngPath = Path.Combine(assetsDir, "smiley.png");
            bm.SavePng(pngPath);

            var bmpPath = Path.Combine(assetsDir, "smiley.bmp");
            using (var fs2 = File.Open(bmpPath, FileMode.Create, FileAccess.Write))
            {
                bm.Save(bmpPath);
            }

            Console.WriteLine($"Generated {pngPath} and {bmpPath}");
        }
    }
}

using System;
using System.IO;
using MonochromeBitmap;

// Simple utility to generate a 100x100 monochrome bitmap with a square border and a smiley face.
// Run with: dotnet run --project Tools (if you add a project), or compile against the solution.

class GenerateSmiley
{
    static void Main()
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

        // Save
        Directory.CreateDirectory("Assets");
        var pngPath = Path.Combine("Assets", "smiley.png");
        bm.SavePng(pngPath);

        // Also write BMP for convenience
        bm.Save("Assets/smiley.bmp");

        Console.WriteLine("Generated Assets/smiley.png and Assets/smiley.bmp");
    }
}

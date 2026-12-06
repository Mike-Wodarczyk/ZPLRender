using System;
using System.IO;
using System.Text;
using MonochromeBitmap;

namespace ZPLRender.Test
{
    internal static class ZebraConverter
    {
        public static string ToDownloadGraphicFile(MonoBitmap bmp, string drive, string fileName)
        {
            return ToZplCmd(bmp, $"~DG{drive.ToUpper()}:{fileName.Replace(".bmp",".GRF", StringComparison.InvariantCultureIgnoreCase).ToUpper()}");
        }

        public static string ToZplInlineGraphic(MonoBitmap bmp)
        {
            return ToZplCmd(bmp, "^GFA");
        }

        // Convert MonoBitmap to ZPL ^GFA command string (uncompressed hex)
        private static string ToZplCmd(MonoBitmap bmp, string cmdPrefix)
        {
            if (bmp == null) throw new ArgumentNullException(nameof(bmp));
            int width = bmp.Width;
            int height = bmp.Height;
            int bytesPerRow = (width + 7) / 8;
            int totalBytes = bytesPerRow * height;

            var sb = new StringBuilder();
            // Build hex data row by row (top to bottom)
            for (int y = 0; y < height; y++)
            {
                for (int by = 0; by < bytesPerRow; by++)
                {
                    byte b = 0;
                    for (int bit = 0; bit < 8; bit++)
                    {
                        int x = by * 8 + bit;
                        bool pixel = false;
                        if (x < width) pixel = bmp.GetPixelBool(x, y);
                        if (pixel)
                        {
                            // MSB is leftmost in the byte
                            b |= (byte)(1 << (7-bit));
                        }
                    }
                    sb.Append(b.ToString("X2"));
                }
            }

            string hex = sb.ToString();
            // ^GFA,total_bytes,bytes_per_row,rows,hexdata
            if (cmdPrefix.StartsWith("~DG"))
            {
                // For ~DG, the format is: ~DGd:o.x,t,r,data
                // where d = drive, o = object name, x = extension, t = total bytes, r = bytes per row, data = hex
                return $"{cmdPrefix},{totalBytes},{bytesPerRow},{hex}";
            }
            return $"{cmdPrefix},{totalBytes},1,{bytesPerRow},{hex}";
        }

     
    }
}

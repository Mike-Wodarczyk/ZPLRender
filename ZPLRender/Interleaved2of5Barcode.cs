using System.Text;

namespace ZPLRender
{
    internal static class Interleaved2of5Barcode
    {
        private static readonly string[] DigitPatterns =
        [
            "00110", "10001", "01001", "11000", "00101",
            "10100", "01100", "00011", "10010", "01010"
        ];

        internal static string Encode(string data, bool addCheckDigit, out string encodedData)
        {
            if (data.Length == 0 || data.Any(digit => !char.IsAsciiDigit(digit)))
            {
                throw new ArgumentException("Interleaved 2 of 5 data must contain digits.", nameof(data));
            }

            encodedData = addCheckDigit ? data + CalculateCheckDigit(data) : data;

            if (encodedData.Length % 2 != 0)
            {
                encodedData = "0" + encodedData;
            }

            StringBuilder pattern = new();
            pattern.Append("NNNN");
            for (int i = 0; i < encodedData.Length; i += 2)
            {
                string bars = DigitPatterns[encodedData[i] - '0'];
                string spaces = DigitPatterns[encodedData[i + 1] - '0'];
                for (int j = 0; j < bars.Length; j++)
                {
                    pattern.Append(bars[j] == '1' ? 'W' : 'N');
                    pattern.Append(spaces[j] == '1' ? 'W' : 'N');
                }
            }

            return pattern.Append("WNN").ToString();
        }

        private static char CalculateCheckDigit(string data)
        {
            int sum = 0;
            for (int i = data.Length - 1, weight = 3; i >= 0; i--, weight = 4 - weight)
            {
                sum += (data[i] - '0') * weight;
            }

            return (char)('0' + (10 - sum % 10) % 10);
        }
    }
}

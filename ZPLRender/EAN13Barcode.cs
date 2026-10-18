namespace ZPLRender
{
    internal static class EAN13Barcode
    {
        private static readonly string[] LeftDigitPatterns =
        [
            "0001101", "0011001", "0010011", "0111101", "0100011",
            "0110001", "0101111", "0111011", "0110111", "0001011"
        ];

        private static readonly string[] FirstDigitParity =
        [
            "LLLLLL", "LLGLGG", "LLGGLG", "LLGGGL", "LGLLGG",
            "LGGLLG", "LGGGLL", "LGLGLG", "LGLGGL", "LGGLGL"
        ];

        internal static string Encode(string data, out string digits)
        {
            if (data.Length is not (12 or 13) || data.Any(digit => !char.IsAsciiDigit(digit)))
            {
                throw new ArgumentException("EAN-13 data must contain 12 or 13 digits.", nameof(data));
            }

            string dataDigits = data[..12];
            char checkDigit = (char)('0' + CalculateCheckDigit(dataDigits));
            if (data.Length == 13 && data[12] != checkDigit)
            {
                throw new ArgumentException("The EAN-13 check digit is invalid.", nameof(data));
            }

            digits = dataDigits + checkDigit;
            string pattern = "101";
            string parity = FirstDigitParity[digits[0] - '0'];
            for (int i = 1; i <= 6; i++)
            {
                string digitPattern = LeftDigitPatterns[digits[i] - '0'];
                pattern += parity[i - 1] == 'G' ? Complement(digitPattern) : digitPattern;
            }

            pattern += "01010";
            for (int i = 7; i <= 12; i++)
            {
                pattern += Complement(LeftDigitPatterns[digits[i] - '0']);
            }

            return pattern + "101";
        }

        private static int CalculateCheckDigit(string digits)
        {
            int sum = 0;
            for (int i = 0; i < digits.Length; i++)
            {
                sum += (digits[i] - '0') * (i % 2 == 0 ? 1 : 3);
            }

            return (10 - sum % 10) % 10;
        }

        private static string Complement(string pattern)
        {
            return string.Create(pattern.Length, pattern, static (result, source) =>
            {
                for (int i = 0; i < source.Length; i++)
                {
                    result[i] = source[i] == '1' ? '0' : '1';
                }
            });
        }
    }
}

namespace ZPLRender
{
    internal static class UpcABarcode
    {
        private static readonly string[] LeftDigitPatterns =
        [
            "0001101", "0011001", "0010011", "0111101", "0100011",
            "0110001", "0101111", "0111011", "0110111", "0001011"
        ];

        internal static string Encode(string data)
        {
            if (data.Length is not (11 or 12) || data.Any(digit => !char.IsAsciiDigit(digit)))
            {
                throw new ArgumentException($"UPC-A data must contain 11 or 12 digits. '{data}'.", nameof(data));
            }

            string digits = data[..11];
            char checkDigit = (char)('0' + CalculateCheckDigit(digits));
            if (data.Length == 12 && data[11] != checkDigit)
            {
                throw new ArgumentException($"The UPC-A check digit is invalid expect {checkDigit} found {data[11]} in {data}.", nameof(data));
            }

            digits += checkDigit;
            string pattern = "101";
            foreach (char digit in digits[..6])
            {
                pattern += LeftDigitPatterns[digit - '0'];
            }

            pattern += "01010";
            foreach (char digit in digits[6..])
            {
                pattern += Complement(LeftDigitPatterns[digit - '0']);
            }

            return pattern + "101";
        }

        internal static int CalculateCheckDigit(string digits)
        {
            int sum = 0;
            for (int i = 0; i < digits.Length; i++)
            {
                sum += (digits[i] - '0') * (i % 2 == 0 ? 3 : 1);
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

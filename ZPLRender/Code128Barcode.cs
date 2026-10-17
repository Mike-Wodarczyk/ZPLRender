namespace ZPLRender
{
    internal static class Code128Barcode
    {
        internal static readonly string[] Patterns =
        [
            "212222", "222122", "222221", "121223", "121322", "131222", "122213", "122312", "132212", "221213",
            "221312", "231212", "112232", "122132", "122231", "113222", "123122", "123221", "223211", "221132",
            "221231", "213212", "223112", "312131", "311222", "321122", "321221", "312212", "322112", "322211",
            "212123", "212321", "232121", "111323", "131123", "131321", "112313", "132113", "132311", "211313",
            "231113", "231311", "112133", "112331", "132131", "113123", "113321", "133121", "313121", "211331",
            "231131", "213113", "213311", "213131", "311123", "311321", "331121", "312113", "312311", "332111",
            "314111", "221411", "431111", "111224", "111422", "121124", "121421", "141122", "141221", "112214",
            "112412", "122114", "122411", "142112", "142211", "241211", "221114", "413111", "241112", "134111",
            "111242", "121142", "121241", "114212", "124112", "124211", "411212", "421112", "421211", "212141",
            "214121", "412121", "111143", "111341", "131141", "114113", "114311", "411113", "411311", "113141",
            "114131", "311141", "411131", "211412", "211214", "211232", "2331112"
        ];

        internal static int[] Encode(string data)
        {
            if (data.Length == 0)
            {
                throw new ArgumentException("The barcode data cannot be empty.", nameof(data));
            }

            foreach (char value in data)
            {
                if (value > 127)
                {
                    throw new ArgumentException($"Character {(int)value} is not supported.", nameof(data));
                }
            }

            int digitRun = CountDigits(data, 0);
            int codeSet = digitRun >= 4 ? 99 : data[0] < ' ' ? 101 : 100;
            List<int> codewords = [codeSet == 99 ? 105 : codeSet == 101 ? 103 : 104];

            for (int position = 0; position < data.Length;)
            {
                digitRun = CountDigits(data, position);
                if (codeSet != 99 && digitRun >= 4)
                {
                    codewords.Add(99);
                    codeSet = 99;
                    continue;
                }

                if (codeSet == 99)
                {
                    if (position + 1 < data.Length &&
                        char.IsAsciiDigit(data[position]) &&
                        char.IsAsciiDigit(data[position + 1]))
                    {
                        codewords.Add((data[position] - '0') * 10 + data[position + 1] - '0');
                        position += 2;
                        continue;
                    }

                    codeSet = data[position] < ' ' ? 101 : 100;
                    codewords.Add(codeSet);
                    continue;
                }

                char current = data[position];
                if ((codeSet == 101 && current > '_') || (codeSet == 100 && current < ' '))
                {
                    codeSet = codeSet == 101 ? 100 : 101;
                    codewords.Add(codeSet);
                    continue;
                }

                codewords.Add(codeSet == 101
                    ? current < ' ' ? current + 64 : current - ' '
                    : current - ' ');
                position++;
            }

            int checksum = codewords[0];
            for (int i = 1; i < codewords.Count; i++)
            {
                checksum += codewords[i] * i;
            }
            codewords.Add(checksum % 103);
            codewords.Add(106);
            return codewords.ToArray();
        }

        private static int CountDigits(string data, int start)
        {
            int position = start;
            while (position < data.Length && char.IsAsciiDigit(data[position]))
            {
                position++;
            }
            return position - start;
        }
    }
}

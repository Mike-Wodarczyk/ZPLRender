using MonochromeBitmap;

namespace ZPLRender
{
    internal sealed class GlobalSettings
    {
        internal ZPL2Bitmap Renderer { get; set; } = null!;
        public bool CurrentBarcodePrintInterpretationLine { get; internal set; }
        public bool CurrentBarcodeDefaultPrintInterpretationLine { get; internal set; } = true;
        public bool CurrentBarcodeDefaultPrintInterpretationLineAbove { get; internal set; } = false;
        public bool CurrentBarcodePrintInterpretationLineAbove { get; internal set; }

        internal int CurrentFieldOriginX;
        internal int CurrentFieldOriginY;
        internal int CurrentFieldTextOriginX;
        internal int CurrentFieldTextOriginY;
        internal bool CurrentFieldTextOriginIsBaseline;
        internal char CurrentCommandPrefix = '^';
        internal char CurrentControlPrefix = '~';
        internal char CurrentDelimiter = ',';
        internal int CurrentFontHeight;
        internal int DefaultFontHeight = 10;
        internal int CurrentFontWidth;
        internal string CurrentFontFile = "";
        internal string CurrentFont = "0";
        internal char CurrentFieldOrientation = 'N';
        internal bool CurrentLabelReverse;
        internal bool CurrentFieldReverse;
        internal char? CurrentFieldHexIndicator;
        internal char CurrentFontOrientation = 'N';
        internal readonly Dictionary<string, LocalFont> Fonts = [];
        internal readonly Dictionary<string, TrueTypeFontFile> TrueTypeFonts = [];
        internal readonly Dictionary<string, LocalGraphic> DownloadedGraphics = [];
        internal FieldBlock? CurrentFieldBlock;
        internal string Operation = "";
        internal readonly List<string> RecipeErrors = [];
        internal char CurrentBarcodeOrientation = 'N';
        internal int CurrentBarcodeHeight = 10;
        internal bool CurrentUPCPrintInterpretation = true;
        internal bool CurrentUPCInterpretationAbove;
        internal bool CurrentUPCPrintCheckDigit = true;
        internal bool CurrentEAN13PrintInterpretation = true;
        internal bool CurrentEAN13InterpretationAbove;
        internal bool CurrentInterleaved2of5PrintInterpretation = true;
        internal bool CurrentInterleaved2of5InterpretationAbove;
        internal bool CurrentInterleaved2of5AddCheckDigit;
        internal int CurrentBarcodeDefaultBarWidth = 2;
        internal double CurrentBarcodeDefaultSpaceRatio = 3;
        internal int CurrentBarcodeDefaultHeight = 10;
        internal int CurrentDataMatrixModuleSize = 10;
        internal int CurrentDataMatrixColumns;
        internal int CurrentDataMatrixRows;
        internal int CurrentQRModuleSize = 3;
        internal char CurrentQRErrorCorrection;
        internal int CurrentQRMask = 7;

        internal string[] SplitParameters(string command, int startIndex) =>
            command[startIndex..].Split(CurrentDelimiter);
    }

    internal record LocalGraphic(int Lenth, int BytesPerRow, string Data);

    internal interface IZPLCommand
    {
        bool IsMatch(string command, GlobalSettings settings);
        void Execute(MonoBitmap bitmap, GlobalSettings settings, string command);
    }
}

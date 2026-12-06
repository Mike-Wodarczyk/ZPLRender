using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class Interleaved2of5Command : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix + "B2", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        char orientation = parts[0].Length > 0 ? parts[0][0] : settings.CurrentFieldOrientation;
        int height = settings.CurrentBarcodeDefaultHeight;
        char printInterpretation = parts.Length > 2 && parts[2].Length > 0 ? parts[2][0] : 'Y';
        char interpretationAbove = parts.Length > 3 && parts[3].Length > 0 ? parts[3][0] : 'N';
        char addCheckDigit = parts.Length > 4 && parts[4].Length > 0 ? parts[4][0] : 'N';
        if (parts.Length > 5 || parts[0].Length > 1 || !"NRIB".Contains(orientation) ||
            (parts.Length > 1 && parts[1].Length > 0 &&
             (!int.TryParse(parts[1], out height) || height <= 0 || height > 32000)) ||
            (parts.Length > 2 && parts[2].Length > 1) ||
            (parts.Length > 3 && parts[3].Length > 1) ||
            (parts.Length > 4 && parts[4].Length > 1) ||
            !"YN".Contains(printInterpretation) ||
            !"YN".Contains(interpretationAbove) ||
            !"YN".Contains(addCheckDigit))
        {
            settings.RecipeErrors.Add($"Invalid ^B2 command: {command}");
            return;
        }

        settings.CurrentBarcodeOrientation = orientation;
        settings.CurrentBarcodeHeight = height;
        settings.CurrentInterleaved2of5PrintInterpretation = printInterpretation == 'Y';
        settings.CurrentInterleaved2of5InterpretationAbove = interpretationAbove == 'Y';
        settings.CurrentInterleaved2of5AddCheckDigit = addCheckDigit == 'Y';
        settings.Operation = "Interleaved2of5Barcode";
    }
}

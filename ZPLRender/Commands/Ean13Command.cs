using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class Ean13Command : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix + "BE", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        char orientation = parts[0].Length > 0 ? parts[0][0] : settings.CurrentFieldOrientation;
        int height = 10;
        char printInterpretation = parts.Length > 2 && parts[2].Length > 0 ? parts[2][0] : 'Y';
        char interpretationAbove = parts.Length > 3 && parts[3].Length > 0 ? parts[3][0] : 'N';
        if (!"NRIB".Contains(orientation) ||
            (parts.Length > 1 && parts[1].Length > 0 &&
             (!int.TryParse(parts[1], out height) || height <= 0 || height > 32000)) ||
            parts[0].Length > 1 || (parts.Length > 2 && parts[2].Length > 1) ||
            (parts.Length > 3 && parts[3].Length > 1) ||
            !"YN".Contains(printInterpretation) || !"YN".Contains(interpretationAbove) ||
            parts.Length > 4)
        {
            settings.RecipeErrors.Add($"Invalid ^BE command: {command}");
            return;
        }

        settings.CurrentBarcodeOrientation = orientation;
        settings.CurrentBarcodeHeight = height;
        settings.CurrentEAN13PrintInterpretation = printInterpretation == 'Y';
        settings.CurrentEAN13InterpretationAbove = interpretationAbove == 'Y';
        settings.Operation = "EAN13Barcode";
    }
}

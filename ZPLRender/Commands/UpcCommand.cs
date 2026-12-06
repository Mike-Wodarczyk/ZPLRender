using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class UpcCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix + "BU", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        char orientation = parts[0].Length > 0 ? parts[0][0] : settings.CurrentFieldOrientation;        
        if (!int.TryParse(parts[1], out int height))
        {
            height = settings.CurrentBarcodeDefaultHeight;
        }
        char printInterpretation = parts.Length > 2 && parts[2].Length > 0 ? parts[2][0] : 'Y';
        char interpretationAbove = parts.Length > 3 && parts[3].Length > 0 ? parts[3][0] : 'N';
        char printCheckDigit = parts.Length > 4 && parts[4].Length > 0 ? parts[4][0] : 'Y';


        if (!"NRIB".Contains(orientation) ||
            (parts.Length > 1 && parts[1].Length > 0 &&
             (!int.TryParse(parts[1], out height) || height <= 0 || height > 9999)) ||
            parts[0].Length > 1 || (parts.Length > 2 && parts[2].Length > 1) ||
            (parts.Length > 3 && parts[3].Length > 1) ||
            (parts.Length > 4 && parts[4].Length > 1) ||
            !"YN".Contains(printInterpretation) || !"YN".Contains(interpretationAbove) ||
            !"YN".Contains(printCheckDigit) || parts.Length > 5)
        {
            settings.RecipeErrors.Add($"Invalid ^BU command: {command}");
            return;
        }

        settings.CurrentBarcodeOrientation = orientation;
        settings.CurrentBarcodeHeight = height;
        settings.CurrentUPCPrintInterpretation = printInterpretation == 'Y';
        settings.CurrentUPCInterpretationAbove = interpretationAbove == 'Y';
        settings.CurrentUPCPrintCheckDigit = printCheckDigit == 'Y';
        settings.Operation = "UPCBarcode";
    }
}

using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class Code128Command : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix + "BC", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        char orientation = parts[0].Length > 0 ? parts[0][0] : settings.CurrentFieldOrientation;
        int height = 0;
        if (!"NRIB".Contains(orientation) ||
            (parts.Length > 1 && parts[1].Length > 0 &&
             (!int.TryParse(parts[1], out height) || height <= 0)))
        {
            settings.RecipeErrors.Add($"Invalid ^BC command: {command}");
            return;
        }

        settings.CurrentBarcodeOrientation = orientation;
        settings.CurrentBarcodeHeight = height == 0 ? settings.CurrentBarcodeDefaultHeight : height;

        if (parts.Length > 2 && parts[2].Length > 0)
        {
            settings.CurrentBarcodePrintInterpretationLine = parts[2][0] == 'Y';
        }
        else
        {
            settings.CurrentBarcodePrintInterpretationLine = settings.CurrentBarcodeDefaultPrintInterpretationLine;
        }

        if (parts.Length > 3 && parts[3].Length > 0)
        {
            settings.CurrentBarcodePrintInterpretationLineAbove = parts[3][0] == 'Y';
        }
        else
        {
            settings.CurrentBarcodePrintInterpretationLineAbove = settings.CurrentBarcodeDefaultPrintInterpretationLineAbove;
        }

        settings.Operation = "Barcode";
    }
}

using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class Code128Command : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith("^BC", StringComparison.Ordinal);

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
        settings.Operation = "Barcode";
    }
}

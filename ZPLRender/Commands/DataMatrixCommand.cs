using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class DataMatrixCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix + "BX", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        char orientation = parts[0].Length > 0 ? parts[0][0] : settings.CurrentFieldOrientation;
        int moduleSize = 10;
        int quality = 200;
        int columns = 0;
        int rows = 0;
        bool valid = parts.Length <= 5 && "NRIB".Contains(orientation) && parts[0].Length <= 1;
        if (parts.Length > 1 && parts[1].Length > 0 &&
            (!int.TryParse(parts[1], out moduleSize) || moduleSize <= 0))
            valid = false;
        if (parts.Length > 2 && parts[2].Length > 0 &&
            (!int.TryParse(parts[2], out quality) || quality != 200))
            valid = false;
        if (parts.Length > 3 && parts[3].Length > 0 && !int.TryParse(parts[3], out columns))
            valid = false;
        if (parts.Length > 4 && parts[4].Length > 0 && !int.TryParse(parts[4], out rows))
            valid = false;
        if (columns < 0 || rows < 0 || (columns == 0) != (rows == 0))
            valid = false;
        if (!valid)
        {
            settings.RecipeErrors.Add($"Invalid ^BX command: {command}");
            return;
        }

        settings.CurrentBarcodeOrientation = orientation;
        settings.CurrentDataMatrixModuleSize = moduleSize;
        settings.CurrentDataMatrixColumns = columns;
        settings.CurrentDataMatrixRows = rows;
        settings.Operation = "DataMatrix";
    }
}

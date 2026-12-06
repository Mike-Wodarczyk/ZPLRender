using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class QrCodeCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix + "BQ", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        char orientation = parts[0].Length > 0 ? parts[0][0] : settings.CurrentFieldOrientation;
        int model = 2;
        int moduleSize = 3;
        char correction = '\0';
        int mask = 7;
        bool valid = parts.Length <= 5 && "NRIB".Contains(orientation) && parts[0].Length <= 1;
        if (parts.Length > 1 && parts[1].Length > 0 &&
            (!int.TryParse(parts[1], out model) || model != 2))
            valid = false;
        if (parts.Length > 2 && parts[2].Length > 0 &&
            (!int.TryParse(parts[2], out moduleSize) || moduleSize is < 1 or > 10))
            valid = false;
        if (parts.Length > 3 && parts[3].Length > 0)
        {
            if (parts[3].Length != 1 || !"LMQH".Contains(parts[3][0]))
                valid = false;
            else
                correction = parts[3][0];
        }
        if (parts.Length > 4 && parts[4].Length > 0 &&
            (!int.TryParse(parts[4], out mask) || mask is < 0 or > 7))
            valid = false;
        if (!valid)
        {
            settings.RecipeErrors.Add($"Invalid ^BQ command: {command}");
            return;
        }

        settings.CurrentBarcodeOrientation = orientation;
        settings.CurrentQRModuleSize = moduleSize;
        settings.CurrentQRErrorCorrection = correction;
        settings.CurrentQRMask = mask;
        settings.Operation = "QRCode";
    }
}

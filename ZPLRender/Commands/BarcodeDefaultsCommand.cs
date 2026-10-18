using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class BarcodeDefaultsCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith("^BY", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        int narrowWidth = settings.CurrentInterleaved2of5NarrowWidth;
        double wideRatio = settings.CurrentInterleaved2of5WideRatio;
        int defaultHeight = settings.CurrentInterleaved2of5DefaultHeight;
        if (parts.Length > 3 ||
            (parts.Length > 0 && parts[0].Length > 0 &&
             (!int.TryParse(parts[0], out narrowWidth) || narrowWidth is < 1 or > 10)) ||
            (parts.Length > 1 && parts[1].Length > 0 &&
             (!double.TryParse(parts[1], System.Globalization.NumberStyles.AllowDecimalPoint,
                 System.Globalization.CultureInfo.InvariantCulture, out wideRatio) ||
              wideRatio is < 2 or > 3)) ||
            (parts.Length > 2 && parts[2].Length > 0 &&
             (!int.TryParse(parts[2], out defaultHeight) || defaultHeight is < 1 or > 32000)))
        {
            settings.RecipeErrors.Add($"Invalid ^BY command: {command}");
            return;
        }

        settings.CurrentInterleaved2of5NarrowWidth = narrowWidth;
        settings.CurrentInterleaved2of5WideRatio = wideRatio;
        settings.CurrentInterleaved2of5DefaultHeight = defaultHeight;
    }
}

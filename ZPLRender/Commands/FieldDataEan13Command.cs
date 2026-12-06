using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldDataEan13Command : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "FD", StringComparison.Ordinal) && settings.Operation == "EAN13Barcode";

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command) =>
        ExecuteBarcode(settings, () => settings.Renderer.DrawEAN13(bitmap, command[3..]));
}

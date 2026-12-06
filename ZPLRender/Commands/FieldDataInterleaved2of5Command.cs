using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldDataInterleaved2of5Command : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "FD", StringComparison.Ordinal) && settings.Operation == "Interleaved2of5Barcode";

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command) =>
        ExecuteBarcode(settings, () => settings.Renderer.DrawInterleaved2of5(bitmap, command[3..]));
}

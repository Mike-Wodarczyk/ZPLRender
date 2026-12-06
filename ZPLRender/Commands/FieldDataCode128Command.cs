using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldDataCode128Command : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "FD", StringComparison.Ordinal) && settings.Operation == "Barcode";

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command) =>
        ExecuteBarcode(settings, () => settings.Renderer.DrawCode128(bitmap, command[3..]));
}

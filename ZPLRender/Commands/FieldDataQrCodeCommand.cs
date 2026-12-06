using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldDataQrCodeCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "FD", StringComparison.Ordinal) && settings.Operation == "QRCode";

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command) =>
        ExecuteBarcode(settings, () => settings.Renderer.DrawQRCode(bitmap, command[3..]));
}

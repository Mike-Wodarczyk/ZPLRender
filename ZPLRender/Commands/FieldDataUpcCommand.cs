using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldDataUpcCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "FD", StringComparison.Ordinal) && settings.Operation == "UPCBarcode";

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command) =>
        ExecuteBarcode(settings, () => settings.Renderer.DrawUPCA(bitmap, command[3..]));
}

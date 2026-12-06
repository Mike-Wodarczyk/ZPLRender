using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldDataDataMatrixCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "FD", StringComparison.Ordinal) && settings.Operation == "DataMatrix";

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command) =>
        ExecuteBarcode(settings, () => settings.Renderer.DrawDataMatrix(bitmap, command[3..]));
}

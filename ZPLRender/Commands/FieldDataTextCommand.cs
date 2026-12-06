using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldDataTextCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "FD", StringComparison.Ordinal) && settings.Operation == "Text";

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command) =>
        ZPL2Bitmap.DrawFieldText(bitmap, command, settings);
}

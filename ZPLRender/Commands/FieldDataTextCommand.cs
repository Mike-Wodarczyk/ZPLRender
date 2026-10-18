using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldDataTextCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith("^FD", StringComparison.Ordinal) && settings.Operation == "Text";

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command) =>
        settings.Renderer.DrawFieldText(bitmap, command, settings);
}

using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class EndFormatCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix + "XZ", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command) { }
}

using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldSeparatorCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix + "FS", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        settings.CurrentFieldBlock = null;
        settings.CurrentFieldReverse = false;
    }
}

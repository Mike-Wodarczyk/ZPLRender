using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldReverseCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "FR", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command) =>
        settings.CurrentFieldReverse = true;
}

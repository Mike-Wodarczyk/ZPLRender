using MonochromeBitmap;
using System.Security.Cryptography;

namespace ZPLRender.Commands;

internal sealed class LabelReverseCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith(settings.CurrentCommandPrefix + "LR", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command) =>
        settings.CurrentLabelReverse = command.Contains("LRY");
}

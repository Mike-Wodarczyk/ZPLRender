using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class ChangeFontCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) =>
        command.StartsWith("^CW", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        if (parts.Length != 2 || parts[0].Length != 1 ||
            !char.IsAsciiLetterOrDigit(parts[0][0]) || string.IsNullOrEmpty(parts[1]))
        {
            settings.RecipeErrors.Add($"Invalid ^CW command: {command}");
            return;
        }

        settings.FontIdentifiers[parts[0]] = parts[1];
    }
}

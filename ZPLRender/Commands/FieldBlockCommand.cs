using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class FieldBlockCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith( settings.CurrentCommandPrefix + "FB", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        int blockWidth = 0, maxLines = 1, lineSpacing = 0, indent = 0;
        char justification = 'L';
        bool valid = parts.Length <= 5;
        if (parts.Length > 0 && parts[0].Length > 0 &&
            (!int.TryParse(parts[0], out blockWidth) || blockWidth < 0))
            valid = false;
        if (parts.Length > 1 && parts[1].Length > 0 &&
            (!int.TryParse(parts[1], out maxLines) || maxLines < 1))
            valid = false;
        if (parts.Length > 2 && parts[2].Length > 0 &&
            !int.TryParse(parts[2], out lineSpacing))
            valid = false;
        if (parts.Length > 3 && parts[3].Length > 0)
        {
            if (parts[3].Length == 1 && "LCRJ".Contains(parts[3][0]))
                justification = parts[3][0];
            else
                valid = false;
        }
        if (parts.Length > 4 && parts[4].Length > 0 &&
            (!int.TryParse(parts[4], out indent) || indent < 0))
            valid = false;
        if (!valid)
        {
            settings.RecipeErrors.Add($"Invalid ^FB command: {command}");
            return;
        }
        settings.CurrentFieldBlock = new FieldBlock(blockWidth, maxLines, lineSpacing, justification, indent);
    }
}

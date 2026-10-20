using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class InlineGraphicCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix +  "GFA", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 5);
        if (parts.Length < 4)
        {
            settings.RecipeErrors.Add("Invalid command ^GFA. Not enough parameters");
            return;
        }
        if (int.TryParse(parts[0], out int totalBytes) &&
            int.TryParse(parts[1], out int subImages) &&
            int.TryParse(parts[2], out int bytesPerRow))
        {
            settings.Renderer.ApplyInlineGraphic(bitmap, totalBytes, bytesPerRow, parts[3]);
        }
        else
        {
            settings.RecipeErrors.Add($"Invalid command ^GFA,{parts[0]},{parts[1]},{parts[2]}");
        }
    }
}

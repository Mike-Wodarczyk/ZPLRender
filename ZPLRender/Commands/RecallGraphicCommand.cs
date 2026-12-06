using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class RecallGraphicCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix +"XG", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        if (parts.Length < 1)
        {
            settings.RecipeErrors.Add("Invalid command ^XG. Not enough parameters");
            return;
        }

        string filename = parts[0];
        if (!settings.DownloadedGraphics.ContainsKey(filename))
        {
            settings.RecipeErrors.Add($"Graphic {filename} not found");
            return;
        }

        int mag_x = 1;
        int mag_y = 1;

        if (parts.Length >= 2)
        {
            int.TryParse(parts[1], out mag_x);
        }
        if (parts.Length >= 3)
        {
            int.TryParse(parts[2], out mag_y);
        }

        LocalGraphic graphic = settings.DownloadedGraphics[filename];
        settings.Renderer.ApplyInlineGraphic(bitmap, graphic.Lenth, graphic.BytesPerRow,  graphic.Data, mag_x, mag_y);
        
    }
}

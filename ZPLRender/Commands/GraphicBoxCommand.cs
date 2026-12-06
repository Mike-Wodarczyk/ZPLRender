using MonochromeBitmap;

namespace ZPLRender.Commands;

internal sealed class GraphicBoxCommand : ZPLCommandBase
{
    public override bool IsMatch(string command, GlobalSettings settings) => command.StartsWith(settings.CurrentCommandPrefix + "GB", StringComparison.Ordinal);

    public override void Execute(MonoBitmap bitmap, GlobalSettings settings, string command)
    {
        string[] parts = settings.SplitParameters(command, 3);
        if (parts.Length >= 3 &&
            int.TryParse(parts[0], out int width) &&
            int.TryParse(parts[1], out int height) &&
            int.TryParse(parts[2], out int borderWidth))
        {
            if (settings.CurrentFieldOrientation is 'R' or 'B')
            {
                (width, height) = (height, width);
            }
            MonoBitmap target = bitmap;
            int originX = settings.CurrentFieldOriginX;
            int originY = settings.CurrentFieldOriginY;
            if ((settings.CurrentLabelReverse && !settings.CurrentFieldReverse)
                || (!settings.CurrentLabelReverse && settings.CurrentFieldReverse))
            {
                if (width <= 0 || height <= 0)
                {
                    return;
                }
                target = new MonoBitmap(width, height);
                originX = 0;
                originY = 0;
            }
            target.FillRect(originX, originY, width, borderWidth);
            target.FillRect(originX, originY, borderWidth, height);
            target.FillRect(originX + width - borderWidth, originY, borderWidth, height);
            target.FillRect(originX, originY + height - borderWidth, width, borderWidth);
            if ((settings.CurrentLabelReverse && !settings.CurrentFieldReverse)
                || (!settings.CurrentLabelReverse && settings.CurrentFieldReverse))
            {
                bitmap.Xor(target, settings.CurrentFieldOriginX, settings.CurrentFieldOriginY);
            }
        }
        else
        {
            settings.RecipeErrors.Add($"Invalid ^GB command: {command}");
        }
    }
}

using MonochromeBitmap;

namespace ZPLRender.Commands;

internal abstract class ZPLCommandBase : IZPLCommand
{
    public abstract bool IsMatch(string command, GlobalSettings settings);

    public abstract void Execute(MonoBitmap bitmap, GlobalSettings settings, string command);

    protected static void ExecuteBarcode(GlobalSettings settings, Action draw)
    {
        try
        {
            draw();
        }
        catch (ArgumentException exception)
        {
            settings.RecipeErrors.Add($"Invalid ^FD barcode data: {exception.Message}");
        }
    }
}

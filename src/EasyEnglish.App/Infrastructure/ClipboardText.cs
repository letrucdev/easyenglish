using Windows.ApplicationModel.DataTransfer;

namespace EasyEnglish.App.Infrastructure;

public static class ClipboardText
{
    public static void Copy(string text)
    {
        DataPackage package = new();
        package.SetText(text);
        Clipboard.SetContent(package);
    }
}
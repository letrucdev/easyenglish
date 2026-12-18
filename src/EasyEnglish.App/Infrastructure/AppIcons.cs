using System.Runtime.InteropServices;

using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.FileProperties;

namespace EasyEnglish.App.Infrastructure;

// The icon Windows shows for an .exe, read through the shell thumbnail, so no icon extraction code is needed.
public static class AppIcons
{
    private const uint IconSize = 32;

    // Many thumbnail requests at once make some of them fail, so icons load one at a time; each is read once.
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly Dictionary<string, ImageSource> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static async Task<ImageSource?> LoadAsync(string? exePath)
    {
        if (exePath is null || !File.Exists(exePath))
        {
            return null;
        }

        await Gate.WaitAsync();
        try
        {
            if (Cache.TryGetValue(exePath, out ImageSource? cached))
            {
                return cached;
            }

            StorageFile file = await StorageFile.GetFileFromPathAsync(exePath);
            using StorageItemThumbnail thumbnail = await file.GetThumbnailAsync(ThumbnailMode.SingleItem, IconSize, ThumbnailOptions.UseCurrentScale);

            // Decoded fully before the stream closes: a BitmapImage decodes lazily and fails once its stream is gone.
            BitmapDecoder decoder = await BitmapDecoder.CreateAsync(thumbnail);
            // Not disposed: SoftwareBitmapSource reads the bitmap when the image is first drawn, which can be much later
            // (a collapsed list), and drawing a disposed bitmap crashes XAML.
            SoftwareBitmap bitmap = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied);
            SoftwareBitmapSource image = new();
            await image.SetBitmapAsync(bitmap);
            Cache[exePath] = image;
            return image;
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or FileNotFoundException or COMException)
        {
            return null;
        }
        finally
        {
            Gate.Release();
        }
    }
}
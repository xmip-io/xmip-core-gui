using Windows.Graphics.Imaging;
using Windows.Storage.Streams;

namespace Xmip.Operations;

/// <summary>The transparent brand mark with a solid, legible Monitor light at its corner.</summary>
internal static partial class StatusIcon
{
    public static async Task<byte[]> ReadMarkAsync()
    {
        using Stream source = typeof(StatusIcon).Assembly.GetManifestResourceStream("MonitorMark")
            ?? throw new InvalidOperationException("The Monitor mark is missing.");
        using IRandomAccessStream random = source.AsRandomAccessStream();
        BitmapDecoder decoder = await BitmapDecoder.CreateAsync(random);
        PixelDataProvider pixels = await decoder.GetPixelDataAsync(
            BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, new BitmapTransform(),
            ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage);
        return pixels.DetachPixelData();
    }
}

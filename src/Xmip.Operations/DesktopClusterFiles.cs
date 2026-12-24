using Xmip.Gui.Hosting;

namespace Xmip.Operations;

/// <summary>The Desktop's native picker and the editor on this operator's computer.</summary>
internal static class DesktopClusterFiles
{
    public static ClusterFileTools Tools { get; } =
        new(PickAsync, OpenAsync, OpenWithAsync, SaveAsAsync);

    private static Task SaveAsAsync(string name, string text) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (Application.Current?.Windows is not { Count: > 0 } windows
                || windows[0].Handler?.PlatformView is not Microsoft.UI.Xaml.Window window)
            {
                throw new IOException("No Desktop window is open.");
            }
            var picker = new Windows.Storage.Pickers.FileSavePicker
            {
                SuggestedFileName = Path.GetFileNameWithoutExtension(name),
            };
            picker.FileTypeChoices.Add("Xmip cluster configuration", [".xmip"]);
            WinRT.Interop.InitializeWithWindow.Initialize(picker,
                WinRT.Interop.WindowNative.GetWindowHandle(window));
            if (await picker.PickSaveFileAsync() is { } file)
            {
                await Windows.Storage.FileIO.WriteTextAsync(file, text);
            }
        });

    private static Task<string?> PickAsync() => MainThread.InvokeOnMainThreadAsync(async () =>
    {
        FileResult? file = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Open cluster configuration",
            FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                [DevicePlatform.WinUI] = (string[])[".xmip"],
            }),
        });
        return file?.FullPath;
    });

    private static Task<bool> OpenAsync(string path) => LaunchAsync(path, choose: false);

    private static Task<bool> OpenWithAsync(string path) => LaunchAsync(path, choose: true);

    private static Task<bool> LaunchAsync(string path, bool choose) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            Windows.Storage.StorageFile file =
                await Windows.Storage.StorageFile.GetFileFromPathAsync(Path.GetFullPath(path));
            return await Windows.System.Launcher.LaunchFileAsync(file,
                new Windows.System.LauncherOptions { DisplayApplicationPicker = choose });
        });
}

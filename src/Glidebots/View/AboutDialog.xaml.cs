using System.Diagnostics;

namespace Glidebots.View;

public sealed partial class AboutDialog : ContentDialog
{
    private static readonly FileVersionInfo info = FileVersionInfo.GetVersionInfo(typeof(AboutDialog).Assembly.Location);

    public string Version => $"Version {info.FileVersion}";
    public string Copyright => info.LegalCopyright ?? "";

    public AboutDialog() => InitializeComponent();

    /// <summary>Opens the licenses of the parts that the game is made with, in the app for text files.</summary>
    private void ShowLicenses(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "Licenses.txt")) { UseShellExecute = true });
}

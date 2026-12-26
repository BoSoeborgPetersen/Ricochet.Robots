namespace Ricochet.Robots.View;

public sealed partial class MainWindow : Window
{
    public GameVM VM { get; } = new();

    public MainWindow()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleArea);
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "App.ico"));
        AppWindow.TitleBar.PreferredTheme = TitleBarTheme.Dark;
        (AppWindow.Presenter as OverlappedPresenter)?.Maximize();

        // Bindings in a window are otherwise first set when it is activated, which can be after the board has loaded without its VM.
        Bindings.Update();
    }

    private async void AskForNewGame(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = Content.XamlRoot,
            Title = "Start a new game?",
            Content = "This game ends, and the targets you have reached are lost.",
            PrimaryButtonText = "New game",
            CloseButtonText = "Keep playing",
            DefaultButton = ContentDialogButton.Close
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary) VM.NewGame();
    }

    private void RobotKeyPressed(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        VM.Robots.First(r => r.Key == $"{sender.Key}").Select();
    }

    private async void ArrowKeyPressed(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        await VM.MoveRobot(Enum.Parse<Direction>($"{sender.Key}"));
    }
}

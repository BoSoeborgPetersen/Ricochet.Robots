namespace Glidebots.View;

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

        // The button that was used can disappear after a round. Give the focus to the board then, so that Enter does not press another button.
        var state = VM.State;
        Board.Loaded += (s, e) => Board.Focus(FocusState.Programmatic);
        VM.PropertyChanged += (s, e) =>
        {
            if (VM.State == state) return;
            state = VM.State;
            Board.Focus(FocusState.Programmatic);
        };
    }

    private async void AskForNewGame(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = "Start a new game?",
            Content = "This game ends, and the targets you have reached are lost.",
            PrimaryButtonText = "New game",
            CloseButtonText = "Keep playing",
            DefaultButton = ContentDialogButton.Close
        };
        if (await Ask(dialog) == ContentDialogResult.Primary) VM.NewGame();
    }

    private async void ShowAbout(object sender, RoutedEventArgs e) => await Ask(new AboutDialog());

    /// <summary>Shows a dialog, and then gives the focus to the board, so that the keys work for the game again.</summary>
    private async Task<ContentDialogResult> Ask(ContentDialog dialog)
    {
        dialog.XamlRoot = Content.XamlRoot;
        var result = await dialog.ShowAsync();
        Board.Focus(FocusState.Programmatic);
        return result;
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

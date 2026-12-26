namespace Ricochet.Robots.View;

public sealed partial class MainWindow : Window
{
    public GameVM VM { get; } = new();

    public MainWindow()
    {
        InitializeComponent();
        (AppWindow.Presenter as OverlappedPresenter)?.Maximize();

        // Bindings in a window are otherwise first set when it is activated, which can be after the board has loaded without its VM.
        Bindings.Update();
    }

    private void RobotKeyPressed(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        VM.SelectRobot(Enum.GetValues<PieceColor>().First(c => $"{c}".StartsWith($"{sender.Key}")));
    }

    private async void ArrowKeyPressed(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        await VM.MoveRobot(Enum.Parse<Direction>($"{sender.Key}"));
    }
}

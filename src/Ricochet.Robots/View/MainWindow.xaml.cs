namespace Ricochet.Robots.View;

public sealed partial class MainWindow : Window
{
    public MainVM VM { get; } = new();

    public MainWindow()
    {
        InitializeComponent();

        // Bindings in a window are otherwise first set when it is activated, which can be after the board has loaded without its VM.
        Bindings.Update();
    }

    private void RobotKeyPressed(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        VM.GameBoard.RobotSelected(sender.Key switch
        {
            VirtualKey.P => PieceColor.Purple,
            VirtualKey.B => PieceColor.Blue,
            VirtualKey.G => PieceColor.Green,
            VirtualKey.Y => PieceColor.Yellow,
            _ => PieceColor.Red
        });
    }

    private async void ArrowKeyPressed(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        args.Handled = true;
        // The arrow keys are in the same order as the directions.
        await VM.GameBoard.MoveSelectedRobot(sender.Key - VirtualKey.Left);
    }
}

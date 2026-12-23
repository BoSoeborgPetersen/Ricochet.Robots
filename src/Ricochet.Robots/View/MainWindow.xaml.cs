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
}

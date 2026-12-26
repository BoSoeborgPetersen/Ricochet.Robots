namespace Ricochet.Robots.View;

public sealed partial class GameBoardUC : UserControl
{
    public GameVM VM { get; set; } = null!; // Set by the window.

    public GameBoardUC()
    {
        InitializeComponent();
        Loaded += (s, e) => Pulse.Begin();
    }
}

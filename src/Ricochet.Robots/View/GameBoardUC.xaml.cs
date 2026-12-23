namespace Ricochet.Robots.View;

public sealed partial class GameBoardUC : UserControl
{
    public GameBoardVM VM { get; set; } = null!; // Set by the parent view.

    public GameBoardUC()
    {
        InitializeComponent();
    }
}

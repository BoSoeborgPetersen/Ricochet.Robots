namespace Ricochet.Robots.View;

public sealed partial class GameBoardUC : UserControl
{
    public GameBoard VM { get; set; }

    public GameBoardUC()
    {
        InitializeComponent();
    }
}

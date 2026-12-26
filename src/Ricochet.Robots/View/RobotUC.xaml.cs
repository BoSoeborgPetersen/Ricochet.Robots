namespace Ricochet.Robots.View;

/// <summary>A drawing of a robot, in any size.</summary>
public sealed partial class RobotUC : UserControl
{
    public PieceColor Color { get; set; } = PieceColor.Purple;

    public RobotUC() => InitializeComponent();
}

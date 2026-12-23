namespace Ricochet.Robots.Config;

public static class AppConfig
{
    public static List<PieceColor> RobotColors { get; } = [PieceColor.Purple, PieceColor.Blue, PieceColor.Green, PieceColor.Yellow, PieceColor.Red];
    public static List<PieceColor> GoalColors { get; } = [PieceColor.Blue, PieceColor.Green, PieceColor.Yellow, PieceColor.Red, PieceColor.Purple];
}

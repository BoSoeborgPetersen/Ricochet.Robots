namespace Ricochet.Robots.Model;

public record Goal(int X, int Y, int SymbolNumber)
{
    public const int AnyRobotSymbolNumber = 16;

    public Point Position => new(X, Y);

    public bool IsForAnyRobot => SymbolNumber == AnyRobotSymbolNumber;
    public PieceColor GoalColor => AppConfig.GoalColors[IsForAnyRobot ? 4 : SymbolNumber % 4];
    public int Symbol => SymbolNumber / 4;
    public string SymbolPath => Symbol switch
    {
        0 => "ms-appx:///Image/Saturn.png",
        1 => "ms-appx:///Image/Moon.png",
        2 => "ms-appx:///Image/Star.gif",
        3 => "ms-appx:///Image/Triangle.gif",
        _ => "ms-appx:///Image/RoundRainbow.png"
    };

    public bool IsReachedBy(Robot robot) => robot.Position == Position && (IsForAnyRobot || robot.Color == GoalColor);
}

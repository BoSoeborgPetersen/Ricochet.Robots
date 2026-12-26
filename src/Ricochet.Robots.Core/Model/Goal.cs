namespace Ricochet.Robots.Model;

public record Goal(Position Position, PieceColor Color, GoalSymbol Symbol)
{
    public bool IsForAnyRobot => Symbol == GoalSymbol.Any;
    public string Name => IsForAnyRobot ? "Any robot" : $"{Color} {$"{Symbol}".ToLowerInvariant()}";

    public bool IsReachedBy(Robot robot) => robot.Position == Position && (IsForAnyRobot || robot.Color == Color);
}

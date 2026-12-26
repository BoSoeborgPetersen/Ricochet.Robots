namespace Ricochet.Robots.Model;

public record Goal(Position Position, PieceColor Color, GoalSymbol Symbol)
{
    public bool IsReachedBy(Robot robot) => robot.Position == Position && (Symbol == GoalSymbol.Rainbow || robot.Color == Color);
}

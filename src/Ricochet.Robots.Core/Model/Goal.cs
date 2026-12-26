namespace Ricochet.Robots.Model;

public record Goal(Position Position, PieceColor Color, GoalSymbol Symbol)
{
    public string Name => Symbol == GoalSymbol.Rainbow ? "Rainbow" : $"{Color} {(Symbol == GoalSymbol.Saturn ? "Saturn" : $"{Symbol}".ToLowerInvariant())}";

    public bool IsReachedBy(Robot robot) => robot.Position == Position && (Symbol == GoalSymbol.Rainbow || robot.Color == Color);
}

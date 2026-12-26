namespace Ricochet.Robots.Model;

public readonly record struct Position(int X, int Y)
{
    public Position Next(Direction direction) => direction switch
    {
        Direction.Left => this with { X = X - 1 },
        Direction.Up => this with { Y = Y - 1 },
        Direction.Right => this with { X = X + 1 },
        _ => this with { Y = Y + 1 }
    };

    public bool Touches(Position other) => Math.Abs(X - other.X) <= 1 && Math.Abs(Y - other.Y) <= 1;
}

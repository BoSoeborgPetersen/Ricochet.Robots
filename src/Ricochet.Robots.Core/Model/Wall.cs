namespace Ricochet.Robots.Model;

/// <summary>A wall below (horizontal) or to the right of (vertical) a position.</summary>
public readonly record struct Wall(Position Position, bool IsHorizontal)
{
    /// <summary>The wall on the given side of a position.</summary>
    public static Wall At(Position position, Direction side) =>
        new(side is Direction.Left or Direction.Up ? position.Next(side) : position, side is Direction.Up or Direction.Down);

    /// <summary>Whether the wall is on a side or a corner of the position.</summary>
    public bool Touches(Position position) =>
        Position.Touches(position) && (IsHorizontal ? position.Y >= Position.Y : position.X >= Position.X);
}

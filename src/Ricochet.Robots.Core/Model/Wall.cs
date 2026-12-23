namespace Ricochet.Robots.Model;

public record Wall(int X, int Y, bool IsHorizontal)
{
    public Point Position => new(X, Y);
}

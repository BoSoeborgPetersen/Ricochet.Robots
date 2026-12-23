namespace Ricochet.Robots.Model;

public record Field(int X, int Y)
{
    public Point Position => new(X, Y);
}

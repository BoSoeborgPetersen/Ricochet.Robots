namespace Ricochet.Robots.Model;

public record Robot(int Number)
{
    public int X { get; set; } = Random.Shared.Next(0, 15);
    public int Y { get; set; } = Random.Shared.Next(0, 15);
    public Point Position => new(X, Y);
    public Point StartPosition { get; private set; }

    public Color Color => AppConfig.RobotColors[Number];

    public void NewPosition()
    {
        X = Random.Shared.Next(0, 15);
        Y = Random.Shared.Next(0, 15);
    }

    internal void SaveStartPosition()
    {
        StartPosition = Position;
    }

    internal void MoveToStartPosition()
    {
        X = StartPosition.X;
        Y = StartPosition.Y;
    }
}

namespace Ricochet.Robots.Model;

public record Robot(int Number)
{
    public int X { get; set; } = Random.Shared.Next(GameBoard.Size);
    public int Y { get; set; } = Random.Shared.Next(GameBoard.Size);
    public Point Position => new(X, Y);
    public Point StartPosition { get; private set; }

    public PieceColor Color => AppConfig.RobotColors[Number];

    public void NewPosition()
    {
        X = Random.Shared.Next(GameBoard.Size);
        Y = Random.Shared.Next(GameBoard.Size);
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

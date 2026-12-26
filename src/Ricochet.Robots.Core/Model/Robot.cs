namespace Ricochet.Robots.Model;

public class Robot(PieceColor color, Position position)
{
    public PieceColor Color => color;
    public Position Position { get; set; } = position;
    public Position StartPosition { get; set; } = position;
}

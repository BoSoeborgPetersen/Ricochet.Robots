namespace Ricochet.Robots.Model;

public class Wall(GameBoard _gameBoard, int _x, int _y, bool _isHorizontal)
{
    public GameBoard GameBoard { get; } = _gameBoard;
    public int X { get; } = _x;
    public int Y { get; } = _y;
    public bool IsHorizontal { get; } = _isHorizontal;
}

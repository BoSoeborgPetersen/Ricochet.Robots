namespace Ricochet.Robots.Model;

public class RobotStartPosition(GameBoard _gameBoard, int _number, int _x, int _y)
{
    public GameBoard GameBoard { get; } = _gameBoard;
    public int Number { get; } = _number;
    public int X { get; } = _x;
    public int Y { get; } = _y;
    public Color Color => GameBoard.RobotColors[Number];
}

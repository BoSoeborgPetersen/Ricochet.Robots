namespace Ricochet.Robots.Model;

public class Row(GameBoard _gameBoard, int _position, List<Field> _fields)
{
    public GameBoard GameBoard { get; } = _gameBoard;
    public List<Field> Fields { get; } = _fields;
    public int Position { get; } = _position;
}

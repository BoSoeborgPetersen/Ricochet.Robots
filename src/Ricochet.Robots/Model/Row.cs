namespace Ricochet.Robots.Model;

public class Row(GameBoardVM _gameBoard, int _position, List<Field> _fields)
{
    public GameBoardVM GameBoard { get; } = _gameBoard;
    public List<Field> Fields { get; } = _fields;
    public int Position { get; } = _position;
}

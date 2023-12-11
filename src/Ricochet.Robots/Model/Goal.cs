namespace Ricochet.Robots.Model;

public class Goal(GameBoard _gameBoard, int _x, int _y, int _symbol)
{
    public GameBoard GameBoard { get; } = _gameBoard;
    public int X { get; } = _x;
    public int Y { get; } = _y;
    public int SymbolNumber { get; } = _symbol;

    public Color GoalColor => GameBoard.GoalColors[SymbolNumber == 16 ? 4 : SymbolNumber % 4];
    public int Symbol => SymbolNumber == 16 ? 4 : SymbolNumber / 4;
}

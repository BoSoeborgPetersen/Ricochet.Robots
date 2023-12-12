namespace Ricochet.Robots.Model;

public class Goal(GameBoardVM _gameBoard, int _x, int _y, int _symbol)
{
    private AppConfig AppConfig = new AppConfig();
    public GameBoardVM GameBoard { get; } = _gameBoard;
    public int X { get; } = _x;
    public int Y { get; } = _y;
    public int SymbolNumber { get; } = _symbol;

    public Color GoalColor => AppConfig.GoalColors[SymbolNumber == 16 ? 4 : SymbolNumber % 4];
    public int Symbol => SymbolNumber == 16 ? 4 : SymbolNumber / 4;
}

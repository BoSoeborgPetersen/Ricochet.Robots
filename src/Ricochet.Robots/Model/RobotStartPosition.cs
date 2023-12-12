namespace Ricochet.Robots.Model;

public class RobotStartPosition(GameBoardVM _gameBoard, int _number, int _x, int _y)
{
    private AppConfig AppConfig = new AppConfig();
    public GameBoardVM GameBoard { get; } = _gameBoard;
    public int Number { get; } = _number;
    public int X { get; } = _x;
    public int Y { get; } = _y;
    public Color Color => AppConfig.RobotColors[Number];
}

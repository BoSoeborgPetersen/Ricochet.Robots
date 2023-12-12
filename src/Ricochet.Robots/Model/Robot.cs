namespace Ricochet.Robots.Model;

public class Robot
{
    private readonly AppConfig AppConfig = new();
    private static readonly Random metaRandom = new();
    private readonly Random rand = new(metaRandom.Next());

    public GameBoardVM GameBoard { get; private set; }
    public int Number { get; private set; }
    public int X { get; set; }
    public int Y { get; set; }
    public Point Position => new(X, Y);

    public Color Color => AppConfig.RobotColors[Number];

    public Robot(GameBoardVM _gameBoard, int _number)
    {
        GameBoard = _gameBoard;
        Number = _number;
        GeneratePosition();
    }

    private void GeneratePosition(){
        do { X = rand.Next(0, 16 - 1); } while (GameBoard.SpecialFields.Any(x => x.X == X) || GameBoard.Robots.Any(x => x.X == X && x.Y == Y));
        do { Y = rand.Next(0, 16 - 1); } while (GameBoard.SpecialFields.Any(x => x.Y == Y) || GameBoard.Robots.Any(x => x.X == X && x.Y == Y));
    }
}

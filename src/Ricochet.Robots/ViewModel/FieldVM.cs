namespace Ricochet.Robots.ViewModel;

public class FieldVM(GameBoardVM _gameBoard, Field _field) : ObservableObject
{
    private GameBoardVM GameBoard = _gameBoard;
    private Field Field = _field;
    public int X = _field.X;
    public int Y = _field.Y;
    public Point Position => new(X, Y);

    public bool HasRobot => GameBoard.Robots.Any(x => x.X == X && x.Y == Y);
    //public Color RobotColor => GameBoard.Robots.Any(x => x.X == X && x.Y == Y) ? GameBoard.Robots.Single(x => x.X == X && x.Y == Y).Color : Colors.Transparent;
    public SolidColorBrush RobotColor => new(GameBoard.Robots.Any(x => x.X == X && x.Y == Y) ? GameBoard.Robots.Single(x => x.X == X && x.Y == Y).Color : Colors.Transparent);
    //public Color RobotBorderColor => GameBoard.Robots.Any(x => x.X == X && x.Y == Y) ? Colors.Black : Colors.Transparent;
    public SolidColorBrush RobotBorderColor => new(GameBoard.Robots.Any(x => x.X == X && x.Y == Y) ? Colors.Black : Colors.Transparent);
    //public Color RobotStartPositionColor => GameBoard.RobotStartPositions.Any(x => x.X == X && x.Y == Y) ? GameBoard.RobotStartPositions.Single(x => x.X == X && x.Y == Y).Color : Colors.Transparent;
    public SolidColorBrush RobotStartPositionColor => new(GameBoard.RobotStartPositions.Any(x => x.X == X && x.Y == Y) ? GameBoard.RobotStartPositions.Single(x => x.X == X && x.Y == Y).Color : Colors.Transparent);
    //public Color RobotStartPositionBorderColor => GameBoard.RobotStartPositions.Any(x => x.X == X && x.Y == Y) ? Colors.Black : Colors.Transparent;
    public SolidColorBrush RobotStartPositionBorderColor => new(GameBoard.RobotStartPositions.Any(x => x.X == X && x.Y == Y) ? Colors.Black : Colors.Transparent);
    //public Color GoalColor => GameBoard.Goals.Any(x => x.X == X && x.Y == Y) ? GameBoard.Goals.Single(x => x.X == X && x.Y == Y).GoalColor : Colors.Transparent;
    public SolidColorBrush GoalColor => new(GameBoard.Goals.Any(x => x.X == X && x.Y == Y) ? GameBoard.Goals.Single(x => x.X == X && x.Y == Y).GoalColor : Colors.Transparent);
    //public SolidColorBrush GoalColorBrush => new(GoalColor);
    public bool HasGoalSymbol => GameBoard.Goals.Any(x => x.X == X && x.Y == Y);
    public int GoalSymbol => GameBoard.Goals.Any(x => x.X == X && x.Y == Y) ? GameBoard.Goals.Single(x => x.X == X && x.Y == Y).Symbol : -1;
    public string GoalSymbolPath =>
        GoalSymbol == 0 ? "/Image/Saturn.png" :
        GoalSymbol == 1 ? "/Image/Moon.png" :
        GoalSymbol == 2 ? "/Image/Star.gif" :
        GoalSymbol == 3 ? "/Image/Triangle.gif" :
        GoalSymbol == 4 ? "/Image/RoundRainbow.png" :
        "/Image/Moon.png";
    //public bool IsSpecial { get { return GameBoard.SpecialFields.Any(x => x == this); } }
    public bool HasHWall => GameBoard.Walls.Any(x => x.X == X && x.Y == Y && x.IsHorizontal);
    public bool HasVWall => GameBoard.Walls.Any(x => x.X == X && x.Y == Y && !x.IsHorizontal);
    public bool CanSimpleMoveLeft => !GameBoard.Walls.Any(x => x.X == X && x.Y == Y && !x.IsHorizontal) && !GameBoard.Robots.Any(x => x.X == X && x.Y == Y);
    public bool CanSimpleMoveUp => !GameBoard.Walls.Any(x => x.X == X && x.Y == Y && x.IsHorizontal) && !GameBoard.Robots.Any(x => x.X == X && x.Y == Y);
    public bool CanSimpleMoveRight => !GameBoard.Walls.Any(x => x.X == (X - 1) && x.Y == Y && !x.IsHorizontal) && !GameBoard.Robots.Any(x => x.X == X && x.Y == Y);
    public bool CanSimpleMoveDown => !GameBoard.Walls.Any(x => x.X == X && x.Y == (Y - 1) && x.IsHorizontal) && !GameBoard.Robots.Any(x => x.X == X && x.Y == Y);
    public bool CanMoveLeft => GameBoard.StateInProgress && GameBoard.SelectedRobot != null && GameBoard.SelectedRobot.X == (X + 1) && GameBoard.SelectedRobot.Y == Y && CanSimpleMoveLeft;
    public bool CanMoveUp => GameBoard.StateInProgress && GameBoard.SelectedRobot != null && GameBoard.SelectedRobot.X == X && GameBoard.SelectedRobot.Y == (Y + 1) && CanSimpleMoveUp;
    public bool CanMoveRight => GameBoard.StateInProgress && GameBoard.SelectedRobot != null && GameBoard.SelectedRobot.X == (X - 1) && GameBoard.SelectedRobot.Y == Y && CanSimpleMoveRight;
    public bool CanMoveDown => GameBoard.StateInProgress && GameBoard.SelectedRobot != null && GameBoard.SelectedRobot.X == X && GameBoard.SelectedRobot.Y == (Y - 1) && CanSimpleMoveDown;

    public void Selected() => GameBoard.RobotSelected(this);
    public void MoveLeft() => GameBoard.RobotDirectionSelected(this, 0);
    public void MoveUp() => GameBoard.RobotDirectionSelected(this, 1);
    public void MoveRight() => GameBoard.RobotDirectionSelected(this, 2);
    public void MoveDown() => GameBoard.RobotDirectionSelected(this, 3);

    public void NPC_All()
    {
        NPC(nameof(HasRobot)); NPC(nameof(RobotColor)); NPC(nameof(RobotBorderColor)); NPC(nameof(RobotStartPositionColor)); NPC(nameof(RobotStartPositionBorderColor));
        NPC(nameof(GoalColor)); NPC(nameof(HasGoalSymbol)); NPC(nameof(GoalSymbolPath)); NPC(nameof(HasHWall)); NPC(nameof(HasVWall));
        NPC(nameof(CanMoveLeft)); NPC(nameof(CanMoveUp)); NPC(nameof(CanMoveRight)); NPC(nameof(CanMoveDown));
    }

    public void NPC(string pn) => OnPropertyChanged(pn);
}

namespace Ricochet.Robots.ViewModel;

public partial class FieldVM(GameBoardVM _gameBoard, Field _field) : ObservableObject
{
    private readonly GameBoardVM GameBoard = _gameBoard;
    public int X { get; } = _field.X;
    public int Y { get; } = _field.Y;
    public Point Position => new(X, Y);

    public bool HasRobot => GameBoard.Robots.Any(r => r.Position == Position);
    public SolidColorBrush RobotColor => new(HasRobot ? GameBoard.Robots.Single(r => r.Position == Position).Color : Colors.Transparent);
    public SolidColorBrush RobotBorderColor => new(HasRobot ? Colors.Black : Colors.Transparent);
    public SolidColorBrush RobotStartPositionColor => new(GameBoard.Robots.Any(s => s.StartPosition == Position) ? GameBoard.Robots.Single(s => s.StartPosition == Position).Color : Colors.Transparent);
    public SolidColorBrush RobotStartPositionBorderColor => new(GameBoard.Robots.Any(r => r.StartPosition == Position) ? Colors.Black : Colors.Transparent);
    public SolidColorBrush GoalColor => new(GameBoard.Goals.Any(g => g.Position == Position) ? GameBoard.Goals.Single(g => g.Position == Position).GoalColor : Colors.Transparent);
    public bool HasGoalSymbol => GameBoard.Goals.Any(g => g.Position == Position);
    public string GoalSymbolPath => GameBoard.Goals.SingleOrDefault(g => g.Position == Position)?.SymbolPath ?? "ms-appx:///Image/Moon.png"; // Hidden when there is no goal, but an image source cannot be null.
    public bool HasHWall => GameBoard.Walls.Any(w => w.Position == Position && w.IsHorizontal);
    public bool HasVWall => GameBoard.Walls.Any(w => w.Position == Position && !w.IsHorizontal);
    public bool CanSimpleMoveLeft => !GameBoard.Walls.Any(w => w.Position == Position && !w.IsHorizontal) && !GameBoard.Robots.Any(r => r.Position == Position);
    public bool CanSimpleMoveUp => !GameBoard.Walls.Any(w => w.Position == Position && w.IsHorizontal) && !GameBoard.Robots.Any(r => r.Position == Position);
    public bool CanSimpleMoveRight => !GameBoard.Walls.Any(w => w.X == (X - 1) && w.Y == Y && !w.IsHorizontal) && !GameBoard.Robots.Any(r => r.Position == Position);
    public bool CanSimpleMoveDown => !GameBoard.Walls.Any(w => w.X == X && w.Y == (Y - 1) && w.IsHorizontal) && !GameBoard.Robots.Any(r => r.Position == Position);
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

    public void NPC_Robot()
    {
        NPC(nameof(HasRobot)); NPC(nameof(RobotColor)); NPC(nameof(RobotBorderColor));
    }

    public void NPC(string pn) => OnPropertyChanged(pn);
}

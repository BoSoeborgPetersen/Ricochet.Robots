namespace Ricochet.Robots.ViewModel;

public partial class FieldVM(GameBoardVM _gameBoard, Field _field) : ObservableObject
{
    private readonly GameBoardVM GameBoard = _gameBoard;
    public int X { get; } = _field.X;
    public int Y { get; } = _field.Y;
    public Point Position => new(X, Y);

    private Robot? Robot => GameBoard.Robots.SingleOrDefault(r => r.Position == Position);
    private Goal? Goal => GameBoard.Goals.SingleOrDefault(g => g.Position == Position);

    public bool HasRobot => Robot != null;
    public PieceColor RobotColor => Robot?.Color ?? PieceColor.None;
    public PieceColor RobotStartPositionColor => GameBoard.Robots.SingleOrDefault(r => r.StartPosition == Position)?.Color ?? PieceColor.None;
    public bool HasGoalSymbol => Goal != null;
    public PieceColor GoalColor => Goal?.GoalColor ?? PieceColor.None;
    public string GoalSymbolPath => Goal?.SymbolPath ?? "ms-appx:///Image/Moon.png"; // Hidden when there is no goal, but an image source cannot be null.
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
    public async void MoveLeft() => await GameBoard.RobotDirectionSelected(this, 0);
    public async void MoveUp() => await GameBoard.RobotDirectionSelected(this, 1);
    public async void MoveRight() => await GameBoard.RobotDirectionSelected(this, 2);
    public async void MoveDown() => await GameBoard.RobotDirectionSelected(this, 3);

    public void NPC_All()
    {
        NPC(nameof(HasRobot)); NPC(nameof(RobotColor)); NPC(nameof(RobotStartPositionColor));
        NPC(nameof(GoalColor)); NPC(nameof(HasGoalSymbol)); NPC(nameof(GoalSymbolPath)); NPC(nameof(HasHWall)); NPC(nameof(HasVWall));
        NPC(nameof(CanMoveLeft)); NPC(nameof(CanMoveUp)); NPC(nameof(CanMoveRight)); NPC(nameof(CanMoveDown));
    }

    public void NPC_Robot()
    {
        NPC(nameof(HasRobot)); NPC(nameof(RobotColor));
    }

    public void NPC(string pn) => OnPropertyChanged(pn);
}

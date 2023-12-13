namespace Ricochet.Robots.ViewModel;

public class FieldVM(GameBoardVM _gameBoard, Field _field) : ObservableObject
{
    private GameBoardVM GameBoard = _gameBoard;
    private Field Field = _field;
    public int X = _field.X;
    public int Y = _field.Y;
    public Point Position => new(X, Y);

    public bool HasRobot => GameBoard.Robots.Any(r => r.Position == Position);
    public SolidColorBrush RobotColor => new(HasRobot ? GameBoard.Robots.Single(r => r.Position == Position).Color : Colors.Transparent);
    public SolidColorBrush RobotBorderColor => new(HasRobot ? Colors.Black : Colors.Transparent);
    public SolidColorBrush RobotStartPositionColor => new(GameBoard.Robots.Any(s => s.StartPosition == Position) ? GameBoard.Robots.Single(s => s.StartPosition == Position).Color : Colors.Transparent);
    public SolidColorBrush RobotStartPositionBorderColor => new(GameBoard.Robots.Any(r => r.StartPosition == Position) ? Colors.Black : Colors.Transparent);
    public SolidColorBrush GoalColor => new(GameBoard.Goals.Any(g => g.Position == Position) ? GameBoard.Goals.Single(g => g.Position == Position).GoalColor : Colors.Transparent);
    public bool HasGoalSymbol => GameBoard.Goals.Any(g => g.Position == Position);
    public int GoalSymbol => HasGoalSymbol ? GameBoard.Goals.Single(g => g.Position == Position).Symbol : -1;
    public string GoalSymbolPath =>
        GoalSymbol == 0 ? "/Image/Saturn.png" :
        GoalSymbol == 1 ? "/Image/Moon.png" :
        GoalSymbol == 2 ? "/Image/Star.gif" :
        GoalSymbol == 3 ? "/Image/Triangle.gif" :
        GoalSymbol == 4 ? "/Image/RoundRainbow.png" :
        "/Image/Moon.png";
    //public bool IsSpecial { get { return GameBoard.SpecialFields.Any(x => x == this); } }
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

    public void NPC(string pn) => OnPropertyChanged(pn);
}

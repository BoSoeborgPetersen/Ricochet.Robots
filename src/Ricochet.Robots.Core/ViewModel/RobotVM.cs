namespace Ricochet.Robots.ViewModel;

public partial class RobotVM(GameVM game, PieceColor color) : ObservableObject
{
    public PieceColor Color => color;
    public string Name => $"{color} robot";

    /// <summary>The key that selects the robot.</summary>
    public string Key => Name[..1];

    [ObservableProperty] public partial Position Position { get; private set; }
    [ObservableProperty] public partial Position StartPosition { get; private set; }
    [ObservableProperty] public partial bool IsSelected { get; private set; }
    [ObservableProperty] public partial bool HasWon { get; private set; }

    public void Select() => game.SelectRobot(color);

    internal void Refresh()
    {
        var robot = game.Board.Robots.Find(r => r.Color == color)!;
        (Position, StartPosition) = (robot.Position, robot.StartPosition);
        IsSelected = robot == game.SelectedRobot;
        HasWon = game.IsSolved && game.CurrentGoal.IsReachedBy(robot);
    }
}

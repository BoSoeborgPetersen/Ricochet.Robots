namespace Ricochet.Robots.ViewModel;

/// <summary>What is shown on one field of the board.</summary>
public partial class FieldVM : ObservableObject
{
    private readonly GameVM game;

    public Position Position { get; }

    [ObservableProperty] public partial PieceColor RobotColor { get; private set; }
    [ObservableProperty] public partial PieceColor StartColor { get; private set; }
    [ObservableProperty] public partial PieceColor GoalColor { get; private set; }
    [ObservableProperty] public partial GoalSymbol GoalSymbol { get; private set; }
    [ObservableProperty] public partial bool HasRightWall { get; private set; }
    [ObservableProperty] public partial bool HasBottomWall { get; private set; }
    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasArrow), nameof(ArrowAngle), nameof(ArrowDescription))] public partial Direction? Arrow { get; private set; }
    public bool HasArrow => Arrow != null;
    public double ArrowAngle => 90 * (int)(Arrow ?? Direction.Left);

    /// <summary>What a screen reader says about the field.</summary>
    [ObservableProperty] public partial string Description { get; private set; }
    public string ArrowDescription => $"Move {Arrow}";

    public FieldVM(GameVM game, Position position)
    {
        (this.game, Position) = (game, position);
        Refresh();
    }

    public void Select() => game.SelectRobot(RobotColor);
    public async void Move()
    {
        if (Arrow is { } direction) await game.MoveRobot(direction);
    }

    /// <summary>Reads everything from the board again. The view is only notified of what is different.</summary>
    internal void Refresh()
    {
        var board = game.Board;
        var goal = board.Goals.Find(g => g.Position == Position);
        RobotColor = board.Robots.Find(r => r.Position == Position)?.Color ?? PieceColor.None;
        StartColor = board.Robots.Find(r => r.StartPosition == Position)?.Color ?? PieceColor.None;
        GoalColor = goal?.Color ?? PieceColor.None;
        GoalSymbol = goal?.Symbol ?? default;
        HasRightWall = board.Walls.Contains(new(Position, false));
        HasBottomWall = board.Walls.Contains(new(Position, true));
        Arrow = game.Arrows.TryGetValue(Position, out var direction) ? direction : null;
        Description = string.Join(", ", Describe());
    }

    private IEnumerable<string> Describe()
    {
        yield return $"Row {Position.Y + 1}, column {Position.X + 1}";
        if (RobotColor != PieceColor.None) yield return $"{RobotColor} robot";
        if (GoalColor != PieceColor.None) yield return GoalSymbol == GoalSymbol.Rainbow ? "Rainbow goal" : $"{GoalColor} {GoalSymbol} goal";
        foreach (var side in Enum.GetValues<Direction>())
            if (game.Board.Walls.Contains(Wall.At(Position, side))) yield return $"Wall {side}";
    }
}

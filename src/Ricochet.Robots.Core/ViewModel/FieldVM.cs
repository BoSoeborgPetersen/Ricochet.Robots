namespace Ricochet.Robots.ViewModel;

/// <summary>A field of the board, which only has a description for screen readers. The pieces are shown on top of it.</summary>
public partial class FieldVM(GameVM game, Position position) : ObservableObject
{
    public Position Position => position;

    [ObservableProperty] public partial string Description { get; private set; } = "";

    internal void Refresh() => Description = string.Join(", ", Describe());

    private IEnumerable<string> Describe()
    {
        yield return $"Row {position.Y + 1}, column {position.X + 1}";
        if (game.Board.Robots.Find(r => r.Position == position) is { } robot) yield return $"{robot.Color} robot";
        if (game.Board.Goals.Find(g => g.Position == position) is { } goal) yield return $"{goal.Name} target";
        foreach (var side in Enum.GetValues<Direction>())
            if (game.Board.Walls.Contains(Wall.At(position, side))) yield return $"Wall {side}";
    }
}

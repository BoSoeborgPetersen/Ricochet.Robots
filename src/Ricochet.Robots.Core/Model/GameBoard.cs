namespace Ricochet.Robots.Model;

/// <summary>A random board, with the rules for moving robots on it.</summary>
public class GameBoard
{
    public const int Size = 16;
    public static IReadOnlyList<Position> Positions { get; } =
        [.. from y in Enumerable.Range(0, Size) from x in Enumerable.Range(0, Size) select new Position(x, y)];

    private readonly List<Goal> remainingGoals;

    public HashSet<Wall> Walls { get; }
    public List<Goal> Goals { get; }
    public List<Robot> Robots { get; } = [];
    public Goal CurrentGoal { get; private set; }
    public int RoundNumber => Goals.Count - remainingGoals.Count;
    public bool IsLastRound => remainingGoals is [];

    /// <summary>Whether a robot has reached the goal, which only counts when it has turned on the way.</summary>
    public bool IsGoalReached => Robots.Any(r => r.HasTurned && CurrentGoal.IsReachedBy(r));

    /// <summary>Whether a robot has gone to the goal in this round, but in a straight line.</summary>
    public bool IsTurnMissing => Robots.Any(r => r.HasMoved && !r.HasTurned && CurrentGoal.IsReachedBy(r));

    public GameBoard()
    {
        // Two walls on each edge of the board.
        Walls = [.. from start in (int[])[1, 8]
                    from wall in (Wall[])
                    [
                        new(new(0, RandomFrom(start)), true), new(new(Size - 1, RandomFrom(start)), true),
                        new(new(RandomFrom(start), 0), false), new(new(RandomFrom(start), Size - 1), false)
                    ]
                    select wall];

        Goals = PlaceGoals();

        Walls.UnionWith(from position in Positions
                        from side in Enum.GetValues<Direction>()
                        where IsCenter(position) && !IsCenter(position.Next(side))
                        select Wall.At(position, side));

        // Each goal has walls on two adjacent sides.
        foreach (var goal in Goals)
        {
            var side = Random.Shared.Next(4);
            Walls.Add(Wall.At(goal.Position, (Direction)side));
            Walls.Add(Wall.At(goal.Position, (Direction)((side + 1) % 4)));
        }

        remainingGoals = [.. Goals];
        CurrentGoal = TakeGoal();

        PieceColor[] colors = [PieceColor.Purple, PieceColor.Blue, PieceColor.Green, PieceColor.Yellow, PieceColor.Red];
        var free = Positions.Where(p => !IsCenter(p) && p != CurrentGoal.Position).Shuffle();
        Robots.AddRange(colors.Zip(free, (color, position) => new Robot(color, position)));

        static int RandomFrom(int start) => Random.Shared.Next(start, start + 5);
    }

    public bool CanMove(Position from, Direction direction)
    {
        var to = from.Next(direction);
        return to is { X: >= 0 and < Size, Y: >= 0 and < Size } && !Walls.Contains(Wall.At(from, direction)) && !Robots.Any(r => r.Position == to);
    }

    /// <summary>Slides a robot until something stops it.</summary>
    public void Slide(Robot robot, Direction direction)
    {
        while (CanMove(robot.Position, direction)) robot.Move(direction);
    }

    /// <summary>Continues with another goal, and the robots where they are.</summary>
    public void NextRound()
    {
        CurrentGoal = TakeGoal();
        Robots.ForEach(r => r.StartHere());
    }

    public void ResetRobots() => Robots.ForEach(r => r.Reset());

    /// <summary>Takes a random goal, but only one that a robot is already on if there are no others left.</summary>
    private Goal TakeGoal()
    {
        var goal = remainingGoals.Shuffle().OrderBy(g => Robots.Any(g.IsReachedBy)).First();
        remainingGoals.Remove(goal);
        return goal;
    }

    private List<Goal> PlaceGoals()
    {
        List<Goal> goals = [];
        foreach (var (color, symbol) in GoalTypes)
        {
            // The rainbow goal can be anywhere, and the others are in the quarter of their color.
            var free = Positions.Where(p => IsInside(p) && (symbol == GoalSymbol.Rainbow || QuarterColor(p) == color)
                && !goals.Any(g => g.Position.Touches(p)) && !Walls.Any(w => w.Touches(p))).ToArray();

            // The goals placed first can leave no room for the last ones, so start over when that happens.
            if (free is []) return PlaceGoals();

            goals.Add(new(Random.Shared.GetItems(free, 1)[0], color, symbol));
        }
        return goals;
    }

    private static IEnumerable<(PieceColor, GoalSymbol)> GoalTypes =>
        [(PieceColor.Purple, GoalSymbol.Rainbow),
         .. from color in (PieceColor[])[PieceColor.Blue, PieceColor.Green, PieceColor.Yellow, PieceColor.Red]
            from symbol in (GoalSymbol[])[GoalSymbol.Saturn, GoalSymbol.Moon, GoalSymbol.Star, GoalSymbol.Triangle]
            select (color, symbol)];

    private static PieceColor QuarterColor(Position position) => position switch
    {
        { X: < 8, Y: < 8 } => PieceColor.Blue,
        { Y: < 8 } => PieceColor.Green,
        { X: < 8 } => PieceColor.Yellow,
        _ => PieceColor.Red
    };

    /// <summary>Whether a goal can be here, which is not along the edges or next to the center.</summary>
    private static bool IsInside(Position position) =>
        position is { X: > 0 and < Size - 1, Y: > 0 and < Size - 1 } and not { X: >= 6 and <= 9, Y: >= 6 and <= 9 };

    private static bool IsCenter(Position position) => position is { X: 7 or 8, Y: 7 or 8 };
}

namespace Ricochet.Robots.Model;

public class GameBoard
{
    public const int Size = 16;

    public List<Field> Fields { get; } = Enumerable.Range(0, Size).SelectMany(y => Enumerable.Range(0, Size).Select(x => new Field(x, y))).ToList();
    public List<Field> CenterFields { get; }
    public Goal CurrentGoal { get; private set; }
    public List<Goal> Goals { get; }
    private readonly List<Goal> remainingGoals;
    public bool HasRemainingGoals => remainingGoals.Count > 0;
    public int RoundNumber => Goals.Count - remainingGoals.Count;
    public List<Robot> Robots { get; }
    public List<Wall> Walls { get; }

    public GameBoard()
    {
        CenterFields = Fields.Where(f => (f.X == 7 || f.X == 8) && (f.Y == 7 || f.Y == 8)).ToList();

        Robots = Enumerable.Range(0, 5).Select(i => new Robot(i)).ToList();

        Walls =
        [
            new Wall(0, Random.Shared.Next(1, 6), true),
            new Wall(0, Random.Shared.Next(8, 13), true),
            new Wall(15, Random.Shared.Next(1, 6), true),
            new Wall(15, Random.Shared.Next(8, 13), true),
            new Wall(Random.Shared.Next(1, 6), 0, false),
            new Wall(Random.Shared.Next(8, 13), 0, false),
            new Wall(Random.Shared.Next(1, 6), 15, false),
            new Wall(Random.Shared.Next(8, 13), 15, false),
        ];

        Goals = GenerateGoals();

        // The walls around the four center fields.
        Walls.AddRange(Enumerable.Range(0, 8).Select(x => new Wall(7 + (x % 2) - (((x / 4) + (1 - (x % 2))) / 2), 7 + ((x % 4) / 2) - ((3 - (x / 2)) / 3), x / 4 == 0)));

        // Each goal gets walls on two adjacent sides.
        foreach (Goal g in Goals)
        {
            int i = Random.Shared.Next(0, 4);
            if (i == 0 || i == 3) Walls.Add(new Wall(g.X - 1, g.Y, false));
            if (i == 1 || i == 0) Walls.Add(new Wall(g.X, g.Y - 1, true));
            if (i == 2 || i == 1) Walls.Add(new Wall(g.X, g.Y, false));
            if (i == 3 || i == 2) Walls.Add(new Wall(g.X, g.Y, true));
        }

        remainingGoals = [.. Goals];
        CurrentGoal = TakeRemainingGoal();

        CheckRobotPositions();
    }

    public void NextGoal() => CurrentGoal = TakeRemainingGoal();

    private Goal TakeRemainingGoal()
    {
        // Avoid goals that a robot is already on, unless there are no others left.
        var candidates = remainingGoals.Where(g => !Robots.Any(g.IsReachedBy)).ToList();
        if (candidates.Count == 0) candidates = remainingGoals;

        var goal = candidates[Random.Shared.Next(candidates.Count)];
        remainingGoals.Remove(goal);
        return goal;
    }

    private List<Goal> GenerateGoals()
    {
        while (true)
        {
            var goals = new List<Goal>();
            bool isComplete = TryAddGoal(goals, 1, 14, 1, 14, Goal.AnyRobotSymbolNumber)
                && Enumerable.Range(0, 4).All(x => TryAddGoal(goals, 1, 7, 1, 7, x * 4 + 0))
                && Enumerable.Range(0, 4).All(x => TryAddGoal(goals, 8, 14, 1, 7, x * 4 + 1))
                && Enumerable.Range(0, 4).All(x => TryAddGoal(goals, 1, 7, 8, 14, x * 4 + 2))
                && Enumerable.Range(0, 4).All(x => TryAddGoal(goals, 8, 14, 8, 14, x * 4 + 3));

            // The goals placed first can leave no room for the last ones, so start over when that happens.
            if (isComplete) return goals;
        }
    }

    /// <summary>Adds a goal on a random free field within the (inclusive) bounds, or returns false if there is none.</summary>
    private bool TryAddGoal(List<Goal> goals, int minX, int maxX, int minY, int maxY, int number)
    {
        var candidates = Fields.Where(f =>
            minX <= f.X && f.X <= maxX && minY <= f.Y && f.Y <= maxY
            && !(6 <= f.X && f.X <= 9 && 6 <= f.Y && f.Y <= 9)
            && !goals.Any(g => Math.Abs(g.X - f.X) <= 1 && Math.Abs(g.Y - f.Y) <= 1)
            && !Walls.Any(w => (w.X - (w.IsHorizontal ? 1 : 0)) <= f.X && f.X <= (w.X + 1) && (w.Y - (!w.IsHorizontal ? 1 : 0)) <= f.Y && f.Y <= (w.Y + 1))).ToList();
        if (candidates.Count == 0) return false;

        var field = candidates[Random.Shared.Next(candidates.Count)];
        goals.Add(new Goal(field.X, field.Y, number));
        return true;
    }

    private void CheckRobotPositions()
    {
        foreach (var robot in Robots)
            while (CenterFields.Any(f => f.Position == robot.Position) || robot.Position == CurrentGoal.Position || Robots.Any(r => r != robot && r.Position == robot.Position))
                robot.NewPosition();
    }
}

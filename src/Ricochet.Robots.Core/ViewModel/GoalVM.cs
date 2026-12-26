namespace Ricochet.Robots.ViewModel;

public partial class GoalVM(GameVM game, Goal goal) : ObservableObject
{
    public Goal Goal => goal;

    /// <summary>The fewest moves it was reached in, or nothing when it was not.</summary>
    [ObservableProperty] public partial string Moves { get; private set; } = "";
    [ObservableProperty] public partial string Description { get; private set; } = "";
    [ObservableProperty] public partial bool IsSolved { get; private set; }

    /// <summary>Whether it stands out on the board, which only the current one does during a round.</summary>
    [ObservableProperty] public partial bool IsBright { get; private set; }

    internal void Refresh()
    {
        IsSolved = game.Results.TryGetValue(goal, out int moves);
        Moves = IsSolved ? $"{moves}" : "";
        Description = IsSolved ? $"{goal.Name} target, reached in {moves} moves" : $"{goal.Name} target";
        IsBright = !game.IsGoalShown || goal == game.CurrentGoal;
    }
}

namespace Ricochet.Robots.ViewModel;

public partial class GameVM : ObservableObject
{
    /// <summary>How long a robot takes to slide, no matter how far.</summary>
    public static TimeSpan SlideTime { get; } = TimeSpan.FromMilliseconds(250);

    private readonly Stopwatch watch = new();
    private readonly List<(Robot Robot, Direction Direction)> moves = [];
    private PeriodicTimer? timer; // Only set during a round.
    private bool isSliding;

    public GameBoard Board { get; private set; } = new();
    public GameState State { get; private set; }
    public Robot? SelectedRobot { get; private set; }

    /// <summary>The fewest moves for each goal that was reached.</summary>
    internal Dictionary<Goal, int> Results { get; } = [];

    // What is on the board.
    public IReadOnlyList<FieldVM> Fields { get; }
    public IReadOnlyList<RobotVM> Robots { get; }
    public IReadOnlyList<GoalVM> Goals { get; private set; } = [];
    public IReadOnlyList<Wall> Walls { get; private set; } = [];
    public IReadOnlyList<ArrowVM> Arrows { get; private set; } = [];

    public bool IsReady => State == GameState.RoundReady;
    public bool IsPlaying => State == GameState.RoundInProgress;
    public bool IsNotPlaying => !IsPlaying;
    public bool IsRoundDone => State == GameState.RoundDone;
    public bool IsDone => State is GameState.RoundDone or GameState.GameDone;
    public bool IsSolved => IsDone && Board.IsGoalReached;
    public bool CanUndo => IsPlaying && !isSliding && moves is not [];
    public bool CanRestart => IsDone || CanUndo;

    /// <summary>Whether a new game would throw away something.</summary>
    public bool HasProgress => State != GameState.GameDone && (Results.Count > 0 || Board.RoundNumber > 1 || moves is not []);

    public Goal CurrentGoal => Board.CurrentGoal;
    public bool IsGoalShown => !IsReady;
    public int Moves => moves.Count;
    public string Time => $"{(int)watch.Elapsed.TotalMinutes}:{watch.Elapsed:ss}";
    public string Round => $"Round {Board.RoundNumber} of {Board.Goals.Count}";
    public string Score => Results.Count == 0 ? "None yet" : $"{Results.Count} reached in {Results.Values.Sum()} moves";

    public string Title => State switch
    {
        GameState.RoundReady => "Ready?",
        GameState.RoundInProgress => CurrentGoal.Name,
        GameState.GameDone => "Game over",
        _ => $"Solved in {Moves}!"
    };

    public string Hint => State switch
    {
        GameState.RoundReady => "Start to see the first target. The clock runs from then.",
        GameState.GameDone when Results.Count == 0 => $"You reached none of the {Board.Goals.Count} targets this time.",
        GameState.GameDone => $"You reached {Results.Count} of {Board.Goals.Count} targets, in {Results.Values.Sum()} moves.",
        GameState.RoundDone => Moves > Results[CurrentGoal] ? $"Your best is {Results[CurrentGoal]} moves." : "Can it be done in fewer moves?",
        _ when Board.IsTurnMissing => "That was a straight line. The robot has to turn on the way.",
        _ => $"Bring {(CurrentGoal.Symbol == GoalSymbol.Rainbow ? "any" : $"the {CurrentGoal.Color}".ToLowerInvariant())} robot here, with at least one turn."
    };

    /// <summary>What to do next, on the big button that is shown when no round is being played.</summary>
    public string MainAction => State switch
    {
        GameState.RoundDone => "Next round",
        GameState.GameDone => "New game",
        _ => "Start"
    };

    public IRelayCommand MainCommand => State switch
    {
        GameState.RoundDone => NextRoundCommand,
        GameState.GameDone => NewGameCommand,
        _ => StartRoundCommand
    };

    public GameVM()
    {
        Fields = [.. GameBoard.Positions.Select(p => new FieldVM(this, p))];
        Robots = [.. Board.Robots.Select(r => new RobotVM(this, r.Color))];
        ShowBoard();
    }

    /// <summary>Starts over on a new board.</summary>
    [RelayCommand]
    public void NewGame()
    {
        Board = new();
        Results.Clear();
        moves.Clear();
        watch.Reset();
        StopRound(GameState.RoundReady);
        ShowBoard();
    }

    // Can be started again before the timer of the previous round has stopped.
    [RelayCommand(CanExecute = nameof(IsReady), AllowConcurrentExecutions = true)]
    public async Task StartRound()
    {
        moves.Clear();
        watch.Reset();
        StopRound(GameState.RoundInProgress);
        watch.Start();
        using var round = timer = new(TimeSpan.FromMilliseconds(200)); // More often than the time changes, so that it is never late.
        while (await round.WaitForNextTickAsync()) OnPropertyChanged(nameof(Time));
    }

    [RelayCommand(CanExecute = nameof(IsRoundDone), AllowConcurrentExecutions = true)]
    public Task NextRound()
    {
        Board.NextRound();
        return StartRound();
    }

    /// <summary>Continues with the next round, with the robots where this one started.</summary>
    [RelayCommand(CanExecute = nameof(IsPlaying), AllowConcurrentExecutions = true)]
    public Task SkipRound()
    {
        Board.ResetRobots();
        if (!Board.IsLastRound) return NextRound();

        StopRound(GameState.GameDone);
        return Task.CompletedTask;
    }

    /// <summary>Plays the round again from the start.</summary>
    [RelayCommand(CanExecute = nameof(CanRestart), AllowConcurrentExecutions = true)]
    public Task RestartRound()
    {
        Board.ResetRobots();
        return StartRound();
    }

    /// <summary>Takes the last move back, by doing the others again.</summary>
    [RelayCommand(CanExecute = nameof(CanUndo))]
    public void Undo()
    {
        SelectedRobot = moves[^1].Robot;
        moves.RemoveAt(moves.Count - 1);
        Board.ResetRobots();
        foreach (var (robot, direction) in moves) Board.Slide(robot, direction);
        Refresh();
    }

    public void SelectRobot(PieceColor color)
    {
        if (!IsPlaying || isSliding) return;
        SelectedRobot = Board.Robots.Find(r => r.Color == color);
        Refresh();
    }

    /// <summary>Slides the selected robot until something stops it. It stays selected, so it can continue.</summary>
    public async Task MoveRobot(Direction direction)
    {
        if (isSliding || SelectedRobot is not { } robot || !Board.CanMove(robot.Position, direction)) return;

        var round = timer;
        Board.Slide(robot, direction);
        moves.Add((robot, direction));
        isSliding = true;
        Refresh();
        await Task.Delay(SlideTime);
        if (timer != round) return; // The round ended while the robot was sliding.

        isSliding = false;
        if (!Board.IsGoalReached) Refresh();
        else
        {
            Results[CurrentGoal] = Math.Min(Moves, Results.GetValueOrDefault(CurrentGoal, int.MaxValue));
            StopRound(Board.IsLastRound ? GameState.GameDone : GameState.RoundDone);
        }
    }

    private void StopRound(GameState newState)
    {
        timer?.Dispose();
        timer = null;
        watch.Stop();
        isSliding = false;
        SelectedRobot = null;
        State = newState;
        Refresh();
    }

    private void ShowBoard()
    {
        Goals = [.. Board.Goals.Select(g => new GoalVM(this, g))];
        Walls = [.. Board.Walls];
        Refresh();
    }

    /// <summary>Reads everything from the board again. The view only updates what is different.</summary>
    private void Refresh()
    {
        Arrows = isSliding || SelectedRobot is not { Position: var start } ? [] :
            [.. from direction in Enum.GetValues<Direction>()
                where Board.CanMove(start, direction)
                select new ArrowVM(this, start.Next(direction), direction)];

        foreach (var field in Fields) field.Refresh();
        foreach (var robot in Robots) robot.Refresh();
        foreach (var goal in Goals) goal.Refresh();
        OnPropertyChanged(string.Empty);
        foreach (var command in (IRelayCommand[])[StartRoundCommand, NextRoundCommand, SkipRoundCommand, RestartRoundCommand, UndoCommand])
            command.NotifyCanExecuteChanged();
    }
}

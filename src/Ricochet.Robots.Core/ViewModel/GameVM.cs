namespace Ricochet.Robots.ViewModel;

public partial class GameVM : ObservableObject
{
    private readonly Stopwatch watch = new();
    private PeriodicTimer? timer; // Only set during a round.
    private bool isSliding;

    public GameBoard Board { get; private set; } = new();
    public IReadOnlyList<FieldVM> Fields { get; }
    public Goal CurrentGoal => Board.CurrentGoal;
    public string Time => $"{(int)watch.Elapsed.TotalMinutes}:{watch.Elapsed:ss}";
    [ObservableProperty] public partial int Moves { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status), nameof(IsNotPlaying))]
    [NotifyCanExecuteChangedFor(nameof(StartRoundCommand), nameof(SkipRoundCommand), nameof(NewRoundCommand), nameof(ResetRoundCommand))]
    public partial GameState State { get; private set; }
    public bool IsReady => State == GameState.RoundReady;
    public bool IsPlaying => State == GameState.RoundInProgress;
    public bool IsNotPlaying => !IsPlaying;
    public bool IsRoundDone => State == GameState.RoundDone;
    public bool IsDone => State is GameState.RoundDone or GameState.GameDone;
    public string Status => State switch
    {
        GameState.RoundReady => $"Ready ({Board.RoundNumber}/{Board.Goals.Count})",
        GameState.RoundDone => "Round Done",
        GameState.GameDone => "Game Done",
        _ => ""
    };

    public Robot? SelectedRobot { get; private set { field = value; Refresh(); } }

    /// <summary>The fields next to the selected robot that it can move to.</summary>
    internal Dictionary<Position, Direction> Arrows { get; private set; } = [];

    public GameVM() => Fields = [.. GameBoard.Positions.Select(p => new FieldVM(this, p))];

    /// <summary>Starts over on a new board.</summary>
    [RelayCommand]
    public void NewGame()
    {
        Board = new();
        PrepareRound();
    }

    [RelayCommand(CanExecute = nameof(IsRoundDone))]
    public void NewRound()
    {
        Board.NextRound();
        PrepareRound();
    }

    [RelayCommand(CanExecute = nameof(IsDone))]
    public void ResetRound()
    {
        Board.ResetRobots();
        PrepareRound();
    }

    // Can be started again before the timer of the previous round has stopped.
    [RelayCommand(CanExecute = nameof(IsReady), AllowConcurrentExecutions = true)]
    public async Task StartRound()
    {
        State = GameState.RoundInProgress;
        watch.Start();
        using var round = timer = new(TimeSpan.FromSeconds(1));
        while (await round.WaitForNextTickAsync()) OnPropertyChanged(nameof(Time));
    }

    [RelayCommand(CanExecute = nameof(IsPlaying))]
    public void SkipRound()
    {
        Board.ResetRobots();
        EndRound();
    }

    public void SelectRobot(PieceColor color)
    {
        if (IsPlaying && !isSliding) SelectedRobot = Board.Robots.Find(r => r.Color == color);
    }

    /// <summary>Slides the selected robot until something stops it.</summary>
    public async Task MoveRobot(Direction direction)
    {
        if (SelectedRobot is not { } robot || !Board.CanMove(robot.Position, direction)) return;

        var round = timer;
        isSliding = true;
        SelectedRobot = null;
        do
        {
            robot.Move(direction);
            Refresh();
            await Task.Delay(100);
            if (timer != round) return; // The round ended while the robot was sliding.
        }
        while (Board.CanMove(robot.Position, direction));
        isSliding = false;

        Moves++;
        if (Board.IsGoalReached) EndRound();
    }

    private void EndRound() => StopRound(Board.IsLastRound ? GameState.GameDone : GameState.RoundDone);

    private void PrepareRound()
    {
        StopRound(GameState.RoundReady);
        Moves = 0;
        watch.Reset();
        OnPropertyChanged(string.Empty); // Everything can be different.
    }

    private void StopRound(GameState newState)
    {
        timer?.Dispose();
        timer = null;
        watch.Stop();
        isSliding = false;
        SelectedRobot = null;
        State = newState;
        OnPropertyChanged(nameof(Time));
    }

    private void Refresh()
    {
        Arrows = SelectedRobot is not { Position: var from } ? [] :
            Enum.GetValues<Direction>().Where(d => Board.CanMove(from, d)).ToDictionary(from.Next);
        foreach (var field in Fields) field.Refresh();
    }
}

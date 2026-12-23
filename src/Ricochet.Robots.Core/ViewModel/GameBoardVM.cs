namespace Ricochet.Robots.ViewModel;

public partial class GameBoardVM : ObservableObject
{
    private GameBoard GameBoard = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateInProgress))]
    [NotifyPropertyChangedFor(nameof(StateNotInProgress))]
    [NotifyPropertyChangedFor(nameof(StateString))]
    public partial GameState State { get; private set; }
    public bool StateInProgress => State == GameState.RoundInProgress;
    public bool StateNotInProgress => !StateInProgress;
    public string StateString => State == GameState.RoundReady ? $"Ready ({GameBoard.RoundNumber}/{Goals.Count})" : State == GameState.RoundDone ? "Round Done" : State == GameState.GameDone ? "Game Done" : "";

    public FieldVM? Field(int x, int y) => x < 0 || y < 0 || x >= GameBoard.Size || y >= GameBoard.Size ? null : Fields[x + y * GameBoard.Size];
    public FieldVM? Field(Point p) => Field(p.X, p.Y);
    public FieldVM? LeftOfField(Point p) => Field(p.X - 1, p.Y);
    public FieldVM? AboveOfField(Point p) => Field(p.X, p.Y - 1);
    public FieldVM? RightOfField(Point p) => Field(p.X + 1, p.Y);
    public FieldVM? BelowOfField(Point p) => Field(p.X, p.Y + 1);

    // The fields are the same for every board, so the view models (and their views) are reused between rounds.
    public List<FieldVM> Fields { get; }
    public Goal CurrentGoal => GameBoard.CurrentGoal;
    public List<Goal> Goals => GameBoard.Goals;
    public List<Robot> Robots => GameBoard.Robots;
    public List<Wall> Walls => GameBoard.Walls;

    [ObservableProperty]
    public partial int Counter { get; private set; }
    private PeriodicTimer? timer;
    private readonly Stopwatch watch = new();
    public string TimerNowString => $"{(int)watch.Elapsed.TotalMinutes}:{watch.Elapsed.Seconds:00}";

    // Set while a robot is sliding.
    private CancellationTokenSource? currentMove;

    public Robot? SelectedRobot { get; private set; }

    public PieceColor CurrentGoalColor => CurrentGoal.GoalColor;
    public string CurrentGoalSymbolPath => CurrentGoal.SymbolPath;

    public GameBoardVM()
    {
        Fields = GameBoard.Fields.Select(f => new FieldVM(this, f)).ToList();
        Robots.ForEach(r => r.SaveStartPosition());
    }

    public void StartRound()
    {
        State = GameState.RoundInProgress;
        watch.Start();
        timer = new(TimeSpan.FromSeconds(1));
        UpdateTime(timer);
    }

    private async void UpdateTime(PeriodicTimer runningTimer)
    {
        // Stops when the timer is disposed.
        while (await runningTimer.WaitForNextTickAsync()) OnPropertyChanged(nameof(TimerNowString));
    }

    public void SkipRound() => FinishRound();

    /// <summary>Starts over on a new board.</summary>
    public void NewGame()
    {
        GameBoard = new();
        PrepareRound();
    }

    /// <summary>Continues on the same board with the next goal. The robots stay where they are.</summary>
    public void NewRound()
    {
        if (!GameBoard.HasRemainingGoals) return;

        GameBoard.NextGoal();
        PrepareRound();
    }

    private void PrepareRound()
    {
        EndRound(GameState.RoundReady);
        ResetScore();
        Robots.ForEach(r => r.SaveStartPosition());

        OnPropertyChanged(nameof(StateString));
        OnPropertyChanged(nameof(CurrentGoalColor));
        OnPropertyChanged(nameof(CurrentGoalSymbolPath));
        foreach (var field in Fields) field.NPC_All();
    }

    public void ResetRound()
    {
        EndRound(GameState.RoundReady);
        ResetScore();

        // Move all robots before notifying, as two robots can be on the same field until then.
        var changedFields = Robots.Select(r => r.Position).ToList();
        Robots.ForEach(r => r.MoveToStartPosition());
        changedFields.AddRange(Robots.Select(r => r.Position));
        foreach (var position in changedFields.Distinct()) Field(position)?.NPC_Robot();
    }

    public void RobotSelected(FieldVM field)
    {
        if (!StateInProgress || currentMove != null) return;

        SelectRobot(Robots.SingleOrDefault(r => r.Position == field.Position));
    }

    public void RobotSelected(PieceColor color) => RobotSelected(Field(Robots.Single(r => r.Color == color).Position)!);

    /// <summary>Moves the selected robot, if there is an arrow in that direction.</summary>
    public async Task MoveSelectedRobot(int direction)
    {
        if (SelectedRobot is not { } robot) return;

        var field =
            direction == 0 ? LeftOfField(robot.Position) :
            direction == 1 ? AboveOfField(robot.Position) :
            direction == 2 ? RightOfField(robot.Position) :
            BelowOfField(robot.Position);
        if (field != null && (field.CanMoveLeft || field.CanMoveUp || field.CanMoveRight || field.CanMoveDown)) await RobotDirectionSelected(field, direction);
    }

    public async Task RobotDirectionSelected(FieldVM? newField, int direction)
    {
        if (!StateInProgress || SelectedRobot is not { } robot) return;

        SelectRobot(null);

        using var move = new CancellationTokenSource();
        currentMove = move;
        try
        {
            while (newField != null && ((direction == 0 && newField.CanSimpleMoveLeft) || (direction == 1 && newField.CanSimpleMoveUp) || (direction == 2 && newField.CanSimpleMoveRight) || (direction == 3 && newField.CanSimpleMoveDown)))
            {
                var oldField = Field(robot.Position);
                robot.X = newField.X;
                robot.Y = newField.Y;
                oldField?.NPC_Robot();
                newField.NPC_Robot();

                newField =
                    direction == 0 ? LeftOfField(robot.Position) :
                    direction == 1 ? AboveOfField(robot.Position) :
                    direction == 2 ? RightOfField(robot.Position) :
                    BelowOfField(robot.Position);

                await Task.Delay(100, move.Token);
                move.Token.ThrowIfCancellationRequested();
            }
        }
        catch (OperationCanceledException)
        {
            // The round ended while the robot was sliding.
            return;
        }

        currentMove = null;
        Counter++;
        if (CurrentGoal.IsReachedBy(robot)) FinishRound();
    }

    // The game is done when all goals have been played.
    private void FinishRound() => EndRound(GameBoard.HasRemainingGoals ? GameState.RoundDone : GameState.GameDone);

    private void EndRound(GameState newState)
    {
        currentMove?.Cancel();
        currentMove = null;
        timer?.Dispose();
        watch.Stop();
        SelectRobot(null);
        State = newState;
        OnPropertyChanged(nameof(TimerNowString));
    }

    private void ResetScore()
    {
        Counter = 0;
        watch.Reset();
        OnPropertyChanged(nameof(TimerNowString));
    }

    private void SelectRobot(Robot? robot)
    {
        var previousRobot = SelectedRobot;
        SelectedRobot = robot;
        if (previousRobot != null) NotifyArrowsAround(previousRobot.Position);
        if (robot != null) NotifyArrowsAround(robot.Position);
    }

    private void NotifyArrowsAround(Point p)
    {
        LeftOfField(p)?.NPC(nameof(FieldVM.CanMoveLeft));
        AboveOfField(p)?.NPC(nameof(FieldVM.CanMoveUp));
        RightOfField(p)?.NPC(nameof(FieldVM.CanMoveRight));
        BelowOfField(p)?.NPC(nameof(FieldVM.CanMoveDown));
    }
}

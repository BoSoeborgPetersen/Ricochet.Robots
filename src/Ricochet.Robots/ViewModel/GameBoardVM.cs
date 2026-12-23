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
    public string StateString => State == GameState.RoundReady ? "Ready" : State == GameState.RoundDone ? "Round Done" : State == GameState.GameDone ? "Game Done" : "";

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
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Stopwatch watch = new();
    public string TimerNowString => $"{(int)watch.Elapsed.TotalMinutes}:{watch.Elapsed.Seconds:00}";

    // Set while a robot is sliding.
    private CancellationTokenSource? currentMove;

    public Robot? SelectedRobot { get; private set; }

    public Color CurrentGoalColor => CurrentGoal.GoalColor;
    public string CurrentGoalSymbolPath => CurrentGoal.SymbolPath;

    public GameBoardVM()
    {
        Fields = GameBoard.Fields.Select(f => new FieldVM(this, f)).ToList();
        timer.Tick += (s, e) => OnPropertyChanged(nameof(TimerNowString));
        Robots.ForEach(r => r.SaveStartPosition());
    }

    public void StartRound()
    {
        State = GameState.RoundInProgress;
        timer.Start();
        watch.Start();
    }

    public void SkipRound() => EndRound(GameState.RoundDone);

    public void NewRound()
    {
        EndRound(GameState.RoundReady);
        ResetScore();

        GameBoard = new();
        Robots.ForEach(r => r.SaveStartPosition());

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

    public async void RobotDirectionSelected(FieldVM? newField, int direction)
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
        if (CurrentGoal.IsReachedBy(robot)) EndRound(GameState.RoundDone);
    }

    private void EndRound(GameState newState)
    {
        currentMove?.Cancel();
        currentMove = null;
        timer.Stop();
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

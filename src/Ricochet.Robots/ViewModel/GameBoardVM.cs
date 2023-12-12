using Timer = Ricochet.Robots.Model.Timer;

namespace Ricochet.Robots.ViewModel;

public partial class GameBoardVM : ObservableObject
{
    private GameBoard GameBoard;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateInProgress))]
    [NotifyPropertyChangedFor(nameof(StateNotInProgress))]
    [NotifyPropertyChangedFor(nameof(StateString))]
    private GameState state;
    public bool StateInProgress => State == GameState.RoundInProgress;
    public bool StateNotInProgress => !StateInProgress;
    public string StateString => State == GameState.RoundReady ? "Ready" : State == GameState.RoundDone ? "Round Done" : State == GameState.GameDone ? "Game Done" : "";

    public List<Field> Fields { get; private set; }
    public Field Field(int x, int y) => x < 0 || y < 0 || x >= 16 || y >= 16 ? null : Fields[x + y * 16];
    public Field Field(Point p) => Field(p.X, p.Y);
    public Field LeftOfField(Point p) => Field(p.X - 1, p.Y);
    public Field AboveOfField(Point p) => Field(p.X, p.Y - 1);
    public Field RightOfField(Point p) => Field(p.X + 1, p.Y);
    public Field BelowOfField(Point p) => Field(p.X, p.Y + 1);
    public bool HasLeftOfField(Point p) => LeftOfField(p) != null;
    public bool HasAboveOfField(Point p) => AboveOfField(p) != null;
    public bool HasRightOfField(Point p) => RightOfField(p) != null;
    public bool HasBelowOfField(Point p) => BelowOfField(p) != null;

    public Goal CurrentGoal => GameBoard.CurrentGoal;
    public List<Goal> Goals => GameBoard.Goals;
    public List<Wall> Walls => GameBoard.Walls;




    private bool RobotSelectedMutex;
    private readonly Timer Timer;
    private static readonly Random metaRandom = new();
    private readonly Random rand = new(metaRandom.Next());

    public int Counter { get; private set; }
    public DateTime TimerStart { get; private set; }
    public List<Robot> Robots { get; private set; }
    public List<RobotStartPosition> RobotStartPositions { get; private set; }

    public List<Field> SpecialFields { get; private set; }

    public Robot SelectedRobot { get; private set; }


    public int TimerNow => TimerStart == default ? 0 : (int)TimeSpan.FromTicks(DateTime.Now.Ticks - TimerStart.Ticks).TotalSeconds / 1;
    public string TimerNowString => (TimerNow / 60 > 0 ? TimerNow / 60 + "m " : "") + TimerNow % 60 + "s";

    public Color CurrentGoalColor => GameBoard.CurrentGoal == null ? Colors.Transparent : GameBoard.CurrentGoal.GoalColor;
    public int CurrentGoalSymbol => GameBoard.CurrentGoal == null ? -1 : GameBoard.CurrentGoal.Symbol;
    public string CurrentGoalSymbolPath =>
        CurrentGoalSymbol == 0 ? "/Image/Saturn.png" :
        CurrentGoalSymbol == 1 ? "/Image/Moon.png" :
        CurrentGoalSymbol == 2 ? "/Image/Star.gif" :
        CurrentGoalSymbol == 3 ? "/Image/Triangle.gif" :
        CurrentGoalSymbol == 4 ? "/Image/RoundRainbow.png" :
        "/Image/Moon.png";

    public GameBoardVM()
    {
        Fields = Enumerable.Range(0, 16 * 16).Select(x => new Field(this, x % 16, x / 16)).ToList();

        SpecialFields = Fields.Where(f => (f.X == 7 || f.X == 8) && (f.Y == 7 || f.Y == 8)).ToList();

        Timer = new Timer(this);

        NewRound();
    }

    public void StartRound()
    {
        State = GameState.RoundInProgress;
        TimerStart = DateTime.Now;
        Timer.StartTimer();

        RobotSelectedMutex = false;
        SelectedRobot = null;
    }

    public void SkipRound()
    {
        EndGame();
    }

    public void NewRound()
    {
        Counter = 0;
        NPC(nameof(Counter));
        TimerStart = default;
        NPC(nameof(TimerNowString));

        State = GameState.RoundReady;

        Robots = [];
        foreach (int i in Enumerable.Range(0, 5)) Robots.Add(new Robot(this, i));
        RobotStartPositions = Robots.Select(x => new RobotStartPosition(this, x.Number, x.X, x.Y)).ToList();

        GameBoard = new();

        foreach (Field field in Fields) field.NPC_All();
    }

    public void ResetRound()
    {
        State = GameState.RoundReady;
        foreach (Robot robot in Robots)
        {
            RobotStartPosition position = RobotStartPositions.Single(x => x.Color == robot.Color);

            Field oldField = Field(robot.Position);

            robot.X = position.X;
            robot.Y = position.Y;

            Field newField = Field(robot.Position);

            if (robot.X != 0 && HasLeftOfField(robot.Position)) LeftOfField(robot.Position).NPC("CanMoveLeft");
            if (robot.Y != 0 && HasAboveOfField(robot.Position)) AboveOfField(robot.Position).NPC("CanMoveUp");
            if (robot.X != 15 && HasRightOfField(robot.Position)) RightOfField(robot.Position).NPC("CanMoveRight");
            if (robot.Y != 15 && HasBelowOfField(robot.Position)) BelowOfField(robot.Position).NPC("CanMoveDown");

            oldField.NPC("HasRobot");
            oldField.NPC("RobotColor");
            oldField.NPC("RobotBorderColor");
            newField.NPC("HasRobot");
            newField.NPC("RobotColor");
            newField.NPC("RobotBorderColor");
        }
    }

    public void RobotSelected(Field _field)
    {
        if (!RobotSelectedMutex)
        {
            RobotSelectedMutex = true;

            if (SelectedRobot != null)
            {
                Robot selectedRobot = SelectedRobot;
                SelectedRobot = null;
                if (HasLeftOfField(selectedRobot.Position)) LeftOfField(selectedRobot.Position).NPC("CanMoveLeft");
                if (HasAboveOfField(selectedRobot.Position)) AboveOfField(selectedRobot.Position).NPC("CanMoveUp");
                if (HasRightOfField(selectedRobot.Position)) RightOfField(selectedRobot.Position).NPC("CanMoveRight");
                if (HasBelowOfField(selectedRobot.Position)) BelowOfField(selectedRobot.Position).NPC("CanMoveDown");
            }
            SelectedRobot = Robots.Single(x => x.X == _field.X && x.Y == _field.Y);
            if (SelectedRobot.X != 0 && HasLeftOfField(SelectedRobot.Position)) LeftOfField(SelectedRobot.Position).NPC("CanMoveLeft");
            if (SelectedRobot.Y != 0 && HasAboveOfField(SelectedRobot.Position)) AboveOfField(SelectedRobot.Position).NPC("CanMoveUp");
            if (SelectedRobot.X != 15 && HasRightOfField(SelectedRobot.Position)) RightOfField(SelectedRobot.Position).NPC("CanMoveRight");
            if (SelectedRobot.Y != 15 && HasBelowOfField(SelectedRobot.Position)) BelowOfField(SelectedRobot.Position).NPC("CanMoveDown");

            RobotSelectedMutex = false;
        }
    }

    public async void RobotDirectionSelected(Field _newField, int _direction)
    {
        Robot selectedRobot = SelectedRobot;
        SelectedRobot = null;

        if (selectedRobot.X != 0 && HasLeftOfField(selectedRobot.Position)) LeftOfField(selectedRobot.Position).NPC("CanMoveLeft");
        if (selectedRobot.Y != 0 && HasAboveOfField(selectedRobot.Position)) AboveOfField(selectedRobot.Position).NPC("CanMoveUp");
        if (selectedRobot.X != 15 && HasRightOfField(selectedRobot.Position)) RightOfField(selectedRobot.Position).NPC("CanMoveRight");
        if (selectedRobot.Y != 15 && HasBelowOfField(selectedRobot.Position)) BelowOfField(selectedRobot.Position).NPC("CanMoveDown");

        Field oldField = Field(selectedRobot.Position);
        //Field newField = Fields.Single(x => x.X == selectedRobot.X + (_direction == 0 ? -1 : _direction == 2 ? 1 : 0) && x.Y == selectedRobot.Y + (_direction == 1 ? -1 : _direction == 3 ? 1 : 0));

        while (_newField != null && ((_direction == 0 && _newField.CanSimpleMoveLeft) || (_direction == 1 && _newField.CanSimpleMoveUp) || (_direction == 2 && _newField.CanSimpleMoveRight) || (_direction == 3 && _newField.CanSimpleMoveDown)))
        {
            if (_direction == 0) selectedRobot.X -= 1;
            if (_direction == 1) selectedRobot.Y -= 1;
            if (_direction == 2) selectedRobot.X += 1;
            if (_direction == 3) selectedRobot.Y += 1;

            oldField.NPC("HasRobot");
            oldField.NPC("RobotColor");
            oldField.NPC("RobotBorderColor");
            _newField.NPC("HasRobot");
            _newField.NPC("RobotColor");
            _newField.NPC("RobotBorderColor");

            oldField = Field(selectedRobot.Position);
            _newField =
                _direction == 0 ? LeftOfField(selectedRobot.Position) : 
                _direction == 1 ? AboveOfField(selectedRobot.Position) : 
                _direction == 2 ? RightOfField(selectedRobot.Position) : 
                _direction == 3 ? BelowOfField(selectedRobot.Position) :
                null;

            //Sleep(100);
            await Task.Delay(100);
        }

        Counter++;
        NPC(nameof(Counter));

        // Check if the robot is in goal.
        if (selectedRobot.Position == GameBoard.CurrentGoal.Position && (selectedRobot.Color == GameBoard.CurrentGoal.GoalColor || GameBoard.CurrentGoal.SymbolNumber == 4))
            {
            EndGame();
        }
    }

    private void EndGame()
    {
        State = GameState.RoundDone;
        Timer.StopTimer();
    }

    public void NPC(string pn) => OnPropertyChanged(pn);
}

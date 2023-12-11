namespace Ricochet.Robots.Model;

public class GameBoard : ObservableObject
{
    private bool RobotSelectedMutex;
    private Timer Timer;
    private static Random metaRandom = new Random();
    private Random rand;

    public Action StateChangeAction { get; set; }

    public GameState State { get; private set; }

    public Goal CurrentGoal { get; private set; }
    public int Counter { get; private set; }
    public DateTime TimerStart { get; private set; }

    public List<Field> Fields { get; private set; }
    public List<Row> Rows { get; private set; }
    public List<Robot> Robots { get; private set; }
    public List<RobotStartPosition> RobotStartPositions { get; private set; }

    public List<Color> RobotColors { get; } = [Colors.Purple, Colors.Blue, Colors.Green, Colors.Yellow, Colors.Red];
    public List<Color> GoalColors { get; } = [Colors.Blue, Colors.Green, Colors.Yellow, Colors.Red, Colors.Purple];
    public List<Field> SpecialFields { get; private set; }
    public List<Wall> Walls { get; private set; }
    public List<Goal> Goals { get; private set; }

    public Robot SelectedRobot { get; private set; }

    public bool StateInProgress => State == GameState.RoundInProgress;
    public bool StateNotInProgress => !StateInProgress;
    public string StateString => State == GameState.RoundReady ? "Ready" : State == GameState.RoundDone ? "Round Done" : State == GameState.GameDone ? "Game Done" : "";

    public int TimerNow => TimerStart == default(DateTime) ? 0 : (int)TimeSpan.FromTicks(DateTime.Now.Ticks - TimerStart.Ticks).TotalSeconds / 1;
    public string TimerNowString => (TimerNow / 60 > 0 ? TimerNow / 60 + "m " : "") + TimerNow % 60 + "s";

    public Color CurrentGoalColor => CurrentGoal == null ? Colors.Transparent : CurrentGoal.GoalColor;
    public int CurrentGoalSymbol => CurrentGoal == null ? -1 : CurrentGoal.Symbol;
    public string CurrentGoalSymbolPath => 
        CurrentGoalSymbol == 0 ? "/Image/Saturn.png" : 
        CurrentGoalSymbol == 1 ? "/Image/Moon.png" : 
        CurrentGoalSymbol == 2 ? "/Image/Star.gif" : 
        CurrentGoalSymbol == 3 ? "/Image/Triangle.gif" : 
        CurrentGoalSymbol == 4 ? "/Image/RoundRainbow.png" :
        "/Image/Moon.png";

    public GameBoard(Action _stateChangeAction)
    {
        StateChangeAction = _stateChangeAction;

        Fields = Enumerable.Range(0, 16 * 16).Select(x => new Field(this, x % 16, x / 16)).ToList();
        Rows = Enumerable.Range(0, 16).Select(x => new Row(this, x, Fields.Where(y => y.Y == x).ToList())).ToList();

        SpecialFields = Fields.Where(x => (x.X == 7 || x.X == 8) && (x.Y == 7 || x.Y == 8)).ToList();

        rand = new Random(metaRandom.Next());

        Timer = new Timer(this);

        NewRound();
    }

    public void StartRound()
    {
        State = GameState.RoundInProgress;
        StateChangeAction();
        NPC(nameof(StateNotInProgress));
        NPC(nameof(StateString));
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
        TimerStart = default(DateTime);
        NPC(nameof(TimerNowString));

        State = GameState.RoundReady;
        StateChangeAction();
        NPC(nameof(StateNotInProgress));
        NPC(nameof(StateString));

        Robots = [];
        foreach (int i in Enumerable.Range(0, 5)) Robots.Add(new Robot(this, i));
        RobotStartPositions = Robots.Select(x => new RobotStartPosition(this, x.Number, x.X, x.Y)).ToList();

        Walls =
        [
            new Wall(this, 0, rand.Next(2 - 1, 7 - 1), true),
            new Wall(this, 0, rand.Next(16 - 7 - 1, 16 - 2 - 1), true),
            new Wall(this, 16 - 1, rand.Next(2 - 1, 7 - 1), true),
            new Wall(this, 16 - 1, rand.Next(16 - 7 - 1, 16 - 2 - 1), true),
            new Wall(this, rand.Next(2 - 1, 7 - 1), 0, false),
            new Wall(this, rand.Next(16 - 7 - 1, 16 - 2 - 1), 0, false),
            new Wall(this, rand.Next(2 - 1, 7 - 1), 16 - 1, false),
            new Wall(this, rand.Next(16 - 7 - 1, 16 - 2 - 1), 16 - 1, false),
        ];

        Goals = new List<Goal>();
        Goals.Add(GenerateGoal(1, 14, 1, 14, 16));
        foreach (Goal g in Enumerable.Range(0, 4).Select(x => GenerateGoal(1, 7, 1, 7, x * 4 + 0))) Goals.Add(g);
        foreach (Goal g in Enumerable.Range(0, 4).Select(x => GenerateGoal(8, 14, 1, 7, x * 4 + 1))) Goals.Add(g);
        foreach (Goal g in Enumerable.Range(0, 4).Select(x => GenerateGoal(1, 7, 8, 14, x * 4 + 2))) Goals.Add(g);
        foreach (Goal g in Enumerable.Range(0, 4).Select(x => GenerateGoal(8, 14, 8, 14, x * 4 + 3))) Goals.Add(g);

        //Walls = Enumerable.Range(0, 8).Select(x => new Wall(this, (((x / 2) - (x / 4)) % 2) + 7, (x / 4) + 7, x - (x / 2))).ToList();
        Walls = Walls.Concat(Enumerable.Range(0, 8).Select(x => new Wall(this, 7 + (x % 2) - (((x / 4) + (1 - (x % 2))) / 2), 7 + ((x % 4) / 2) - ((3 - (x / 2)) / 3), x / 4 == 0))).ToList();

        foreach (Goal g in Goals)
        {
            int i = rand.Next(0, 3);
            if (i == 0 || i == 3) Walls.Add(new Wall(this, g.X - 1, g.Y, false));
            if (i == 1 || i == 0) Walls.Add(new Wall(this, g.X, g.Y - 1, true));
            if (i == 2 || i == 1) Walls.Add(new Wall(this, g.X, g.Y, false));
            if (i == 2 || i == 2) Walls.Add(new Wall(this, g.X, g.Y, true));
        }

        CurrentGoal = Goals[rand.Next(0, 16)];

        foreach (Field field in Fields) field.NPC_All();
    }

    public void ResetRound()
    {
        State = GameState.RoundReady;
        StateChangeAction();
        NPC(nameof(StateNotInProgress));
        NPC(nameof(StateString));
        foreach (Robot robot in Robots)
        {
            RobotStartPosition position = RobotStartPositions.Single(x => x.Color == robot.Color);

            Field oldField = Fields.Single(x => x.X == robot.X && x.Y == robot.Y);

            robot.X = position.X;
            robot.Y = position.Y;

            Field newField = Fields.Single(x => x.X == robot.X && x.Y == robot.Y);

            if (robot.X != 0 && Fields.Any(x => x.X == robot.X - 1 && x.Y == robot.Y)) Fields.Single(x => x.X == robot.X - 1 && x.Y == robot.Y).NPC("CanMoveLeft");
            if (robot.Y != 0 && Fields.Any(x => x.X == robot.X && x.Y == robot.Y - 1)) Fields.Single(x => x.X == robot.X && x.Y == robot.Y - 1).NPC("CanMoveUp");
            if (robot.X != 15 && Fields.Any(x => x.X == robot.X + 1 && x.Y == robot.Y)) Fields.Single(x => x.X == robot.X + 1 && x.Y == robot.Y).NPC("CanMoveRight");
            if (robot.Y != 15 && Fields.Any(x => x.X == robot.X && x.Y == robot.Y + 1)) Fields.Single(x => x.X == robot.X && x.Y == robot.Y + 1).NPC("CanMoveDown");
            
            oldField.NPC("HasRobot");
            oldField.NPC("RobotColor");
            oldField.NPC("RobotBorderColor");
            newField.NPC("HasRobot");
            newField.NPC("RobotColor");
            newField.NPC("RobotBorderColor");
        }
    }

    public Goal GenerateGoal(int _minX, int _maxX, int _minY, int _maxY, int _number)
    {
        Goal g;
        do{ g = new Goal(this, rand.Next(_minX, _maxX), rand.Next(_minY, _maxY), _number); } 
        while((6 <= g.X && g.X <= 9 && 6 <= g.Y && g.Y <= 9) || Goals.Any(z => (z.X - 1) <= g.X && g.X <= (z.X + 1) && (z.Y - 1) <= g.Y && g.Y <= (z.Y + 1)) || Walls.Any(z => ((z.X - (z.IsHorizontal ? 1 : 0)) <= g.X && g.X <= (z.X + 1) && (z.Y - (!z.IsHorizontal ? 1 : 0)) <= g.Y && g.Y <= (z.Y + 1))));
        return g;
    }

    public Field Field(int _x, int _y) { return Fields[_x + _y * 16]; }

    public void RobotSelected(Field _field)
    {
        if (!RobotSelectedMutex)
        {
            RobotSelectedMutex = true;

            if (SelectedRobot != null)
            {
                Robot selectedRobot = SelectedRobot;
                SelectedRobot = null;
                if (Fields.Any(x => x.X == selectedRobot.X - 1 && x.Y == selectedRobot.Y)) Fields.Single(x => x.X == selectedRobot.X - 1 && x.Y == selectedRobot.Y).NPC("CanMoveLeft");
                if (Fields.Any(x => x.X == selectedRobot.X && x.Y == selectedRobot.Y - 1)) Fields.Single(x => x.X == selectedRobot.X && x.Y == selectedRobot.Y - 1).NPC("CanMoveUp");
                if (Fields.Any(x => x.X == selectedRobot.X + 1 && x.Y == selectedRobot.Y)) Fields.Single(x => x.X == selectedRobot.X + 1 && x.Y == selectedRobot.Y).NPC("CanMoveRight");
                if (Fields.Any(x => x.X == selectedRobot.X && x.Y == selectedRobot.Y + 1)) Fields.Single(x => x.X == selectedRobot.X && x.Y == selectedRobot.Y + 1).NPC("CanMoveDown");
            }
            SelectedRobot = Robots.Single(x => x.X == _field.X && x.Y == _field.Y);
            if (SelectedRobot.X != 0 && Fields.Any(x => x.X == _field.X - 1 && x.Y == _field.Y)) Fields.Single(x => x.X == _field.X - 1 && x.Y == _field.Y).NPC("CanMoveLeft");
            if (SelectedRobot.Y != 0 && Fields.Any(x => x.X == _field.X && x.Y == _field.Y - 1)) Fields.Single(x => x.X == _field.X && x.Y == _field.Y - 1).NPC("CanMoveUp");
            if (SelectedRobot.X != 15 && Fields.Any(x => x.X == _field.X + 1 && x.Y == _field.Y)) Fields.Single(x => x.X == _field.X + 1 && x.Y == _field.Y).NPC("CanMoveRight");
            if (SelectedRobot.Y != 15 && Fields.Any(x => x.X == _field.X && x.Y == _field.Y + 1)) Fields.Single(x => x.X == _field.X && x.Y == _field.Y + 1).NPC("CanMoveDown");

            RobotSelectedMutex = false;
        }
    }

    public async void RobotDirectionSelected(Field _newField, int _direction)
    {
        Robot selectedRobot = SelectedRobot;
        SelectedRobot = null;

        if (selectedRobot.X != 0 && Fields.Any(x => x.X == selectedRobot.X - 1 && x.Y == selectedRobot.Y)) Fields.Single(x => x.X == selectedRobot.X - 1 && x.Y == selectedRobot.Y).NPC("CanMoveLeft");
        if (selectedRobot.Y != 0 && Fields.Any(x => x.X == selectedRobot.X && x.Y == selectedRobot.Y - 1)) Fields.Single(x => x.X == selectedRobot.X && x.Y == selectedRobot.Y - 1).NPC("CanMoveUp");
        if (selectedRobot.X != 15 && Fields.Any(x => x.X == selectedRobot.X + 1 && x.Y == selectedRobot.Y)) Fields.Single(x => x.X == selectedRobot.X + 1 && x.Y == selectedRobot.Y).NPC("CanMoveRight");
        if (selectedRobot.Y != 15 && Fields.Any(x => x.X == selectedRobot.X && x.Y == selectedRobot.Y + 1)) Fields.Single(x => x.X == selectedRobot.X && x.Y == selectedRobot.Y + 1).NPC("CanMoveDown");
        
        Field oldField = Fields.Single(x => x.X == selectedRobot.X && x.Y == selectedRobot.Y);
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

            oldField = Fields.Single(x => x.X == selectedRobot.X && x.Y == selectedRobot.Y);
            _newField = Fields.SingleOrDefault(x => x.X == selectedRobot.X + (_direction == 0 ? -1 : _direction == 2 ? 1 : 0) && x.Y == selectedRobot.Y + (_direction == 1 ? -1 : _direction == 3 ? 1 : 0));

            //Sleep(100);
            await Task.Delay(100);
        }

        Counter++;
        NPC(nameof(Counter));

        // Check if the robot is in goal.
        if (selectedRobot.X == CurrentGoal.X && selectedRobot.Y == CurrentGoal.Y && (selectedRobot.Color == CurrentGoal.GoalColor || CurrentGoal.SymbolNumber == 4))
        {
            EndGame();
        }
    }

    private void EndGame()
    {
        State = GameState.RoundDone;
        StateChangeAction();
        NPC(nameof(StateNotInProgress));
        NPC(nameof(StateString));
        Timer.StopTimer();
    }

    public void NPC(string pn) => OnPropertyChanged(pn);
}

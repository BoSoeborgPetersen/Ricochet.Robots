namespace Ricochet.Robots.Model;

public partial class GameBoard : ObservableObject
{
    private static readonly Random metaRandom = new();
    private readonly Random rand = new(metaRandom.Next());
    public List<Field> Fields { get; } = Enumerable.Range(0, 16).SelectMany(y => Enumerable.Range(0, 16).Select(x => new Field(x, y))).ToList();
    public List<Field> CenterFields { get; private set; }
    public Goal CurrentGoal { get; private set; }
    public List<Goal> Goals { get; private set; }
    public List<Robot> Robots { get; private set; }
    public List<Wall> Walls { get; private set; }

    public GameBoard()
    {
        CenterFields = Fields.Where(f => (f.X == 7 || f.X == 8) && (f.Y == 7 || f.Y == 8)).ToList();

        //Robots = [];
        //foreach (int i in Enumerable.Range(0, 5)) Robots.Add(new Robot(i));
        Robots = Enumerable.Range(0, 5).Select(i => new Robot(i)).ToList();

        Walls =
        [
            new Wall(0, rand.Next(1, 6), true),
            new Wall(0, rand.Next(8, 13), true),
            new Wall(15, rand.Next(1, 6), true),
            new Wall(15, rand.Next(8, 13), true),
            new Wall(rand.Next(1, 6), 0, false),
            new Wall(rand.Next(8, 13), 0, false),
            new Wall(rand.Next(1, 6), 15, false),
            new Wall(rand.Next(8, 13), 15, false),
        ];

        Goals = new List<Goal>();
        Goals.Add(GenerateGoal(1, 14, 1, 14, 16));
        foreach (Goal g in Enumerable.Range(0, 4).Select(x => GenerateGoal(1, 7, 1, 7, x * 4 + 0))) Goals.Add(g);
        foreach (Goal g in Enumerable.Range(0, 4).Select(x => GenerateGoal(8, 14, 1, 7, x * 4 + 1))) Goals.Add(g);
        foreach (Goal g in Enumerable.Range(0, 4).Select(x => GenerateGoal(1, 7, 8, 14, x * 4 + 2))) Goals.Add(g);
        foreach (Goal g in Enumerable.Range(0, 4).Select(x => GenerateGoal(8, 14, 8, 14, x * 4 + 3))) Goals.Add(g);

        //Walls = Enumerable.Range(0, 8).Select(x => new Wall(this, (((x / 2) - (x / 4)) % 2) + 7, (x / 4) + 7, x - (x / 2))).ToList();
        Walls = Walls.Concat(Enumerable.Range(0, 8).Select(x => new Wall(7 + (x % 2) - (((x / 4) + (1 - (x % 2))) / 2), 7 + ((x % 4) / 2) - ((3 - (x / 2)) / 3), x / 4 == 0))).ToList();

        foreach (Goal g in Goals)
        {
            int i = rand.Next(0, 3);
            if (i == 0 || i == 3) Walls.Add(new Wall(g.X - 1, g.Y, false));
            if (i == 1 || i == 0) Walls.Add(new Wall(g.X, g.Y - 1, true));
            if (i == 2 || i == 1) Walls.Add(new Wall(g.X, g.Y, false));
            if (i == 3 || i == 2) Walls.Add(new Wall(g.X, g.Y, true));
        }

        CurrentGoal = Goals[rand.Next(0, 16)];

        CheckRobotPositions();
    }

    public Goal GenerateGoal(int _minX, int _maxX, int _minY, int _maxY, int _number)
    {
        Goal g;
        do { g = new Goal(rand.Next(_minX, _maxX), rand.Next(_minY, _maxY), _number); }
        while ((6 <= g.X && g.X <= 9 && 6 <= g.Y && g.Y <= 9) || Goals.Any(z => (z.X - 1) <= g.X && g.X <= (z.X + 1) && (z.Y - 1) <= g.Y && g.Y <= (z.Y + 1)) || Walls.Any(z => ((z.X - (z.IsHorizontal ? 1 : 0)) <= g.X && g.X <= (z.X + 1) && (z.Y - (!z.IsHorizontal ? 1 : 0)) <= g.Y && g.Y <= (z.Y + 1))));
        return g;
    }

    private void CheckRobotPositions()
    {
        foreach(var robot in Robots)
            while(CenterFields.Any(sf => sf.Position == robot.Position) || Robots.Any(r => r != robot && r.Position == robot.Position))
                robot.NewPosition();
    }
}

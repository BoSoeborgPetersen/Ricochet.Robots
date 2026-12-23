namespace Ricochet.Robots.Tests;

[TestClass]
public class GameBoardVMTests
{
    private const int Left = 0, Up = 1, Right = 2, Down = 3;

    private readonly GameBoardVM vm = new();

    /// <summary>Removes all walls and lines the robots up at the top, with the first one at the given position.</summary>
    private Robot PlaceRobots(int x, int y)
    {
        vm.Walls.Clear();
        for (int i = 0; i < 5; i++) (vm.Robots[i].X, vm.Robots[i].Y) = (i + 5, 0);
        (vm.Robots[0].X, vm.Robots[0].Y) = (x, y);
        return vm.Robots[0];
    }

    private Task Move(Robot robot, int direction)
    {
        vm.RobotSelected(vm.Field(robot.Position)!);
        var next = direction switch { Left => vm.LeftOfField(robot.Position), Up => vm.AboveOfField(robot.Position), Right => vm.RightOfField(robot.Position), _ => vm.BelowOfField(robot.Position) };
        return vm.RobotDirectionSelected(next, direction);
    }

    [TestMethod]
    [DataRow(Left, 0, 13)]
    [DataRow(Right, 15, 13)]
    [DataRow(Up, 2, 11)]
    [DataRow(Down, 2, 15)]
    public async Task RobotSlidesUntilItIsStopped(int direction, int x, int y)
    {
        var robot = PlaceRobots(2, 13);
        vm.Walls.Add(new Wall(2, 10, true));
        vm.StartRound();

        await Move(robot, direction);

        Assert.AreEqual(new Point(x, y), robot.Position);
        Assert.AreEqual(1, vm.Counter);
    }

    [TestMethod]
    public async Task RobotStopsAtAnotherRobot()
    {
        var robot = PlaceRobots(2, 15);
        (vm.Robots[1].X, vm.Robots[1].Y) = (5, 15);
        vm.StartRound();

        await Move(robot, Right);

        Assert.AreEqual(new Point(4, 15), robot.Position);
    }

    [TestMethod]
    public void ArrowsAreOnlyShownWhereTheRobotCanMove()
    {
        var robot = PlaceRobots(0, 15);
        vm.Walls.Add(new Wall(0, 14, true));
        vm.StartRound();
        vm.RobotSelected(vm.Field(robot.Position)!);

        Assert.IsTrue(vm.Field(1, 15)!.CanMoveRight);
        Assert.AreEqual(1, vm.Fields.Count(f => f.CanMoveLeft || f.CanMoveUp || f.CanMoveRight || f.CanMoveDown));
    }

    [TestMethod]
    public async Task ReachingTheGoalEndsTheRound()
    {
        var main = new MainVM();
        var game = main.GameBoard;
        var goal = game.CurrentGoal;
        var robot = game.Robots.First(r => goal.IsForAnyRobot || r.Color == goal.GoalColor);
        game.Walls.Clear();
        game.Walls.Add(new Wall(goal.X, goal.Y, false));
        for (int i = 0; i < 5; i++) (game.Robots[i].X, game.Robots[i].Y) = (i, 15);
        (robot.X, robot.Y) = (goal.X - 1, goal.Y);
        main.StartRoundCommand.Execute(null);
        bool newRoundNotified = false;
        main.NewRoundCommand.CanExecuteChanged += (s, e) => newRoundNotified = true;

        game.RobotSelected(game.Field(robot.Position)!);
        await game.RobotDirectionSelected(game.Field(goal.Position), Right);

        Assert.AreEqual(GameState.RoundDone, game.State);
        Assert.IsTrue(newRoundNotified);
        Assert.IsTrue(main.NewRoundCommand.CanExecute(null));
        Assert.IsFalse(main.SkipRoundCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task RobotsCannotMoveOutsideOfARound()
    {
        var robot = PlaceRobots(2, 13);

        await Move(robot, Right);
        Assert.AreEqual(new Point(2, 13), robot.Position);

        vm.StartRound();
        vm.RobotSelected(vm.Field(robot.Position)!);
        vm.SkipRound();
        Assert.IsNull(vm.SelectedRobot);
        await Move(robot, Right);
        Assert.AreEqual(new Point(2, 13), robot.Position);
    }

    [TestMethod]
    public async Task RobotsCanBeSelectedByColorAndMoved()
    {
        PlaceRobots(2, 13);
        vm.RobotSelected(PieceColor.Blue);
        Assert.IsNull(vm.SelectedRobot, "The round has not started");
        vm.StartRound();

        foreach (var robot in vm.Robots)
        {
            vm.RobotSelected(robot.Color);
            Assert.AreSame(robot, vm.SelectedRobot);
        }
        await vm.MoveSelectedRobot(Down);

        Assert.AreEqual(15, vm.Robots[4].Y);
        Assert.AreEqual(1, vm.Counter);
    }

    [TestMethod]
    [DataRow(Left)]
    [DataRow(Down)]
    public async Task MovingABlockedRobotDoesNotCount(int direction)
    {
        var robot = PlaceRobots(3, 13);
        vm.Walls.Add(new Wall(2, 13, false));
        vm.Walls.Add(new Wall(3, 13, true));
        vm.StartRound();
        await vm.MoveSelectedRobot(direction);
        vm.RobotSelected(robot.Color);

        await vm.MoveSelectedRobot(direction);

        Assert.AreEqual(new Point(3, 13), robot.Position);
        Assert.AreEqual(0, vm.Counter);
        Assert.AreSame(robot, vm.SelectedRobot);
    }

    [TestMethod]
    public async Task SecondClickOnAnArrowIsIgnored()
    {
        var robot = PlaceRobots(12, 13);
        vm.StartRound();

        var move = Move(robot, Right);
        await vm.RobotDirectionSelected(vm.Field(13, 13), Right);
        vm.RobotSelected(vm.Field(vm.Robots[1].Position)!);
        Assert.IsNull(vm.SelectedRobot);
        await move;

        Assert.AreEqual(1, vm.Counter);
    }

    [TestMethod]
    public async Task EndingTheRoundStopsASlidingRobot()
    {
        var robot = PlaceRobots(0, 13);
        vm.StartRound();

        var move = Move(robot, Right);
        vm.SkipRound();
        await move;

        Assert.IsLessThan(15, robot.X);
        Assert.AreEqual(0, vm.Counter);
    }

    [TestMethod]
    public async Task ResetRoundMovesTheRobotsBack()
    {
        // Let two robots swap places, as a field then briefly has to show either of them.
        var (first, second) = (vm.Robots[0], vm.Robots[1]);
        (first.X, first.Y, second.X, second.Y) = (second.X, second.Y, first.X, first.Y);
        foreach (var field in vm.Fields) field.PropertyChanged += (s, e) => _ = field.RobotColor;
        vm.StartRound();
        await Move(vm.Robots[2], vm.LeftOfField(vm.Robots[2].Position) != null ? Left : Right);

        vm.ResetRound();

        Assert.IsTrue(vm.Robots.All(r => r.Position == r.StartPosition));
        Assert.AreEqual(0, vm.Counter);
        Assert.AreEqual("0:00", vm.TimerNowString);
        Assert.AreEqual(GameState.RoundReady, vm.State);
    }

    [TestMethod]
    public void AGameHasOneRoundForEachGoal()
    {
        var main = new MainVM();
        var game = main.GameBoard;
        var walls = game.Walls;
        var played = new HashSet<Goal>();

        for (int round = 1; round <= 17; round++)
        {
            Assert.AreEqual($"Ready ({round}/17)", game.StateString);
            Assert.IsTrue(played.Add(game.CurrentGoal));
            main.StartRoundCommand.Execute(null);
            main.SkipRoundCommand.Execute(null);
            Assert.AreEqual(round < 17, main.NewRoundCommand.CanExecute(null));
            if (round < 17) main.NewRoundCommand.Execute(null);
        }
        Assert.AreEqual(GameState.GameDone, game.State);
        Assert.AreSame(walls, game.Walls);
        Assert.IsTrue(main.ResetRoundCommand.CanExecute(null));

        main.NewGameCommand.Execute(null);
        Assert.AreEqual("Ready (1/17)", game.StateString);
        Assert.AreNotSame(walls, game.Walls);
    }

    [TestMethod]
    public async Task TheViewIsNotifiedOfEveryChange()
    {
        // Copies the bound properties only when notified, like the view does, and compares them with the actual values.
        var properties = typeof(FieldVM).GetProperties().Where(p => p.Name is not (nameof(FieldVM.X) or nameof(FieldVM.Y) or nameof(FieldVM.Position)) && !p.Name.StartsWith("CanSimple")).ToList();
        var view = vm.Fields.ToDictionary(f => f, f => properties.ToDictionary(p => p.Name, p => p.GetValue(f)));
        foreach (var field in vm.Fields)
            field.PropertyChanged += (s, e) => view[field][e.PropertyName!] = typeof(FieldVM).GetProperty(e.PropertyName!)!.GetValue(field);
        void AssertViewIsUpToDate(string after)
        {
            foreach (var field in vm.Fields)
                foreach (var property in properties)
                    Assert.AreEqual(property.GetValue(field), view[field][property.Name], $"{property.Name} of {field.Position} after {after}");
        }

        vm.StartRound();
        foreach (var robot in vm.Robots)
        {
            vm.RobotSelected(vm.Field(robot.Position)!);
            AssertViewIsUpToDate("selecting");
            var (field, direction) = vm.Fields.Select(f => (f, f.CanMoveLeft ? Left : f.CanMoveUp ? Up : f.CanMoveRight ? Right : f.CanMoveDown ? Down : -1)).FirstOrDefault(f => f.Item2 >= 0, (vm.Fields[0], -1));
            if (direction >= 0) await vm.RobotDirectionSelected(field, direction);
            AssertViewIsUpToDate("moving");
            if (vm.State != GameState.RoundInProgress) break;
        }
        vm.ResetRound();
        AssertViewIsUpToDate("resetting");
        vm.StartRound();
        vm.RobotSelected(vm.Field(vm.Robots[0].Position)!);
        vm.SkipRound();
        AssertViewIsUpToDate("skipping");
        vm.NewRound();
        AssertViewIsUpToDate("a new round");
        vm.NewGame();
        AssertViewIsUpToDate("a new game");
    }
}

namespace Ricochet.Robots.Tests;

[TestClass]
public class GameVMTests
{
    private readonly GameVM vm = new();

    private FieldVM Field(Position position) => vm.Fields.Single(f => f.Position == position);

    /// <summary>Removes all walls and lines the robots up at the top, with the first one at the given position.</summary>
    private Robot PlaceRobots(int x, int y)
    {
        vm.Board.Walls.Clear();
        for (int i = 0; i < 5; i++) vm.Board.Robots[i].Position = new(i + 5, 0);
        vm.Board.Robots[0].Position = new(x, y);
        return vm.Board.Robots[0];
    }

    private Task Move(Robot robot, Direction direction)
    {
        vm.SelectRobot(robot.Color);
        return vm.MoveRobot(direction);
    }

    [TestMethod]
    [DataRow(Direction.Left, 0, 13)]
    [DataRow(Direction.Right, 15, 13)]
    [DataRow(Direction.Up, 2, 11)]
    [DataRow(Direction.Down, 2, 15)]
    public async Task RobotSlidesUntilItIsStopped(Direction direction, int x, int y)
    {
        var robot = PlaceRobots(2, 13);
        vm.Board.Walls.Add(new Wall(new(2, 10), true));
        vm.StartRoundCommand.Execute(null);

        await Move(robot, direction);

        Assert.AreEqual(new Position(x, y), robot.Position);
        Assert.AreEqual(1, vm.Moves);
    }

    [TestMethod]
    public void FieldsAreDescribedForScreenReaders()
    {
        PlaceRobots(2, 14);
        vm.Board.Walls.Add(new(new(2, 13), true));
        vm.Board.Goals[0] = new(new(2, 14), PieceColor.Red, GoalSymbol.Star);
        vm.Board.Goals[1] = new(new(3, 14), PieceColor.Purple, GoalSymbol.Rainbow);
        vm.StartRoundCommand.Execute(null);
        vm.SelectRobot(PieceColor.Purple);

        Assert.AreEqual("Row 15, column 3, Purple robot, Red Star goal, Wall Up", Field(new(2, 14)).Description);
        Assert.AreEqual("Row 15, column 4, Rainbow goal", Field(new(3, 14)).Description);
        Assert.AreEqual("Move Right", Field(new(3, 14)).ArrowDescription);
    }

    [TestMethod]
    public async Task RobotStopsAtAnotherRobot()
    {
        var robot = PlaceRobots(2, 15);
        vm.Board.Robots[1].Position = new(5, 15);
        vm.StartRoundCommand.Execute(null);

        await Move(robot, Direction.Right);

        Assert.AreEqual(new Position(4, 15), robot.Position);
    }

    [TestMethod]
    public void ArrowsAreOnlyShownWhereTheRobotCanMove()
    {
        var robot = PlaceRobots(0, 15);
        vm.Board.Walls.Add(new Wall(new(0, 14), true));
        vm.StartRoundCommand.Execute(null);
        vm.SelectRobot(robot.Color);

        Assert.AreSame(Field(new(1, 15)), vm.Fields.Single(f => f.HasArrow));
        Assert.AreEqual(Direction.Right, Field(new(1, 15)).Arrow);
    }

    /// <summary>Places the robot of the right color to the left of the goal, and the given number of fields below it.</summary>
    private Robot PlaceGoalRobot(int below)
    {
        var goal = vm.CurrentGoal;
        var robot = PlaceRobots(goal.Position.X - 1, goal.Position.Y + below);
        if (goal.Symbol == GoalSymbol.Rainbow) return robot;

        var goalRobot = vm.Board.Robots.Single(r => r.Color == goal.Color);
        (robot.Position, goalRobot.Position) = (goalRobot.Position, robot.Position);
        return goalRobot;
    }

    [TestMethod]
    public async Task TheGoalOnlyCountsAfterATurn()
    {
        var goal = vm.CurrentGoal.Position;
        var robot = PlaceGoalRobot(below: 0);
        var below = goal.Next(Direction.Down);
        vm.Board.Walls.UnionWith([Wall.At(robot.Position, Direction.Left), Wall.At(goal, Direction.Right), Wall.At(goal, Direction.Up), Wall.At(below, Direction.Down)]);
        vm.StartRoundCommand.Execute(null);

        // Going back and forth is not a turn.
        foreach (var direction in (Direction[])[Direction.Right, Direction.Left, Direction.Right])
        {
            Assert.AreEqual(GameState.RoundInProgress, vm.State);
            await Move(robot, direction);
        }
        Assert.AreEqual(goal, robot.Position);
        Assert.AreEqual(GameState.RoundInProgress, vm.State);

        await Move(robot, Direction.Down);
        Assert.AreEqual(below, robot.Position);
        Assert.AreEqual(GameState.RoundInProgress, vm.State);
        await Move(robot, Direction.Up);
        Assert.AreEqual(goal, robot.Position);
        Assert.AreEqual(GameState.RoundDone, vm.State);
        Assert.AreEqual(5, vm.Moves);

        vm.NewRound();
        Assert.AreEqual(goal, robot.Position, "The robots stay after the goal is reached");
        Assert.AreEqual(goal, robot.StartPosition);
        Assert.IsFalse(robot.HasTurned, "A turn only counts in the same round");
    }

    [TestMethod]
    public async Task SkippingARoundMovesTheRobotsBack()
    {
        var start = vm.Board.Robots.ConvertAll(r => r.Position);
        vm.StartRoundCommand.Execute(null);
        foreach (var robot in vm.Board.Robots)
        {
            vm.SelectRobot(robot.Color);
            foreach (var direction in Enum.GetValues<Direction>()) if (vm.IsPlaying) await Move(robot, direction);
            if (robot.HasTurned) break;
        }
        Assert.IsTrue(vm.Board.Robots.Exists(r => r.HasTurned));

        vm.SkipRound();
        CollectionAssert.AreEqual(start, vm.Board.Robots.ConvertAll(r => r.Position));
        Assert.IsFalse(vm.Board.Robots.Exists(r => r.HasTurned));

        vm.NewRound();
        CollectionAssert.AreEqual(start, vm.Board.Robots.ConvertAll(r => r.Position));
    }

    [TestMethod]
    public async Task ClickingARobotAndAnArrowCanReachTheGoal()
    {
        var goal = vm.CurrentGoal;
        var robot = PlaceGoalRobot(below: 1);
        var turn = goal.Position.Next(Direction.Down);
        vm.Board.Walls.UnionWith([Wall.At(turn, Direction.Right), Wall.At(goal.Position, Direction.Up)]);
        vm.StartRoundCommand.Execute(null);
        bool newRoundNotified = false;
        vm.NewRoundCommand.CanExecuteChanged += (s, e) => newRoundNotified = true;

        vm.SelectRobot(PieceColor.None); // Shows the changed board.
        foreach (var next in (Position[])[turn, goal.Position])
        {
            int moves = vm.Moves;
            Field(robot.Position).Select();
            Field(next).Move();
            Field(next).Move(); // A double click is only one move.
            for (int i = 0; i < 50 && vm.Moves == moves; i++) await Task.Delay(100);
        }

        Assert.AreEqual(goal.Position, robot.Position);
        Assert.AreEqual(2, vm.Moves);
        Assert.AreEqual(GameState.RoundDone, vm.State);
        Assert.IsTrue(newRoundNotified);
        Assert.IsTrue(vm.NewRoundCommand.CanExecute(null));
        Assert.IsFalse(vm.SkipRoundCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task RobotsCannotMoveOutsideOfARound()
    {
        var robot = PlaceRobots(2, 13);

        await Move(robot, Direction.Right);
        Assert.AreEqual(new Position(2, 13), robot.Position);

        vm.StartRoundCommand.Execute(null);
        vm.SelectRobot(robot.Color);
        vm.SkipRound();
        Assert.IsNull(vm.SelectedRobot);
        await Move(robot, Direction.Right);
        Assert.AreEqual(robot.StartPosition, robot.Position);
    }

    [TestMethod]
    public async Task RobotsCanBeSelectedByColorAndMoved()
    {
        PlaceRobots(2, 13);
        vm.SelectRobot(PieceColor.Blue);
        Assert.IsNull(vm.SelectedRobot, "The round has not started");
        vm.StartRoundCommand.Execute(null);

        foreach (var robot in vm.Board.Robots)
        {
            vm.SelectRobot(robot.Color);
            Assert.AreSame(robot, vm.SelectedRobot);
        }
        await vm.MoveRobot(Direction.Down);

        Assert.AreEqual(15, vm.Board.Robots[4].Position.Y);
        Assert.AreEqual(1, vm.Moves);
    }

    [TestMethod]
    [DataRow(Direction.Left)]
    [DataRow(Direction.Down)]
    public async Task MovingABlockedRobotDoesNotCount(Direction direction)
    {
        var robot = PlaceRobots(3, 13);
        vm.Board.Walls.Add(new Wall(new(2, 13), false));
        vm.Board.Walls.Add(new Wall(new(3, 13), true));
        vm.StartRoundCommand.Execute(null);
        await vm.MoveRobot(direction);
        vm.SelectRobot(robot.Color);

        await vm.MoveRobot(direction);

        Assert.AreEqual(new Position(3, 13), robot.Position);
        Assert.AreEqual(0, vm.Moves);
        Assert.AreSame(robot, vm.SelectedRobot);
    }

    [TestMethod]
    public async Task SecondClickOnAnArrowIsIgnored()
    {
        var robot = PlaceRobots(12, 13);
        vm.StartRoundCommand.Execute(null);

        var move = Move(robot, Direction.Right);
        await vm.MoveRobot(Direction.Right);
        vm.SelectRobot(vm.Board.Robots[1].Color);
        Assert.IsNull(vm.SelectedRobot);
        await move;

        Assert.AreEqual(1, vm.Moves);
    }

    [TestMethod]
    public async Task EndingTheRoundStopsASlidingRobot()
    {
        var robot = PlaceRobots(0, 13);
        vm.StartRoundCommand.Execute(null);

        var move = Move(robot, Direction.Right);
        vm.SkipRound();
        vm.ResetRound();
        // The robot must not continue in the next round either.
        vm.StartRoundCommand.Execute(null);
        await move;
        await Task.Delay(300);

        Assert.AreEqual(robot.StartPosition, robot.Position);
        Assert.AreEqual(0, vm.Moves);
    }

    [TestMethod]
    public async Task ResetRoundMovesTheRobotsBack()
    {
        // Let two robots swap places, as a field then has to change from one of them to the other.
        var (first, second) = (vm.Board.Robots[0], vm.Board.Robots[1]);
        (first.Position, second.Position) = (second.Position, first.Position);
        vm.StartRoundCommand.Execute(null);
        vm.SelectRobot(PieceColor.Green);
        await vm.MoveRobot(vm.Fields.First(f => f.HasArrow).Arrow!.Value);
        vm.SkipRound();

        vm.ResetRound();

        Assert.IsTrue(vm.Board.Robots.All(r => r.Position == r.StartPosition));
        Assert.AreEqual(first.Color, Field(first.Position).RobotColor);
        Assert.AreEqual(second.Color, Field(second.Position).RobotColor);
        Assert.AreEqual(0, vm.Moves);
        Assert.AreEqual("0:00", vm.Time);
        Assert.AreEqual(GameState.RoundReady, vm.State);
    }

    [TestMethod]
    public void AGameHasOneRoundForEachGoal()
    {
        var board = vm.Board;
        var played = new HashSet<Goal>();

        for (int round = 1; round <= 17; round++)
        {
            Assert.AreEqual($"Ready ({round}/17)", vm.Status);
            Assert.IsTrue(played.Add(vm.CurrentGoal));
            Assert.IsTrue(vm.StartRoundCommand.CanExecute(null));
            vm.StartRoundCommand.Execute(null);
            vm.SkipRoundCommand.Execute(null);
            Assert.AreEqual(round < 17, vm.NewRoundCommand.CanExecute(null));
            if (round < 17) vm.NewRoundCommand.Execute(null);
        }
        Assert.AreEqual(GameState.GameDone, vm.State);
        Assert.AreSame(board, vm.Board);
        Assert.IsTrue(vm.ResetRoundCommand.CanExecute(null));

        vm.NewGameCommand.Execute(null);
        Assert.AreEqual("Ready (1/17)", vm.Status);
        Assert.AreNotSame(board, vm.Board);
    }

    [TestMethod]
    public async Task TheTimeRunsDuringARound()
    {
        List<string> times = [];
        vm.PropertyChanged += (s, e) => { if (e.PropertyName == nameof(GameVM.Time)) times.Add(vm.Time); };
        vm.StartRoundCommand.Execute(null);
        await Task.Delay(1500);
        vm.SkipRound();
        Assert.Contains("0:01", times);

        times.Clear();
        await Task.Delay(1500);
        Assert.IsEmpty(times);
    }

    [TestMethod]
    public async Task TheViewIsNotifiedOfEveryChange()
    {
        // Copies the properties only when notified, like the view does, and compares them with the actual values.
        Dictionary<(object, string), object?> view = [];
        foreach (var source in (ObservableObject[])[vm, .. vm.Fields])
        {
            Copy(source, "");
            source.PropertyChanged += (s, e) => Copy(source, e.PropertyName!);
        }
        void Copy(object source, string name)
        {
            foreach (var property in source.GetType().GetProperties().Where(p => name == "" || p.Name == name)) view[(source, property.Name)] = property.GetValue(source);
        }
        void AssertViewIsUpToDate(string after)
        {
            // These are not shown.
            string[] ignored = [nameof(vm.Board), nameof(vm.SelectedRobot), nameof(vm.IsReady), nameof(vm.IsPlaying), nameof(vm.IsRoundDone), nameof(vm.IsDone), nameof(vm.Time)];
            foreach (var ((source, name), value) in view)
                if (!ignored.Contains(name)) Assert.AreEqual(source.GetType().GetProperty(name)!.GetValue(source), value, $"{name} after {after}");

            foreach (var field in vm.Fields)
            {
                Assert.AreEqual(vm.Board.Robots.SingleOrDefault(r => r.Position == field.Position)?.Color ?? PieceColor.None, field.RobotColor, $"Robot after {after}");
                Assert.AreEqual(vm.Board.Robots.SingleOrDefault(r => r.StartPosition == field.Position)?.Color ?? PieceColor.None, field.StartColor, $"Start after {after}");
                Assert.AreEqual(vm.Board.Goals.SingleOrDefault(g => g.Position == field.Position)?.Color ?? PieceColor.None, field.GoalColor, $"Goal after {after}");
                Assert.AreEqual(vm.Board.Walls.Contains(new(field.Position, true)), field.HasBottomWall, $"Wall after {after}");
                Assert.AreEqual(vm.Board.Walls.Contains(new(field.Position, false)), field.HasRightWall, $"Wall after {after}");
                var arrow = Enum.GetValues<Direction>().Cast<Direction?>().SingleOrDefault(d => vm.SelectedRobot?.Position.Next(d!.Value) == field.Position && vm.Board.CanMove(vm.SelectedRobot.Position, d.Value));
                Assert.AreEqual(arrow, field.Arrow, $"Arrow after {after}");
            }
        }

        vm.StartRoundCommand.Execute(null);
        AssertViewIsUpToDate("starting");
        foreach (var robot in vm.Board.Robots)
        {
            vm.SelectRobot(robot.Color);
            AssertViewIsUpToDate("selecting");
            if (vm.Fields.FirstOrDefault(f => f.HasArrow) is not { } field) continue;
            var move = vm.MoveRobot(field.Arrow!.Value);
            AssertViewIsUpToDate("starting to move");
            await move;
            AssertViewIsUpToDate("moving");
            if (!vm.IsPlaying) break;
        }
        vm.SkipRound();
        AssertViewIsUpToDate("ending");
        vm.ResetRound();
        AssertViewIsUpToDate("resetting");
        vm.StartRoundCommand.Execute(null);
        vm.SelectRobot(PieceColor.Purple);
        vm.SkipRound();
        AssertViewIsUpToDate("skipping");
        vm.NewRound();
        AssertViewIsUpToDate("a new round");
        vm.NewGame();
        AssertViewIsUpToDate("a new game");
        vm.NewGame();
        AssertViewIsUpToDate("another new game");
    }
}

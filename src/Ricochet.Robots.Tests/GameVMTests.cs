namespace Ricochet.Robots.Tests;

[TestClass]
public class GameVMTests
{
    private readonly GameVM vm = new();

    private FieldVM Field(Position position) => vm.Fields.Single(f => f.Position == position);
    private ArrowVM Arrow(Position position) => vm.Arrows.Single(a => a.Position == position);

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

        Assert.AreEqual("Row 15, column 3, Purple robot, Red star target, Wall Up", Field(new(2, 14)).Description);
        Assert.AreEqual("Row 15, column 4, Rainbow target", Field(new(3, 14)).Description);
        Assert.AreEqual("Move Right", Arrow(new(3, 14)).Name);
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

        Assert.HasCount(1, vm.Arrows);
        Assert.AreEqual(Direction.Right, Arrow(new(1, 15)).Direction);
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
        Assert.Contains("straight line", vm.Hint);

        await Move(robot, Direction.Down);
        Assert.AreEqual(below, robot.Position);
        Assert.AreEqual(GameState.RoundInProgress, vm.State);
        await Move(robot, Direction.Up);
        Assert.AreEqual(goal, robot.Position);
        Assert.AreEqual(GameState.RoundDone, vm.State);
        Assert.AreEqual(5, vm.Moves);

        vm.NextRoundCommand.Execute(null);
        Assert.AreEqual(goal, robot.Position, "The robots stay after the goal is reached");
        Assert.AreEqual(goal, robot.StartPosition);
        Assert.IsFalse(robot.HasTurned, "A turn only counts in the same round");
    }

    /// <summary>Moves the robots around in the current round.</summary>
    private async Task MoveAround()
    {
        foreach (var robot in vm.Board.Robots)
        {
            foreach (var direction in Enum.GetValues<Direction>()) if (vm.IsPlaying) await Move(robot, direction);
            if (robot.HasTurned) return;
        }
        Assert.Fail("No robot could turn");
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task SkippingOrRestartingARoundMovesTheRobotsBack(bool skip)
    {
        var start = vm.Board.Robots.ConvertAll(r => r.Position);
        vm.StartRoundCommand.Execute(null);
        var goal = vm.CurrentGoal;
        await MoveAround();

        (skip && vm.IsPlaying ? vm.SkipRoundCommand : vm.RestartRoundCommand).Execute(null);

        CollectionAssert.AreEqual(start, vm.Board.Robots.ConvertAll(r => r.Position));
        Assert.IsFalse(vm.Board.Robots.Exists(r => r.HasTurned));
        Assert.AreEqual(0, vm.Moves);
        Assert.AreEqual("0:00", vm.Time);
        Assert.AreEqual(GameState.RoundInProgress, vm.State);
        if (!skip) Assert.AreSame(goal, vm.CurrentGoal);
    }

    [TestMethod]
    public async Task UndoTakesBackOneMoveAtATime()
    {
        var robot = PlaceRobots(3, 3);
        robot.StartHere();
        var other = vm.Board.Robots[1];
        other.StartHere();
        vm.StartRoundCommand.Execute(null);
        Assert.IsFalse(vm.UndoCommand.CanExecute(null));

        await Move(robot, Direction.Right);
        await Move(other, Direction.Down);
        await Move(robot, Direction.Down);
        Assert.IsTrue(robot.HasTurned);

        vm.UndoCommand.Execute(null);
        Assert.AreEqual(new Position(15, 3), robot.Position);
        Assert.IsFalse(robot.HasTurned, "The turn is taken back too");
        Assert.AreSame(robot, vm.SelectedRobot);
        Assert.AreEqual(new Position(6, 15), other.Position);
        Assert.AreEqual(2, vm.Moves);

        vm.UndoCommand.Execute(null);
        vm.UndoCommand.Execute(null);
        Assert.AreEqual(new Position(3, 3), robot.Position);
        Assert.AreEqual(new Position(6, 0), other.Position);
        Assert.AreEqual(0, vm.Moves);
        Assert.IsFalse(vm.UndoCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task TheBestResultOfEachGoalCounts()
    {
        var goal = vm.CurrentGoal;
        var robot = PlaceGoalRobot(below: 1);
        var turn = goal.Position.Next(Direction.Down);
        vm.Board.Walls.UnionWith([Wall.At(turn, Direction.Right), Wall.At(turn, Direction.Down), Wall.At(goal.Position, Direction.Up)]);
        vm.Board.Robots.ForEach(r => r.StartHere());
        vm.StartRoundCommand.Execute(null);
        Assert.AreEqual("None yet", vm.Score);
        var tile = vm.Goals.Single(g => g.Goal == goal);
        Assert.IsFalse(tile.IsSolved);

        await Play(Direction.Right, Direction.Up, Direction.Down, Direction.Up);
        Assert.AreEqual("1 reached in 2 moves", vm.Score);

        // Two more moves with another robot first.
        vm.RestartRoundCommand.Execute(null);
        var other = vm.Board.Robots.First(r => r != robot && vm.Board.CanMove(r.Position, Direction.Down));
        await Move(other, Direction.Down);
        await Move(other, Direction.Up);
        await Play(Direction.Right, Direction.Up);
        Assert.AreEqual(4, vm.Moves);
        Assert.AreEqual("1 reached in 2 moves", vm.Score);
        Assert.AreEqual("Your best is 2 moves.", vm.Hint);
        Assert.IsTrue(tile.IsSolved);
        Assert.AreEqual("2", tile.Moves);
        Assert.IsTrue(vm.Robots.Single(r => r.Color == robot.Color).HasWon);
        Assert.IsTrue(vm.HasProgress);

        vm.NewGame();
        Assert.AreEqual("None yet", vm.Score);
        Assert.IsFalse(vm.HasProgress);
        Assert.IsFalse(vm.Goals.Any(g => g.IsSolved));

        async Task Play(params Direction[] directions)
        {
            vm.SelectRobot(robot.Color);
            foreach (var direction in directions) if (vm.IsPlaying) await vm.MoveRobot(direction); // It stays selected.
            Assert.AreEqual(GameState.RoundDone, vm.State);
        }
    }

    [TestMethod]
    public async Task ClickingARobotAndAnArrowCanReachTheGoal()
    {
        var goal = vm.CurrentGoal;
        var robot = PlaceGoalRobot(below: 1);
        var turn = goal.Position.Next(Direction.Down);
        vm.Board.Walls.UnionWith([Wall.At(turn, Direction.Right), Wall.At(goal.Position, Direction.Up)]);
        vm.StartRoundCommand.Execute(null);
        bool nextRoundNotified = false;
        vm.NextRoundCommand.CanExecuteChanged += (s, e) => nextRoundNotified = true;

        foreach (var next in (Position[])[turn, goal.Position])
        {
            int moves = vm.Moves;
            vm.Robots.Single(r => r.Position == robot.Position).Select();
            var arrow = Arrow(next);
            arrow.Move();
            arrow.Move(); // A double click is only one move.
            Assert.AreEqual(moves + 1, vm.Moves);
            await Task.Delay(GameVM.SlideTime * 2);
        }

        Assert.AreEqual(goal.Position, robot.Position);
        Assert.AreEqual(2, vm.Moves);
        Assert.AreEqual(GameState.RoundDone, vm.State);
        Assert.IsTrue(nextRoundNotified);
        Assert.IsTrue(vm.NextRoundCommand.CanExecute(null));
        Assert.AreSame(vm.NextRoundCommand, vm.MainCommand);
        Assert.IsFalse(vm.SkipRoundCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task RobotsCannotMoveOutsideOfARound()
    {
        var robot = PlaceRobots(2, 13);

        await Move(robot, Direction.Right);
        Assert.AreEqual(new Position(2, 13), robot.Position);

        while (vm.State != GameState.GameDone) (vm.IsReady ? vm.StartRoundCommand : vm.SkipRoundCommand).Execute(null);
        vm.SelectRobot(robot.Color);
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
        Assert.AreSame(robot, vm.SelectedRobot);
        Assert.IsEmpty(vm.Arrows);
        await move;

        Assert.AreEqual(1, vm.Moves);
    }

    [TestMethod]
    public async Task RestartingTheRoundStopsASlidingRobot()
    {
        var robot = PlaceRobots(0, 13);
        vm.StartRoundCommand.Execute(null);

        var move = Move(robot, Direction.Right);
        vm.RestartRoundCommand.Execute(null); // The robot must not continue in the next round.
        await move;

        Assert.AreEqual(robot.StartPosition, robot.Position);
        Assert.AreEqual(0, vm.Moves);
    }

    [TestMethod]
    public void AGameHasOneRoundForEachGoal()
    {
        var board = vm.Board;
        var played = new HashSet<Goal>();

        for (int round = 1; round <= 17; round++)
        {
            Assert.AreEqual($"Round {round} of 17", vm.Round);
            Assert.IsTrue(played.Add(vm.CurrentGoal));
            Assert.AreEqual(round == 1, vm.IsReady);
            if (vm.IsReady) vm.StartRoundCommand.Execute(null);
            vm.SkipRoundCommand.Execute(null);
        }
        Assert.AreEqual(GameState.GameDone, vm.State);
        Assert.AreSame(board, vm.Board);
        Assert.IsTrue(vm.RestartRoundCommand.CanExecute(null));

        vm.MainCommand.Execute(null);
        Assert.AreEqual("Round 1 of 17", vm.Round);
        Assert.IsTrue(vm.IsReady);
        Assert.AreNotSame(board, vm.Board);
    }

    [TestMethod]
    public async Task TheTimeRunsDuringARound()
    {
        List<string> times = [];
        vm.PropertyChanged += (s, e) => { if (e.PropertyName == nameof(GameVM.Time)) times.Add(vm.Time); };
        vm.StartRoundCommand.Execute(null);
        await Task.Delay(1500);
        vm.NewGame();
        Assert.Contains("0:01", times);

        times.Clear();
        await Task.Delay(1500);
        Assert.IsEmpty(times);
    }

    [TestMethod]
    public async Task TheViewIsNotifiedOfEveryChange()
    {
        // Copies the properties only when notified, like the view does, and compares them with the actual values.
        Dictionary<ObservableObject, Dictionary<string, object?>> view = [];
        void Watch(IEnumerable<ObservableObject> sources)
        {
            foreach (var source in sources.Where(s => view.TryAdd(s, [])))
            {
                Copy(source, "");
                source.PropertyChanged += (s, e) => Copy(source, e.PropertyName!);
            }
        }
        void Copy(ObservableObject source, string name)
        {
            foreach (var property in source.GetType().GetProperties().Where(p => name == "" || p.Name == name)) view[source][property.Name] = property.GetValue(source);
        }
        void AssertViewIsUpToDate(string after)
        {
            Watch(vm.Goals);
            foreach (var source in (ObservableObject[])[vm, .. vm.Fields, .. vm.Robots, .. vm.Goals])
                foreach (var (name, value) in view[source])
                    if (name != nameof(vm.Time)) Assert.AreEqual(source.GetType().GetProperty(name)!.GetValue(source), value, $"{name} after {after}");

            foreach (var robot in vm.Robots)
            {
                var actual = vm.Board.Robots.Single(r => r.Color == robot.Color);
                Assert.AreEqual((actual.Position, actual.StartPosition, actual == vm.SelectedRobot), (robot.Position, robot.StartPosition, robot.IsSelected), $"Robot after {after}");
                Assert.Contains($"{robot.Color} robot", Field(robot.Position).Description, $"Field after {after}");
            }
            CollectionAssert.AreEqual(vm.Board.Goals, vm.Goals.Select(g => g.Goal).ToList(), $"Goals after {after}");
            Assert.IsTrue(vm.Board.Walls.SetEquals(vm.Walls), $"Walls after {after}");
        }

        Watch([vm, .. vm.Fields, .. vm.Robots]);
        AssertViewIsUpToDate("opening");
        vm.StartRoundCommand.Execute(null);
        AssertViewIsUpToDate("starting");
        foreach (var robot in vm.Board.Robots)
        {
            vm.SelectRobot(robot.Color);
            AssertViewIsUpToDate("selecting");
            if (vm.Arrows is not [var arrow, ..]) continue;
            var move = vm.MoveRobot(arrow.Direction);
            AssertViewIsUpToDate("starting to move");
            await move;
            AssertViewIsUpToDate("moving");
        }
        vm.UndoCommand.Execute(null);
        AssertViewIsUpToDate("undoing");
        vm.RestartRoundCommand.Execute(null);
        AssertViewIsUpToDate("restarting");
        vm.SelectRobot(PieceColor.Purple);
        vm.SkipRoundCommand.Execute(null);
        AssertViewIsUpToDate("skipping");
        vm.NewGame();
        AssertViewIsUpToDate("a new game");
        vm.NewGame();
        AssertViewIsUpToDate("another new game");
    }
}

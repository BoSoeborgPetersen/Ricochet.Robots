namespace Ricochet.Robots.Tests;

[TestClass]
public class GameBoardTests
{
    // The boards are random, so check many of them.
    private static readonly List<GameBoard> boards = Enumerable.Range(0, 2000).Select(_ => new GameBoard()).ToList();

    [TestMethod]
    public void RobotsStartOnFreeFields()
    {
        foreach (var board in boards)
        {
            var positions = board.Robots.Select(r => r.Position).ToList();
            Assert.HasCount(5, positions.Distinct());
            Assert.IsTrue(positions.All(p => p.X is >= 0 and < GameBoard.Size && p.Y is >= 0 and < GameBoard.Size));
            Assert.IsFalse(positions.Contains(board.CurrentGoal.Position));
            Assert.IsFalse(positions.Intersect(board.CenterFields.Select(f => f.Position)).Any());
        }
    }

    [TestMethod]
    public void RobotsUseTheWholeBoard()
    {
        Assert.IsTrue(boards.Any(b => b.Robots.Any(r => r.X == GameBoard.Size - 1)));
        Assert.IsTrue(boards.Any(b => b.Robots.Any(r => r.Y == GameBoard.Size - 1)));
    }

    [TestMethod]
    public void GoalsAreDifferentAndDoNotTouch()
    {
        foreach (var goals in boards.Select(b => b.Goals))
        {
            Assert.HasCount(17, goals.Select(g => g.SymbolNumber).Distinct());
            Assert.IsTrue(goals.All(g => g.X is >= 1 and <= 14 && g.Y is >= 1 and <= 14));
            Assert.IsFalse(goals.Any(g => goals.Any(o => o != g && Math.Abs(o.X - g.X) <= 1 && Math.Abs(o.Y - g.Y) <= 1)));
        }
    }

    [TestMethod]
    public void EveryGoalCanBeTheFirst() => Assert.HasCount(17, boards.Select(b => b.CurrentGoal.SymbolNumber).Distinct());

    [TestMethod]
    public void CenterIsWalledIn()
    {
        Wall[] expected =
        [
            new(7, 6, true), new(8, 6, true), new(7, 8, true), new(8, 8, true),
            new(6, 7, false), new(6, 8, false), new(8, 7, false), new(8, 8, false)
        ];
        foreach (var board in boards) Assert.IsEmpty(expected.Except(board.Walls));
    }

    [TestMethod]
    public void OnlyTheAnyRobotGoalAcceptsAllColors()
    {
        var robots = Enumerable.Range(0, 5).Select(i => new Robot(i) { X = 3, Y = 3 }).ToList();

        Assert.IsTrue(robots.All(new Goal(3, 3, Goal.AnyRobotSymbolNumber).IsReachedBy));
        for (int number = 0; number < Goal.AnyRobotSymbolNumber; number++)
            Assert.AreEqual(1, robots.Count(new Goal(3, 3, number).IsReachedBy));
        Assert.IsFalse(robots.Any(new Goal(3, 4, Goal.AnyRobotSymbolNumber).IsReachedBy));
    }
}

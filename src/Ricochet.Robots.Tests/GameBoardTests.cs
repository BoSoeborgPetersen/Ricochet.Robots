namespace Ricochet.Robots.Tests;

[TestClass]
public class GameBoardTests
{
    // The boards are random, so check many of them.
    private static readonly GameBoard[] boards = [.. Enumerable.Range(0, 2000).Select(_ => new GameBoard())];
    private static readonly Position[] center = [new(7, 7), new(8, 7), new(7, 8), new(8, 8)];

    [TestMethod]
    public void RobotsStartOnFreeFields()
    {
        foreach (var board in boards)
        {
            var positions = board.Robots.Select(r => r.Position).ToList();
            Assert.HasCount(5, positions.Distinct());
            Assert.IsEmpty(positions.Except(GameBoard.Positions));
            Assert.IsEmpty(positions.Intersect([.. center, board.CurrentGoal.Position]));
            Assert.IsTrue(board.Robots.All(r => r.StartPosition == r.Position));
        }
    }

    [TestMethod]
    public void RobotsUseTheWholeBoard() =>
        Assert.HasCount(16 * 16 - 4, boards.SelectMany(b => b.Robots.Select(r => r.Position)).Distinct());

    [TestMethod]
    public void GoalsAreDifferentAndDoNotTouch()
    {
        foreach (var goals in boards.Select(b => b.Goals))
        {
            Assert.HasCount(17, goals.Select(g => (g.Color, g.Symbol)).Distinct());
            Assert.IsTrue(goals.All(g => g.Position is { X: >= 1 and <= 14, Y: >= 1 and <= 14 }));
            Assert.IsFalse(goals.Any(g => center.Any(g.Position.Touches)));
            Assert.IsFalse(goals.Any(g => goals.Any(o => o != g && o.Position.Touches(g.Position))));
        }
    }

    [TestMethod]
    public void EveryGoalCanBeTheFirst() => Assert.HasCount(17, boards.Select(b => (b.CurrentGoal.Color, b.CurrentGoal.Symbol)).Distinct());

    [TestMethod]
    public void EveryBoardHasTheRightWalls()
    {
        Wall[] centerWalls =
        [
            new(new(7, 6), true), new(new(8, 6), true), new(new(7, 8), true), new(new(8, 8), true),
            new(new(6, 7), false), new(new(6, 8), false), new(new(8, 7), false), new(new(8, 8), false)
        ];
        foreach (var board in boards)
        {
            Assert.IsEmpty(centerWalls.Except(board.Walls));
            // Two on each edge, eight around the center, and two at each goal.
            Assert.HasCount(4 * 2 + 8 + 17 * 2, board.Walls);

            foreach (var goal in board.Goals)
            {
                var sides = Enum.GetValues<Direction>().Where(d => board.Walls.Contains(Wall.At(goal.Position, d))).ToList();
                Assert.HasCount(2, sides);
                Assert.AreNotEqual(2, sides[1] - sides[0], "The walls are on opposite sides");
            }
        }
    }

    [TestMethod]
    public void OnlyTheRainbowGoalAcceptsAllColors()
    {
        foreach (var goal in boards[0].Goals)
        {
            var robots = boards[0].Robots.Select(r => new Robot(r.Color, goal.Position)).ToList();
            Assert.AreEqual(goal.Symbol == GoalSymbol.Rainbow ? 5 : 1, robots.Count(goal.IsReachedBy));

            robots.ForEach(r => r.Position = r.Position.Next(Direction.Up));
            Assert.IsFalse(robots.Any(goal.IsReachedBy));
        }
    }

    [TestMethod]
    public void TheNextGoalIsNotReachedAlready()
    {
        foreach (var board in boards.Take(200))
        {
            while (!board.IsLastRound)
            {
                // Put each robot on a goal of its color, if there are any.
                foreach (var robot in board.Robots) robot.Position = board.Goals.Find(g => g.Color == robot.Color)!.Position;
                board.NextRound();
                Assert.IsTrue(board.IsLastRound || board.RoundNumber > 12 || !board.Robots.Any(board.CurrentGoal.IsReachedBy));
            }
        }
    }
}

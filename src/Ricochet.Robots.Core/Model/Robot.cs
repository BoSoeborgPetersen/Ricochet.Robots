namespace Ricochet.Robots.Model;

public class Robot(PieceColor color, Position position)
{
    public PieceColor Color => color;
    private bool hasMovedSideways, hasMovedUpOrDown;

    public Position Position { get; set; } = position;
    public Position StartPosition { get; private set; } = position;

    /// <summary>Whether the robot has made a turn in this round. Going back the same way is not a turn.</summary>
    public bool HasTurned => hasMovedSideways && hasMovedUpOrDown;

    public bool HasMoved => hasMovedSideways || hasMovedUpOrDown;

    public void Move(Direction direction)
    {
        Position = Position.Next(direction);
        if (direction is Direction.Left or Direction.Right) hasMovedSideways = true;
        else hasMovedUpOrDown = true;
    }

    /// <summary>Starts a round from the current position.</summary>
    public void StartHere()
    {
        StartPosition = Position;
        Reset();
    }

    /// <summary>Goes back to the start of the round.</summary>
    public void Reset()
    {
        Position = StartPosition;
        hasMovedSideways = hasMovedUpOrDown = false;
    }
}

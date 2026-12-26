namespace Ricochet.Robots.ViewModel;

/// <summary>An arrow next to the selected robot, which moves it in that direction.</summary>
public class ArrowVM(GameVM game, Position position, Direction direction)
{
    public Position Position => position;
    public Direction Direction => direction;
    public string Name => $"Move {direction}";

    public async void Move() => await game.MoveRobot(direction);
}

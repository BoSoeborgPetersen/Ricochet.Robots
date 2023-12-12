namespace Ricochet.Robots.Config;

public class AppConfig
{
    public List<Color> RobotColors { get; } = [Colors.Purple, Colors.Blue, Colors.Green, Colors.Yellow, Colors.Red];
    public List<Color> GoalColors { get; } = [Colors.Blue, Colors.Green, Colors.Yellow, Colors.Red, Colors.Purple];
}

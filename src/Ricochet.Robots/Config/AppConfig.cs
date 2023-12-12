namespace Ricochet.Robots.Config;

public static class AppConfig
{
    public static List<Color> RobotColors { get; } = [Colors.Purple, Colors.Blue, Colors.Green, Colors.Yellow, Colors.Red];
    public static List<Color> GoalColors { get; } = [Colors.Blue, Colors.Green, Colors.Yellow, Colors.Red, Colors.Purple];
}

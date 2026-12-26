using Microsoft.UI.Xaml.Markup;
using Windows.Foundation;
using Windows.UI;

namespace Ricochet.Robots.View;

/// <summary>How the pieces of the game look, used by the bindings.</summary>
public static class Pieces
{
    /// <summary>The width of a field.</summary>
    private const int Field = 50;

    private static readonly Dictionary<PieceColor, (Color Light, Color Dark)> colors = new()
    {
        [PieceColor.Purple] = (Rgb(0xB57BF2), Rgb(0x7B35C9)),
        [PieceColor.Blue] = (Rgb(0x5AA2FF), Rgb(0x1C62DB)),
        [PieceColor.Green] = (Rgb(0x3CCB8C), Rgb(0x0E8757)),
        [PieceColor.Yellow] = (Rgb(0xFFD34D), Rgb(0xE79B00)),
        [PieceColor.Red] = (Rgb(0xFF7A70), Rgb(0xD0313B))
    };

    private static readonly Dictionary<GoalSymbol, string> shapes = new()
    {
        [GoalSymbol.Gear] = "F0 M9.9,4.3 L10.1,0.8 L13.9,0.8 L14.1,4.3 L15.9,5.0 L18.6,2.7 L21.3,5.4 L19.0,8.1 L19.7,9.9 L23.2,10.1 L23.2,13.9 L19.7,14.1 L19.0,15.9 L21.3,18.6 L18.6,21.3 L15.9,19.0 L14.1,19.7 L13.9,23.2 L10.1,23.2 L9.9,19.7 L8.1,19.0 L5.4,21.3 L2.7,18.6 L5.0,15.9 L4.3,14.1 L0.8,13.9 L0.8,10.1 L4.3,9.9 L5.0,8.1 L2.7,5.4 L5.4,2.7 L8.1,5.0 Z M15.8,12 A3.8,3.8 0 1 1 8.2,12 A3.8,3.8 0 1 1 15.8,12 Z",
        [GoalSymbol.Bolt] = "M14,0.8 L3.5,13.6 L10.6,13.6 L9.2,23.2 L20.5,9.6 L13,9.6 Z",
        [GoalSymbol.Battery] = "F0 M9,1 L15,1 L15,3.6 L17,3.6 A2,2 0 0 1 19,5.6 L19,21 A2,2 0 0 1 17,23 L7,23 A2,2 0 0 1 5,21 L5,5.6 A2,2 0 0 1 7,3.6 L9,3.6 Z M7.8,6.6 L7.8,11.4 L16.2,11.4 L16.2,6.6 Z",
        [GoalSymbol.Magnet] = "F0 M2.5,2 L9.2,2 L9.2,12.5 A2.8,2.8 0 0 0 14.8,12.5 L14.8,2 L21.5,2 L21.5,12.5 A9.5,9.5 0 0 1 2.5,12.5 Z M2.5,6.4 L2.5,8.4 L9.2,8.4 L9.2,6.4 Z M14.8,6.4 L14.8,8.4 L21.5,8.4 L21.5,6.4 Z"
    };

    /// <summary>Lighter at the top, which gives the robots and goals some depth.</summary>
    public static Brush Fill(PieceColor color) => new LinearGradientBrush
    {
        StartPoint = new Point(0.2, 0),
        EndPoint = new Point(0.8, 1),
        GradientStops = { new() { Color = colors[color].Light }, new() { Color = colors[color].Dark, Offset = 1 } }
    };

    /// <summary>A new shape every time, as it can only be used in one place. The goal for any robot has dots instead.</summary>
    public static Geometry? Shape(Goal goal) =>
        shapes.TryGetValue(goal.Symbol, out var shape) ? (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), shape) : null;

    public static Thickness At(Position position) => new(position.X * Field, position.Y * Field, 0, 0);
    public static Thickness AtWall(Wall wall) => wall.IsHorizontal
        ? new(wall.Position.X * Field - 4, (wall.Position.Y + 1) * Field - 4, 0, 0)
        : new((wall.Position.X + 1) * Field - 4, wall.Position.Y * Field - 4, 0, 0);
    public static Thickness Around(Goal goal) => new(goal.Position.X * Field - 4, goal.Position.Y * Field - 4, 0, 0);
    public static double Width(Wall wall) => wall.IsHorizontal ? Field + 8 : 8;
    public static double Height(Wall wall) => wall.IsHorizontal ? 8 : Field + 8;
    public static double Angle(Direction direction) => 90 * (int)direction;

    public static double Opacity(bool isBright) => isBright ? 1 : 0.3;

    private static Color Rgb(int rgb) => Color.FromArgb(255, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
}

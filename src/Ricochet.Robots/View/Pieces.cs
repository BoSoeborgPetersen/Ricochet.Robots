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
        [GoalSymbol.Saturn] = "M5.2,12.2 A7,7 0 0 1 18.3,8.4 A24,24 0 0 1 5.2,12.2 Z M19,11.2 A7,7 0 0 1 6.6,16.5 A26,26 0 0 0 19,11.2 Z M4.6,10.4 C1.2,12.9 0,15 0.9,16 C2.4,17.6 9,15.7 15.2,12.3 C21.4,8.9 24.6,5.3 23.4,3.9 C22.6,2.9 20.3,3.3 17,4.7 L18.2,5.7 C19.8,5.2 20.8,5.1 21.1,5.5 C21.6,6.3 18.6,8.9 14.2,11.3 C9.3,14 4.2,15.4 3.6,14.6 C3.3,14.2 3.7,13.3 4.7,12.2 Z",
        [GoalSymbol.Moon] = "M14.5,2.5 A10,10 0 1 0 21.5,16 A8.6,8.6 0 0 1 14.5,2.5 Z",
        [GoalSymbol.Star] = "M12,1.8 L15,8.6 L22.4,9.3 L16.8,14.2 L18.4,21.4 L12,17.6 L5.6,21.4 L7.2,14.2 L1.6,9.3 L9,8.6 Z",
        [GoalSymbol.Triangle] = "F0 M12,2.5 L22.5,20.7 L1.5,20.7 Z M12,10.5 L15.6,16.7 L8.4,16.7 Z",
        [GoalSymbol.Rainbow] = "M12,0.8 L14.8,9.2 L23.2,12 L14.8,14.8 L12,23.2 L9.2,14.8 L0.8,12 L9.2,9.2 Z"
    };

    /// <summary>Lighter at the top, which gives the robots and goals some depth.</summary>
    public static Brush Fill(PieceColor color) => Gradient(colors[color].Light, colors[color].Dark);

    public static Brush GoalFill(Goal goal) => goal.Symbol == GoalSymbol.Rainbow
        ? Gradient([.. from color in (PieceColor[])[PieceColor.Red, PieceColor.Yellow, PieceColor.Green, PieceColor.Blue, PieceColor.Purple] select colors[color].Light])
        : Fill(goal.Color);

    /// <summary>A new shape every time, as it can only be used in one place.</summary>
    public static Geometry Shape(Goal goal) => (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), shapes[goal.Symbol]);

    public static Thickness At(Position position) => new(position.X * Field, position.Y * Field, 0, 0);
    public static Thickness AtWall(Wall wall) => wall.IsHorizontal
        ? new(wall.Position.X * Field - 4, (wall.Position.Y + 1) * Field - 4, 0, 0)
        : new((wall.Position.X + 1) * Field - 4, wall.Position.Y * Field - 4, 0, 0);
    public static Thickness Around(Goal goal) => new(goal.Position.X * Field - 4, goal.Position.Y * Field - 4, 0, 0);
    public static double Width(Wall wall) => wall.IsHorizontal ? Field + 8 : 8;
    public static double Height(Wall wall) => wall.IsHorizontal ? 8 : Field + 8;
    public static double Angle(Direction direction) => 90 * (int)direction;

    public static double Opacity(bool isBright) => isBright ? 1 : 0.3;

    private static LinearGradientBrush Gradient(params Color[] colors)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(0.2, 0), EndPoint = new Point(0.8, 1) };
        for (int i = 0; i < colors.Length; i++) brush.GradientStops.Add(new() { Color = colors[i], Offset = i / (colors.Length - 1.0) });
        return brush;
    }

    private static Color Rgb(int rgb) => Color.FromArgb(255, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
}

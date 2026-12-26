using Microsoft.UI.Xaml.Media.Imaging;

namespace Ricochet.Robots.View;

/// <summary>How the pieces of the game look, used by the bindings.</summary>
public static class Pieces
{
    private static readonly SolidColorBrush black = new(Colors.Black);
    private static readonly Dictionary<PieceColor, SolidColorBrush> brushes = new()
    {
        [PieceColor.Purple] = new(Colors.Purple),
        [PieceColor.Blue] = new(Colors.Blue),
        [PieceColor.Green] = new(Colors.Green),
        [PieceColor.Yellow] = new(Colors.Yellow),
        [PieceColor.Red] = new(Colors.Red)
    };
    private static readonly Dictionary<GoalSymbol, BitmapImage> images =
        Enum.GetValues<GoalSymbol>().ToDictionary(s => s, s => new BitmapImage(new($"ms-appx:///Image/{s}.png")));

    public static Brush? Fill(PieceColor color) => brushes.GetValueOrDefault(color);
    public static Brush? Outline(PieceColor color) => color == PieceColor.None ? null : black;
    public static ImageSource Image(GoalSymbol symbol) => images[symbol];
    public static Visibility Visible(PieceColor color) => color == PieceColor.None ? Visibility.Collapsed : Visibility.Visible;
}

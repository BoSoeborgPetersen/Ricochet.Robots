namespace Ricochet.Robots.View;

/// <summary>The brushes for the colors of the game, used by the bindings.</summary>
public static class PieceBrushes
{
    private static readonly SolidColorBrush transparent = new(Colors.Transparent);
    private static readonly SolidColorBrush black = new(Colors.Black);
    private static readonly Dictionary<PieceColor, SolidColorBrush> brushes = new()
    {
        [PieceColor.None] = transparent,
        [PieceColor.Purple] = new(Colors.Purple),
        [PieceColor.Blue] = new(Colors.Blue),
        [PieceColor.Green] = new(Colors.Green),
        [PieceColor.Yellow] = new(Colors.Yellow),
        [PieceColor.Red] = new(Colors.Red)
    };

    public static Brush Fill(PieceColor color) => brushes[color];
    public static Brush Border(PieceColor color) => color == PieceColor.None ? transparent : black;
}

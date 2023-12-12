namespace Ricochet.Robots.Model;

public record Goal(int X, int Y, int SymbolNumber)
{
    private readonly AppConfig AppConfig = new();
    public Point Position => new(X, Y);

    public Color GoalColor => AppConfig.GoalColors[SymbolNumber == 16 ? 4 : SymbolNumber % 4];
    public int Symbol => SymbolNumber == 16 ? 4 : SymbolNumber / 4;
}

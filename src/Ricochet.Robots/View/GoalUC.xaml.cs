namespace Ricochet.Robots.View;

/// <summary>The tile of a goal, in any size.</summary>
public sealed partial class GoalUC : UserControl
{
    public static readonly DependencyProperty GoalProperty = DependencyProperty.Register(nameof(Goal), typeof(Goal), typeof(GoalUC),
        new PropertyMetadata(new Goal(default, PieceColor.Purple, GoalSymbol.Rainbow)));

    public Goal Goal
    {
        get => (Goal)GetValue(GoalProperty);
        set => SetValue(GoalProperty, value);
    }

    public GoalUC() => InitializeComponent();
}

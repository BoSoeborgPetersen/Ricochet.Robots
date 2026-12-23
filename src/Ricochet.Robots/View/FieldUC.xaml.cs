namespace Ricochet.Robots.View;

public sealed partial class FieldUC : UserControl
{
    public FieldVM VM { get; set; } = null!; // Set by the parent view.

    public FieldUC()
    {
        InitializeComponent();
    }
}

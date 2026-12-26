using System.ComponentModel;
using Windows.UI.ViewManagement;

namespace Ricochet.Robots.View;

/// <summary>A robot on the board, which slides to where it has to be.</summary>
public sealed partial class BoardRobotUC : UserControl
{
    private static readonly bool isAnimated = new UISettings().AnimationsEnabled;

    public RobotVM VM { get; set; } = null!; // Set by the board.

    public BoardRobotUC()
    {
        InitializeComponent();
        Loaded += (s, e) =>
        {
            MoveTo(VM.Position, TimeSpan.Zero);
            VM.PropertyChanged += OnChanged;
        };
        Unloaded += (s, e) => VM.PropertyChanged -= OnChanged;
    }

    private void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(VM.Position)) MoveTo(VM.Position, isAnimated ? GameVM.SlideTime : TimeSpan.Zero);
        if (e.PropertyName == nameof(VM.HasWon) && VM.HasWon && isAnimated) Jump.Begin();
    }

    private void MoveTo(Position position, TimeSpan time)
    {
        var place = Pieces.At(position);
        (SlideX.To, SlideY.To) = (place.Left, place.Top);
        SlideX.Duration = SlideY.Duration = time;
        Slide.Begin();
    }
}

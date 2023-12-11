namespace Ricochet.Robots.View;

public sealed partial class MainWindow : Window
{
    public MainViewModel VM { get; set; }

    public MainWindow()
    {
        InitializeComponent();
    }
}

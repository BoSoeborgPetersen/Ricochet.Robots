namespace Ricochet.Robots;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        m_window = new MainWindow();
        m_window.VM = new MainViewModel();
        m_window.Activate();
    }

    private MainWindow m_window;
}

namespace Ricochet.Robots.ViewModel;

public partial class MainViewModel : ObservableObject
{
    public GameBoard GameBoard { get; private set; }

    public MainViewModel()
    {
        GameBoard = new GameBoard(UpdateCommands);
    }

    public bool CanNewGame() => GameBoard.State == GameState.GameDone;

    [RelayCommand(CanExecute = nameof(CanNewGame))]
    public void NewGame()
    {
        GameBoard = new GameBoard(UpdateCommands);
        UpdateCommands();
    }

    public bool CanStartRound() => GameBoard.State == GameState.RoundReady;

    [RelayCommand(CanExecute = nameof(CanStartRound))]
    public void StartRound()
    {
        GameBoard.StartRound();
        UpdateCommands();
    }

    public bool CanSkipRound() => GameBoard.State == GameState.RoundInProgress;

    [RelayCommand(CanExecute = nameof(CanSkipRound))]
    public void SkipRound()
    {
        GameBoard.SkipRound();
        UpdateCommands();
    }

    public bool CanNewRound() => GameBoard.State == GameState.RoundDone;

    [RelayCommand(CanExecute = nameof(CanNewRound))]
    public void NewRound()
    {
        GameBoard.NewRound();
        UpdateCommands();
    }

    public bool CanResetRound() => GameBoard.State == GameState.RoundDone;

    [RelayCommand(CanExecute = nameof(CanResetRound))]
    public void ResetRound()
    {
        GameBoard.ResetRound();
        UpdateCommands();
    }

    private void UpdateCommands()
    {
        NewGameCommand.NotifyCanExecuteChanged();
        StartRoundCommand.NotifyCanExecuteChanged();
        SkipRoundCommand.NotifyCanExecuteChanged();
        NewRoundCommand.NotifyCanExecuteChanged();
        ResetRoundCommand.NotifyCanExecuteChanged();
    }
}

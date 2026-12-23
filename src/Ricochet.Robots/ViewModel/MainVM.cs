namespace Ricochet.Robots.ViewModel;

public partial class MainVM : ObservableObject
{
    public GameBoardVM GameBoard { get; } = new();

    public MainVM()
    {
        // The state also changes outside of the commands, when a robot reaches the goal.
        GameBoard.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(GameBoardVM.State)) UpdateCommands();
        };
    }

    [RelayCommand]
    public void NewGame() => GameBoard.NewGame();

    public bool CanStartRound() => GameBoard.State == GameState.RoundReady;

    [RelayCommand(CanExecute = nameof(CanStartRound))]
    public void StartRound() => GameBoard.StartRound();

    public bool CanSkipRound() => GameBoard.State == GameState.RoundInProgress;

    [RelayCommand(CanExecute = nameof(CanSkipRound))]
    public void SkipRound() => GameBoard.SkipRound();

    public bool CanNewRound() => GameBoard.State == GameState.RoundDone;

    [RelayCommand(CanExecute = nameof(CanNewRound))]
    public void NewRound() => GameBoard.NewRound();

    public bool CanResetRound() => GameBoard.State is GameState.RoundDone or GameState.GameDone;

    [RelayCommand(CanExecute = nameof(CanResetRound))]
    public void ResetRound() => GameBoard.ResetRound();

    private void UpdateCommands()
    {
        StartRoundCommand.NotifyCanExecuteChanged();
        SkipRoundCommand.NotifyCanExecuteChanged();
        NewRoundCommand.NotifyCanExecuteChanged();
        ResetRoundCommand.NotifyCanExecuteChanged();
    }
}

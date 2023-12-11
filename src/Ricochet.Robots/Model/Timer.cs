namespace Ricochet.Robots.Model;

public class Timer(GameBoard _gameBoard)
{
    public GameBoard GameBoard { get; } = _gameBoard;
    public bool IsTimerRunning { get; private set; }

    public async void StartTimer()
    {
        IsTimerRunning = true;

        while (IsTimerRunning)
        {
            GameBoard.NPC("TimerNowString");
            await Task.Delay(1000);
        }
    }

    public void StopTimer() => IsTimerRunning = false;
}

using DotAndGame.Core;

namespace DotAndGame.Server;

internal sealed class TurnTimer
{
    private int _remaining;
    private bool _separate;
    public int Duration { get; private set; } = 60;
    public int Seconds { get; private set; }
    public bool TurnExpired => Duration != 0 && !_separate && _remaining <= 0;

    public bool Configure(int seconds)
    {
        if (seconds is not (0 or 15 or 30 or 60 or 90))
        {
            return false;
        }

        Duration = seconds;
        return true;
    }

    public void Refresh(GameEngine game, bool newTurn)
    {
        if (game.Winner != null)
        {
            Seconds = 0;
            return;
        }

        if (newTurn)
        {
            _remaining = Duration;
        }

        var state = game.View(game.Actor);
        bool reaction = state.Phase == GamePhase.Ответ;
        bool choice = state.Phase is GamePhase.Выбор or GamePhase.Цель;
        _separate = state.Round == 0 || reaction || state.Actor != state.Turn || (Duration == 0 && choice);
        if (_separate)
        {
            Seconds = reaction ? 10 : 45;
        }
        else
        {
            Seconds = Duration > 0 ? Math.Max(1, _remaining) : 0;
        }
    }

    public bool Tick()
    {
        if (!_separate)
        {
            _remaining--;
        }

        Seconds--;
        return Seconds == 0;
    }
}

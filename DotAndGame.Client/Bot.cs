using DotAndGame.Core;
using DotAndGame.Protocol;

namespace DotAndGame.Client;

public sealed class Bot : IAsyncDisposable
{
    private readonly GameClient _client;
    private readonly int _delay;

    private readonly CancellationTokenSource _stop = new();
    private Task _worker = Task.CompletedTask;

    public Bot(GameClient client, int delay = 700)
    {
        _client = client;
        _delay = delay;
    }

    public async Task StartAsync()
    {
        await _client.ConnectAsync(_stop.Token);
        _worker = RunAsync();
    }

    private async Task RunAsync()
    {
        long sent = -1;
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_delay, _stop.Token);
                if (!_client.Online)
                {
                    await _client.ConnectAsync(_stop.Token);
                    continue;
                }

                if (_client.Snapshot is not { } state || state.Paused || state.Revision == sent)
                {
                    continue;
                }

                if (state.Game == null && !state.People[state.Me].Ready)
                {
                    await _client.SendAsync(MessageType.Ready, 1);
                }
                else if (state.Game is { Legal.Length: > 0 } game)
                {
                    await _client.MoveAsync(Choose(game, state.Me), state.Revision);
                }

                sent = state.Revision;
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested)
            {
                break;
            }
            catch (Exception e)
            {
                System.Diagnostics.Trace.WriteLine(e.Message);
            }
        }
    }

    public static Move Choose(GameState board, int me)
    {
        int Score(Move move)
        {
            var definition = move.Card >= 0 ? CardCatalog.Get(move.Card) : null;
            return move.Type switch
            {
                MoveType.PlayCard when definition!.IsUnicorn => 100,
                MoveType.PlayCard when definition!.Kind == CardType.Бонус => move.Target == me ? 75 : -10,
                MoveType.PlayCard when definition!.Kind == CardType.Штраф => move.Target == me ? -20 : 40 + board.Players[move.Target].Progress.Value,
                MoveType.PlayCard => 60,
                MoveType.CounterCard => board.Turn == me || board.Players[board.Turn].Progress.Value * 2 >= board.Players[board.Turn].Progress.Goal ? 90 : -5,
                MoveType.PassReaction => 1,
                MoveType.SelectTarget => board.Players[move.Target].Progress.Value,
                MoveType.SelectCard when board.Hand.Contains(move.Card) => definition!.IsUnicorn ? -3 : 1,
                MoveType.SelectCard when board.Players[me].Stable.Contains(move.Card) => definition!.Kind == CardType.Штраф ? 50 : -5,
                MoveType.SelectCard => definition!.IsUnicorn ? 20 : 5,
                MoveType.Accept => 5,
                _ => 0
            };
        }

        return board.Legal.MaxBy(Score)!;
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        await _worker;
        await _client.DisposeAsync();
        _stop.Dispose();
    }
}

using DotAndGame.Core;
using DotAndGame.Protocol;
using Terminal = System.Console;

namespace DotAndGame.Client.Console;

internal sealed class ConsoleTable
{
    private readonly GameClient _client;
    private readonly object _output = new();
    private GameStateMessage? _displayed;

    public ConsoleTable(GameClient client)
    {
        _client = client;
    }

    public async Task RunAsync(params Bot[] bots)
    {
        _client.Received += OnMessage;
        _client.Lost += reason => Terminal.WriteLine($"Отключено — {reason}. Для возврата введите retry");
        await _client.ConnectAsync();
        if (bots.Length > 0)
        {
            await _client.SendAsync(MessageType.Settings, 0);
            await _client.SendAsync(MessageType.Ready, 1);
            foreach (var bot in bots)
            {
                await bot.StartAsync();
            }
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            while (_client.Snapshot?.People.Count(person => person.Ready) != 4)
            {
                await Task.Delay(50, timeout.Token);
            }
            await _client.SendAsync(MessageType.StartGame);
        }
        Terminal.WriteLine("ready / wait / start / timer 0|15|30|60|90 / lobby / show / drop / retry / quit");
        Terminal.WriteLine("Для выбора действия введите его номер, при желании с ревизией, например 1@9");
        while (Terminal.ReadLine() is string line)
        {
            string command = line.Trim().ToLowerInvariant();
            if (command == "quit")
            {
                if (_client.Online && _client.Snapshot?.Me > 0)
                {
                    await _client.SendAsync(MessageType.LeaveLobby);
                }

                return;
            }

            try
            {
                await ExecuteAsync(command);
            }
            catch (Exception error)
            {
                Terminal.WriteLine(error.Message);
            }
        }
    }

    private async Task ExecuteAsync(string command)
    {
        switch (command)
        {
            case "ready":
                await _client.SendAsync(MessageType.Ready, 1);
                return;
            case "wait":
                await _client.SendAsync(MessageType.Ready, 0);
                return;
            case "start":
                await _client.SendAsync(MessageType.StartGame);
                return;
            case "lobby":
                await _client.SendAsync(MessageType.Lobby);
                return;
            case "drop":
                _client.Disconnect();
                return;
            case "retry":
                await _client.ConnectAsync();
                return;
            case "show":
                Show(_client.Snapshot!);
                return;
        }

        if (command.StartsWith("timer ") && int.TryParse(command[6..], out int seconds))
        {
            await _client.SendAsync(MessageType.Settings, seconds);
            return;
        }

        GameStateMessage? state;
        lock (_output)
        {
            state = _displayed;
        }

        var parts = command.Split('@', 2);
        if (state?.Game == null || state.Paused || !int.TryParse(parts[0], out int number) || number < 1 || number > state.Game.Legal.Length)
        {
            Terminal.WriteLine("Нет такого действия. Введите show для просмотра стола");
            return;
        }

        if (parts.Length == 2 && parts[1] != state.Revision.ToString())
        {
            Terminal.WriteLine("Список действий обновился. Проверьте номер");
            return;
        }

        await _client.MoveAsync(state.Game.Legal[number - 1], state.Revision);
    }

    private void OnMessage(NetworkMessage message)
    {
        if (GameClient.IsState(message.Type))
        {
            Show(_client.Snapshot!);
        }
        else if (message.Type == MessageType.Error)
        {
            Terminal.WriteLine(message.Read<ErrorMessage>().Text);
        }
    }

    private void Show(GameStateMessage state)
    {
        lock (_output)
        {
            _displayed = state;
            string CardName(int id) => $"{CardCatalog.Get(id).Name} #{id}";
            var board = state.Game;
            Terminal.WriteLine($"\n{CardCatalog.Label} · ревизия {state.Revision} · ваше место {state.Me + 1} · таймер {state.Timer} с");
            for (int i = 0; i < state.People.Length; i++)
            {
                var player = state.People[i];
                string status = player.Ready ? "готов" : "ожидает";
                if (!player.Online)
                {
                    status = "нет связи";
                }

                Terminal.WriteLine($"{i + 1}. {player.Name} ({status})");
                if (board != null)
                {
                    var place = board.Players[i];
                    Terminal.WriteLine($"  {place.Progress.Caption} · рука {place.Count} · стойло {string.Join(", ", place.Stable.Select(CardName))}");
                }
            }

            if (board == null)
            {
                return;
            }

            if (board.Winner is int winner)
            {
                Terminal.WriteLine(winner < 0 ? board.Hint : "Победил " + state.People[winner].Name);
                return;
            }

            if (state.Paused)
            {
                Terminal.WriteLine("Пауза до переподключения");
                return;
            }

            string phase = board.Round == 0 ? "Подготовка" : $"Ход {board.Round} · {board.Phase}";
            string time = state.Seconds == 0 ? "без таймера" : $"осталось {state.Seconds} с";
            Terminal.WriteLine($"{phase} · решает {state.People[board.Actor].Name} · {time}");
            Terminal.WriteLine($"Колода {board.Deck} · ясли {board.Nursery.Length} · сброс {board.Discard.Length}");
            foreach (int id in board.Stack)
            {
                Terminal.WriteLine($"В игре {CardName(id)} · {CardCatalog.Get(id).Text}");
            }
            foreach (int id in board.Hand)
            {
                var card = CardCatalog.Get(id);
                Terminal.WriteLine($"{CardName(id)} · {card.Kind} · {card.Text}");
            }

            if (board.Legal.Length == 0)
            {
                return;
            }

            Terminal.WriteLine(board.Hint);
            for (int i = 0; i < board.Legal.Length; i++)
            {
                var move = board.Legal[i];
                string card = move.Card >= 0 ? CardName(move.Card) : "";
                string target = move.Target >= 0 ? " → " + state.People[move.Target].Name : "";
                string choice = "";
                if (move.Type == MoveType.SelectCard)
                {
                    int owner = Array.FindIndex(board.Players, player => player.Stable.Contains(move.Card));
                    if (owner >= 0)
                    {
                        choice = " · " + state.People[owner].Name;
                    }
                    if (board.Round > 0)
                    {
                        choice += " · " + CardCatalog.Get(move.Card).Text;
                    }
                }
                Terminal.WriteLine($"{i + 1}@{state.Revision} {move.Type} {card}{target}{choice}");
            }
            Terminal.WriteLine("Введите номер действия. Команды show и quit показывают стол и завершают сеанс.");
        }
    }
}

using DotAndGame.Client;
using DotAndGame.Core;
using DotAndGame.Protocol;
using Microsoft.JSInterop;

namespace DotAndGame.App.Components.Layout;

public partial class GameShell
{
    // Локальная диагностика. Команды проходят через GameClient.
    private async Task WaitForAsync(Func<bool> ready, int seconds = 30)
    {
        var deadline = DateTime.UtcNow.AddSeconds(seconds);
        while (!ready())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException("Таймаут проверки интерфейса");
            }

            await Task.Delay(50);
        }
    }

    private async Task VerifyWindowAsync()
    {
        var folder = Arg("report")!;
        Directory.CreateDirectory(folder);
        try
        {
            await WaitForAsync(() => _room is { People.Length: 4 } && _room.People.All(p => p.Ready), 60);
            if (Profile == "1")
            {
                await Task.Delay(1500);
#if WINDOWS
                await MainThread.InvokeOnMainThreadAsync(() => GameApplication.CaptureAsync(folder, "Лобби"));
#endif
                await SendAsync(MessageType.StartGame);
            }

            await WaitForAsync(() => _room?.Game != null);
            await Task.Delay(1200);
            var b = _room!.Game!;
            await File.WriteAllTextAsync(Path.Combine(folder, Profile + ".txt"), $"seat={_room.Me} revision={_room.Revision} turn={b.Turn} cards={b.Hand.Length} players={_room.People.Length}");
            await Task.Delay(Profile == "1" ? 5000 : 3000);
        }
        catch (Exception ex)
        {
            await File.WriteAllTextAsync(Path.Combine(folder, Profile + ".error"), ex.ToString());
        }

        Application.Current?.Quit();
    }

#if WINDOWS
    private async Task TourAsync(string folder)
    {
        async Task ShotAsync(string title)
        {
            StateHasChanged();
            await Task.Delay(650);
            await MainThread.InvokeOnMainThreadAsync(() => GameApplication.CaptureAsync(folder, title));
        }

        async Task ProbeAsync(string title)
        {
            foreach (var width in new[] { 1280, 1366, 1920, 2560, 3840 })
            {
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    await GameApplication.Web!.CallDevToolsProtocolMethodAsync("Emulation.setDeviceMetricsOverride", System.Text.Json.JsonSerializer.Serialize(new { width, height = width * 9 / 16, deviceScaleFactor = 1, mobile = false }));
                });
                await Task.Delay(170);
                var result = await JS.InvokeAsync<string>("club.layout");
                File.AppendAllText(Path.Combine(folder, "layout.txt"), $"{title} {width} {result}\n");
            }

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await GameApplication.Web!.CallDevToolsProtocolMethodAsync("Emulation.clearDeviceMetricsOverride", "{}");
            });
        }

        try
        {
            foreach (var target in new[]
            {
                "Главная",
                "Коллекция",
                "Профиль",
                "Правила",
                "Настройки",
                "Найти игру"
            }

            )
            {
                _page = target;
                await ShotAsync(target);
                await ProbeAsync(target);
                if (target == "Профиль")
                {
                    int saved = _avatar;
                    await JS.InvokeVoidAsync("club.testPortrait");
                    await WaitForAsync(() => _avatar == PlayerInfo.AvatarCount - 1, 4);
                    await ShotAsync("Новый портрет");
                    _avatar = saved;
                }
            }

            await CreateAsync(true);
            await WaitForAsync(() => _room?.Game is { Round: 0, Actor: 0 });
            await PlayAsync(_room!.Game!.Legal[0]);
            await WaitForAsync(() => _room?.Game is { Round: > 0, Turn: 0, Phase: GamePhase.Добор });
            await ShotAsync("Стол");
            await ProbeAsync("Стол");
            await JS.InvokeVoidAsync("club.testSeat");
            await ShotAsync("Стойло игрока");
            await JS.InvokeVoidAsync("club.closeSeat");
            var disconnected = _room!.Revision;
            _client!.Disconnect();
            await WaitForAsync(() => _lost != "");
            await ShotAsync("Пауза");
            await RetryAsync();
            await WaitForAsync(() => _client!.Online && _room!.Revision > disconnected && !_room.Paused && _lost == "");
            bool action = false, choice = false, late = false, dragged = false, targetClicked = false;
            for (int step = 0; step < 600 && _room?.Game?.Winner == null; step++)
            {
                await WaitForAsync(() => _room?.Game?.Actor == 0 || _room?.Game?.Winner != null);
                var board = _room!.Game!;
                File.AppendAllText(Path.Combine(folder, "tour.log"), $"{_room.Revision} {board.Round} {board.Phase} {_message}\n");
                if (board.Winner != null)
                {
                    break;
                }

                if (board.Phase == GamePhase.Действие && !action)
                {
                    action = true;
                    await ShotAsync("Действие");
                }

                if (board.Phase == GamePhase.Выбор && !choice)
                {
                    choice = true;
                    await ShotAsync("Выбор");
                }

                if (board.Round >= 15 && !late)
                {
                    late = true;
                    await ShotAsync("Партия");
                }

                var move = Bot.Choose(board, 0);
                var previous = _room.Revision;
                if (move.Type == MoveType.DrawCard && !action)
                {
                    await Task.Delay(150);
                    await JS.InvokeVoidAsync("club.testDraw");
                }
                else if (move.Type == MoveType.PlayCard && !dragged)
                {
                    await Task.Delay(180);
                    await JS.InvokeVoidAsync("club.testDrag", move.Card, move.Target);
                    dragged = true;
                }
                else if (move.Type == MoveType.PlayCard && !targetClicked)
                {
                    await Task.Delay(180);
                    await JS.InvokeVoidAsync("club.testTarget", move.Card, move.Target);
                    targetClicked = true;
                }
                else
                {
                    await PlayAsync(move);
                }

                await WaitForAsync(() => _room.Revision > previous);
            }

            await ShotAsync("Итог");
            if (_room?.Game?.Winner == null)
            {
                throw new InvalidOperationException("Нет результата");
            }

            File.WriteAllText(Path.Combine(folder, "match.txt"), $"round={_room.Game.Round} winner={_room.Game.Winner} drag={dragged} targetClick={targetClicked}");
        }
        catch (Exception ex)
        {
            File.WriteAllText(Path.Combine(folder, "failure.txt"), ex.ToString());
        }

        Application.Current?.Quit();
    }

#endif
}

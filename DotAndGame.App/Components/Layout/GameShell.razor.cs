using Microsoft.AspNetCore.Components;
using DotAndGame.App.Services;
using Microsoft.JSInterop;
using System.Net;
using System.Net.Sockets;
using DotAndGame.Core;
using DotAndGame.Server;
using DotAndGame.Client;
using DotAndGame.Protocol;

namespace DotAndGame.App.Components.Layout;

public partial class GameShell : IAsyncDisposable
{
    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    private GameServer? _host;
    private GameClient? _client;
    private readonly List<Bot> _bots = [];
    private GameStateMessage? _room;
    private string _page = "Главная";
    private string _modal = "";
    private string _message = "";
    private string _lost = "";
    private string _busy = "";
    private string _address = "127.0.0.1";
    private string _pin = "";
    private bool _autoStart;
    private bool _full;
    private bool _muted;
    private bool _still;
    private int _port = 39740;
    private int _avatar;
    private int _volume;
    private int _music;
    private string _name = "";
    private List<ServerInfo> _games = [];
    private readonly string[] _nav = ["Главная", "Играть", "Коллекция", "Профиль", "Правила", "Настройки"];
    private readonly int[] _icons = [6, 7, 2, 1, 8, 5];
    private static readonly string[] _args = Environment.GetCommandLineArgs();

    private static string? Arg(string key) => _args.FirstOrDefault(x => x.StartsWith("--" + key + "="))?.Split('=', 2)[1];
    private static async Task<string> LocalAddressAsync()
    {
        try
        {
            var addresses = await Dns.GetHostAddressesAsync(Dns.GetHostName(), AddressFamily.InterNetwork);
            return addresses.FirstOrDefault(ip => !IPAddress.IsLoopback(ip))?.ToString() ?? "127.0.0.1";
        }
        catch (SocketException)
        {
            return "127.0.0.1";
        }
    }

    private string Profile => Arg("seat") ?? "main";

    private string Addr => $"{_address}:{_port}";

    private int _toast;

    private void Notify(string text)
    {
        _message = text;
        _ = ClearAsync(++_toast);
    }

    private async Task ClearAsync(int index)
    {
        await Task.Delay(4800);
        if (_toast == index)
        {
            _message = "";
            await InvokeAsync(StateHasChanged);
        }
    }

    protected override void OnInitialized()
    {
        (_name, _avatar) = LocalProfile.Load(Profile);
        _volume = Preferences.Get("fx", 55);
        _music = Preferences.Get("music", 24);
        _muted = Preferences.Get("mute", false);
        _still = Preferences.Get("still", false);
        _full = Preferences.Get("full", false);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        await ApplySettingsAsync();
#if WINDOWS
        if (Arg("capture") is { } folder)
        {
            await GuardAsync(() => TourAsync(folder));
            return;
        }
#endif
        if (Arg("local-table") is { } table)
        {
            await GuardAsync(() => OpenLocalTableAsync(Guid.Parse(table)), "Подключаем четыре окна…");
        }
        else if (_args.Contains("--bots"))
        {
            await CreateAsync(true);
        }
        else if (Arg("seat") == "1")
        {
            await CreateAsync(false, true);
        }
        else if (Arg("seat") != null)
        {
            _port = int.Parse(Arg("port")!);
            _pin = Arg("pin")!;
            await JoinAsync(true);
        }

        StateHasChanged();
        if (_args.Contains("--verify") && Arg("report") != null && Profile is "1" or "2" or "3" or "4")
        {
            await VerifyWindowAsync();
        }
    }

    // У каждого окна свой клиент. Следующее место получает адрес только после входа предыдущего.
    private async Task OpenLocalTableAsync(Guid table)
    {
        int seat = int.Parse(Profile);
        if (seat is < 1 or > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(seat));
        }

        _name = $"Игрок {seat}";
        _avatar = seat - 1;
        if (seat == 1)
        {
            await CreateAsync(false, true);
            if (_host == null || _client == null)
            {
                return;
            }
            await _client.SendAsync(MessageType.Settings, 0);
        }
        else
        {
            (_port, _pin) = await LocalTable.WaitAsync(table, seat);
            await OpenAsync(true);
        }

        if (seat < 4)
        {
            await LocalTable.InviteAsync(table, seat + 1, _port, _pin);
        }
    }

    private async Task ApplySettingsAsync()
    {
        Preferences.Set("fx", _volume);
        Preferences.Set("music", _music);
        Preferences.Set("mute", _muted);
        Preferences.Set("still", _still);
        Preferences.Set("full", _full);
        await JS.InvokeVoidAsync("club.setup", _muted ? 0 : _volume, _muted ? 0 : _music, _still);
#if WINDOWS
        MainThread.BeginInvokeOnMainThread(() => GameApplication.Fullscreen(_full));
#endif
    }

    private async Task GuardAsync(Func<Task> work, string status = "")
    {
        try
        {
            _busy = status;
            StateHasChanged();
            await work();
        }
        catch (Exception ex)
        {
            Notify(ex.Message);
            await JS.InvokeVoidAsync("club.sound", "Error");
        }
        finally
        {
            _busy = "";
            StateHasChanged();
        }
    }

    private Task CreateAsync(bool demo, bool four = false) => GuardAsync(async () =>
    {
        int requestedPort = _port;
        await LeaveAsync();
        try
        {
            bool local = demo || four;
            int? demoSeed = demo && int.TryParse(Arg("seed"), out int seed) ? seed : null;
            _host = await Task.Run(() => new GameServer(local ? 0 : requestedPort, !local, demoSeed));
            _address = demo || four ? "127.0.0.1" : await LocalAddressAsync();
            _port = _host.Port;
            _pin = _host.Pin;
            _autoStart = demo;
            await OpenAsync(true);
            if (demo)
            {
                await StartBotsAsync();
            }

            if (four && Arg("ticket") is { } ticket)
            {
                await File.WriteAllTextAsync(ticket, $"{_port} {_pin}");
            }
        }
        catch
        {
            await LeaveAsync();
            throw;
        }
    }, "Открываем зал…");

    private async Task StartBotsAsync()
    {
        await _client!.SendAsync(MessageType.Settings, 0);
        string[] names = ["Вельвет", "Астра", "Нокс"];
        int[] avatars = [9, 1, 3];
        int delay = Arg("capture") == null ? 730 : 65;
        for (int i = 0; i < names.Length; i++)
        {
            string name = names[i];
            if (name.Equals(_name.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                name += " II";
            }
            var client = new GameClient("127.0.0.1", _port, _pin, name, avatars[i]);
            var bot = new Bot(client, delay);
            _bots.Add(bot);
            await bot.StartAsync();
        }
    }

    private Task JoinAsync(bool ready = false) => GuardAsync(async () =>
    {
        if (_port is < 1 or > 65535 || !IPAddress.TryParse(_address, out _))
        {
            throw new IOException("Проверьте IP и порт");
        }

        if (_pin.Trim().Length != 64)
        {
            throw new IOException("Вставьте SHA-256, полученный от хоста");
        }

        await OpenAsync(ready);
    }, "Проверяем сертификат…");
    private async Task OpenAsync(bool ready)
    {
        var connection = new GameClient(_host != null ? "127.0.0.1" : _address, _port, _pin, _name.Trim(), _avatar, _host?.HostKey);
        _client = connection;
        connection.Received += packet => _ = InvokeAsync(() => OnMessageAsync(connection, packet));
        connection.Lost += reason => _ = InvokeAsync(() =>
        {
            if (_client == connection)
            {
                _lost = reason;
                StateHasChanged();
            }
        });
        try
        {
            await connection.ConnectAsync();
            _page = "Главная";
            if (ready)
            {
                await connection.SendAsync(MessageType.Ready, 1);
            }

            await JS.InvokeVoidAsync("club.sound", "Join");
        }
        catch
        {
            _client = null;
            _room = null;
            _lost = "";
            await connection.DisposeAsync();
            throw;
        }
    }

    private async Task OnMessageAsync(GameClient connection, NetworkMessage packet)
    {
        if (_client != connection)
        {
            return;
        }

        _room = connection.Snapshot;
        if (packet.Type == MessageType.Error)
        {
            Notify(packet.Read<ErrorMessage>().Text);
        }

        if (packet.Type == MessageType.GameEvent)
        {
            await JS.InvokeVoidAsync("club.event", packet.Read<GameEvent>().Kind);
        }

        if (packet.Type == MessageType.Time && packet.Read<TimeMessage>().Seconds <= 4)
        {
            await JS.InvokeVoidAsync("club.sound", "Time");
        }

        StateHasChanged();
        if (_autoStart && _room is { Game: null, People.Length: 4 } && _room.People.All(x => x.Ready))
        {
            _autoStart = false;
            await SendAsync(MessageType.StartGame);
        }
    }

    private async Task LeaveAsync()
    {
        var old = _client;
        _client = null;
        _room = null;
        _lost = _modal = "";
        _autoStart = false;
        if (old != null)
        {
            if (_host == null && old.Online)
            {
                try
                {
                    await old.SendAsync(MessageType.LeaveLobby);
                }
                catch (Exception e) when (e is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
                {
                    // Уведомление о выходе — попытка, локальные ресурсы освобождаем в любом случае.
                    System.Diagnostics.Trace.WriteLine(e);
                }
            }

            await old.DisposeAsync();
        }

        foreach (var b in _bots)
        {
            await b.DisposeAsync();
        }

        _bots.Clear();
        if (_host != null)
        {
            await _host.DisposeAsync();
            _host = null;
        }
        _port = 39740;
        _pin = "";
        _page = "Главная";
    }

    private Task SendAsync(MessageType type, int value = 0) => GuardAsync(() => _client!.SendAsync(type, value));

    private Task PlayAsync(Move move) => GuardAsync(() => _client!.MoveAsync(move, _room!.Revision));

    private Task RetryAsync() => GuardAsync(async () =>
    {
        await _client!.ConnectAsync();
        _lost = _modal = "";
    }, "Возвращаемся в игру…");
    private Task FindAsync() => GuardAsync(async () =>
    {
        _games = await ServerInfo.FindAsync();
    }, "Поиск в локальной сети…");
    private Task CopyAsync(string value) => GuardAsync(async () =>
    {
        await Clipboard.Default.SetTextAsync(value);
        Notify("Скопировано");
    });
    private void Go(string target)
    {
        if (_page == "Профиль" && target != _page)
        {
            (_name, _avatar) = LocalProfile.Load(Profile);
        }

        if (target == "Играть")
        {
            target = "Найти игру";
        }

        _page = target;
        if (_page == "Найти игру")
        {
            _ = FindAsync();
        }
    }

    private void Save()
    {
        _name = _name.Trim();
        if (!PlayerInfo.ValidName(_name))
        {
            Notify("Имя от 1 до 16 букв или цифр. Можно пробел, дефис и _");
            return;
        }

        LocalProfile.Save(Profile, _name, _avatar);
        _page = "Главная";
        Notify("Профиль сохранён");
    }

    public async ValueTask DisposeAsync() => await LeaveAsync();
}

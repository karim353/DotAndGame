using System.Diagnostics;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using DotAndGame.Core;
using DotAndGame.Protocol;

namespace DotAndGame.Client;

public sealed class GameClient : IAsyncDisposable
{
    private readonly string _address;
    private readonly int _port;
    private readonly string _pin;
    private readonly string _name;
    private readonly int _avatar;
    private readonly SemaphoreSlim _lifecycle = new(1, 1);
    private TcpClient? _tcp;
    private MessageConnection? _connection;
    private CancellationTokenSource? _lifetime;
    private Task _reader = Task.CompletedTask;
    private Guid _session;
    private string? _secret;
    private volatile GameStateMessage? _snapshot;
    private volatile bool _online;
    public GameStateMessage? Snapshot => _snapshot;
    public long Latency { get; private set; }
    public bool Online => _online;

    public event Action<NetworkMessage>? Received;
    public event Action<string>? Lost;

    public GameClient(string address, int port, string pin, string name, int avatar, string? hostKey = null)
    {
        _address = address;
        _port = port;
        _pin = pin.Trim();
        _name = name;
        _avatar = avatar;
        _secret = hostKey;
    }

    // Повторный вызов на том же объекте восстанавливает место.
    public async Task ConnectAsync(CancellationToken token = default)
    {
        await _lifecycle.WaitAsync(token);
        try
        {
            await CloseAsync();
            _lifetime = new CancellationTokenSource();
            _tcp = new TcpClient
            {
                NoDelay = true
            };
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(8));
            await _tcp.ConnectAsync(_address, _port, timeout.Token);
            var tls = new SslStream(_tcp.GetStream(), false, (_, cert, _, _) => IsServerCertificate(cert));
            try
            {
                var options = new SslClientAuthenticationOptions
                {
                    TargetHost = "DotAndGame"
                };
                await tls.AuthenticateAsClientAsync(options, timeout.Token);
                _connection = new MessageConnection(tls);
                var initial = await LoginAsync(_connection, timeout.Token);
                _online = true;
                Received?.Invoke(initial);
                _reader = ReadLoopAsync(tls, _connection, _lifetime.Token);
            }
            catch
            {
                tls.Dispose();
                throw;
            }
        }
        catch
        {
            _online = false;
            Disconnect();
            throw;
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    private bool IsServerCertificate(X509Certificate? certificate)
    {
        if (certificate == null)
        {
            return false;
        }
        string actual = certificate.GetCertHashString(HashAlgorithmName.SHA256);
        return actual.Equals(_pin, StringComparison.OrdinalIgnoreCase);
    }

    private async Task<NetworkMessage> LoginAsync(MessageConnection connection, CancellationToken token)
    {
        NetworkMessage login;
        if (_session == Guid.Empty)
        {
            var join = new JoinMessage(_name, _avatar, _secret, CardCatalog.Fingerprint);
            login = NetworkMessage.Create(MessageType.Join, join);
        }
        else
        {
            var reconnect = new ReconnectMessage(_session, _secret!, CardCatalog.Fingerprint);
            login = NetworkMessage.Create(MessageType.Reconnect, reconnect);
        }

        await connection.SendAsync(login, token);
        var reply = await connection.ReceiveAsync(token) ?? throw new EndOfStreamException();
        if (reply.Type == MessageType.Error)
        {
            throw new IOException(reply.Read<ErrorMessage>().Text);
        }

        if (reply.Type != MessageType.Welcome)
        {
            throw new InvalidDataException("Сервер не подтвердил вход");
        }

        var welcome = reply.Read<WelcomeMessage>();
        if (welcome.CatalogHash != CardCatalog.Fingerprint)
        {
            throw new InvalidDataException("Сервер использует другой набор карт");
        }

        _session = welcome.Session;
        _secret = welcome.Secret;
        var initial = await connection.ReceiveAsync(token) ?? throw new EndOfStreamException();
        if (!IsState(initial.Type))
        {
            throw new InvalidDataException("Нет начального состояния");
        }

        _snapshot = initial.Read<GameStateMessage>();
        return initial;
    }

    public static bool IsState(MessageType type)
    {
        return type is MessageType.LobbyState or MessageType.GameState or MessageType.GameOver or MessageType.GamePaused;
    }

    private static async Task HeartbeatAsync(MessageConnection connection, CancellationToken token)
    {
        while (true)
        {
            await Task.Delay(3000, token);
            var ping = new PingMessage(Environment.TickCount64);
            await connection.SendAsync(NetworkMessage.Create(MessageType.Ping, ping), token);
        }
    }

    private async Task ReadLoopAsync(SslStream tls, MessageConnection connection, CancellationToken token)
    {
        using var live = CancellationTokenSource.CreateLinkedTokenSource(token);
        var ping = HeartbeatAsync(connection, live.Token);
        string reason = "Связь прервана";
        try
        {
            while (true)
            {
                live.CancelAfter(14000);
                var message = await connection.ReceiveAsync(live.Token).ConfigureAwait(false);
                if (message == null)
                {
                    break;
                }

                if (IsState(message.Type))
                {
                    _snapshot = message.Read<GameStateMessage>();
                }
                else if (message.Type == MessageType.Pong)
                {
                    Latency = Environment.TickCount64 - message.Read<PingMessage>().Timestamp;
                }
                else if (message.Type == MessageType.Time)
                {
                    var time = message.Read<TimeMessage>();
                    if (_snapshot?.Revision == time.Revision)
                    {
                        _snapshot = _snapshot with
                        {
                            Seconds = time.Seconds
                        };
                    }
                }

                Received?.Invoke(message);
            }
        }
        catch (Exception ex)
        {
            reason = ex.Message;
        }
        finally
        {
            live.Cancel();
            _online = false;
            tls.Dispose();
            Disconnect();
            try
            {
                await ping;
            }
            catch (Exception ex)
            {
                Trace.WriteLine(ex.Message);
            }

            if (!token.IsCancellationRequested)
            {
                Lost?.Invoke(reason);
            }
        }
    }

    public Task SendAsync(MessageType type, int value = 0)
    {
        var command = new LobbyMessage(Guid.NewGuid(), value);
        return SendAsync(NetworkMessage.Create(type, command));
    }

    public Task MoveAsync(Move move, long revision)
    {
        if (move.Type == MoveType.PlayCard)
        {
            var card = new PlayCardMessage(Guid.NewGuid(), revision, move.Card, move.Target);
            return SendAsync(NetworkMessage.Create(MessageType.PlayCard, card));
        }

        var command = new MoveMessage(Guid.NewGuid(), revision, move);
        return SendAsync(NetworkMessage.Create(MessageType.Move, command));
    }

    public async Task SendAsync(NetworkMessage message)
    {
        // Не даём ConnectAsync заменить соединение посреди отправки команды.
        await _lifecycle.WaitAsync();
        try
        {
            var connection = _connection;
            var tcp = _tcp;
            var lifetime = _lifetime;
            if (!Online || connection == null || lifetime == null || tcp == null)
            {
                throw new IOException("Нет соединения");
            }

            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
                timeout.CancelAfter(5000);
                await connection.SendAsync(message, timeout.Token);
            }
            catch
            {
                tcp.Dispose();
                throw;
            }
        }
        finally
        {
            _lifecycle.Release();
        }
    }

    public void Disconnect() => _tcp?.Dispose();

    private async Task CloseAsync()
    {
        _lifetime?.Cancel();
        Disconnect();
        await _reader;
        _online = false;
        _lifetime?.Dispose();
        _lifetime = null;
        _connection = null;
        _tcp = null;
    }

    public async ValueTask DisposeAsync()
    {
        await _lifecycle.WaitAsync();
        try
        {
            await CloseAsync();
        }
        finally
        {
            _lifecycle.Release();
        }
    }
}

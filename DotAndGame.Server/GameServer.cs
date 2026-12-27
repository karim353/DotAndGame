using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Channels;
using System.Text.Json;
using DotAndGame.Protocol;
using System.Diagnostics;

namespace DotAndGame.Server;

// Только ProcessQueueAsync меняет состояние лобби. Сетевые задачи пишут в очередь.
public sealed class GameServer : IAsyncDisposable
{
    private readonly Lobby _lobby;
    public string HostKey => _lobby.HostKey;

    private readonly X509Certificate2 _certificate;
    private readonly CancellationTokenSource _stop = new();
    private readonly TcpListener _listener;
    private readonly Task[] _tasks;
    private readonly Channel<WorkItem> _inbox = Channel.CreateBounded<WorkItem>(512);
    internal record WorkItem(Action Execute, ClientSession? Sender = null);
    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
    public string Pin => _certificate.GetCertHashString(HashAlgorithmName.SHA256);
    public string? DiscoveryError { get; private set; }

    public GameServer(int port = 0, bool lan = false, int? demoSeed = null)
    {
        _certificate = ServerCertificate.Create();
        _listener = new(lan ? IPAddress.Any : IPAddress.Loopback, port);
        try
        {
            _listener.Start();
        }
        catch
        {
            _certificate.Dispose();
            throw;
        }
        _lobby = new Lobby(Port, lan ? null : demoSeed);
        _tasks = [Task.Run(ProcessQueueAsync), Task.Run(AcceptAsync), Task.Run(ClockAsync), lan ? Task.Run(DiscoverAsync) : Task.CompletedTask];
    }

    internal ValueTask EnqueueAsync(ClientSession session, NetworkMessage? message, CancellationToken token)
    {
        return QueueAsync(new WorkItem(() => _lobby.Handle(session, message), session), token);
    }

    internal ValueTask QueueAsync(WorkItem item, CancellationToken token) =>
        _inbox.Writer.WriteAsync(item, token);

    private async Task ProcessQueueAsync()
    {
        await foreach (var item in _inbox.Reader.ReadAllAsync(_stop.Token))
        {
            try
            {
                item.Execute();
            }
            catch (Exception error) when (!_stop.IsCancellationRequested)
            {
                // Ошибка одной команды не должна останавливать приём следующих ходов.
                Trace.TraceError("Ошибка очереди лобби: {0}", error);
                item.Sender?.Error("Сервер не смог обработать команду");
            }
        }
    }

    private async Task ClockAsync()
    {
        using var ticks = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await ticks.WaitForNextTickAsync(_stop.Token))
        {
            await QueueAsync(new WorkItem(_lobby.Tick), _stop.Token);
        }
    }

    private async Task DiscoverAsync()
    {
        try
        {
            using var udp = new UdpClient(ServerInfo.DiscoveryPort);
            while (!_stop.IsCancellationRequested)
            {
                var msg = await udp.ReceiveAsync(_stop.Token);
                if (msg.Buffer.AsSpan().SequenceEqual("DAG3"u8) && _lobby.Advertisement is { } data)
                {
                    await udp.SendAsync(JsonSerializer.SerializeToUtf8Bytes(data), msg.RemoteEndPoint, _stop.Token);
                }
            }
        }
        catch (SocketException ex)
        {
            DiscoveryError = ex.Message;
        }
    }

    private async Task AcceptAsync()
    {
        List<Task> workers = [];
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                var tcp = await _listener.AcceptTcpClientAsync(_stop.Token);
                workers.RemoveAll(t => t.IsCompleted);
                if (workers.Count >= 24)
                {
                    tcp.Dispose();
                    continue;
                }

                workers.Add(new ClientSession(tcp).RunAsync(this, _certificate, _stop.Token));
            }
        }
        catch (SocketException) when (_stop.IsCancellationRequested)
        {
            // Stop может прервать Accept до обработки токена отмены.
        }
        catch (ObjectDisposedException) when (_stop.IsCancellationRequested)
        {
        }
        catch (InvalidOperationException) when (_stop.IsCancellationRequested)
        {
            // Слушатель уже остановлен между проверкой токена и Accept.
        }
        finally
        {
            await Task.WhenAll(workers);
        }
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        _listener.Stop();
        try
        {
            await Task.WhenAll(_tasks);
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
            Trace.WriteLine("Room closed");
        }
        finally
        {
            _stop.Dispose();
            _certificate.Dispose();
        }
    }
}

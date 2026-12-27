using System.Diagnostics;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Channels;
using DotAndGame.Protocol;

namespace DotAndGame.Server;

internal sealed class ClientSession
{
    private readonly TcpClient _tcp;

    private readonly Channel<NetworkMessage> _outgoing = Channel.CreateBounded<NetworkMessage>(64);

    public ClientSession(TcpClient tcp)
    {
        _tcp = tcp;
    }

    public void Stop() => _tcp.Dispose();

    public void Post(NetworkMessage packet)
    {
        if (!_outgoing.Writer.TryWrite(packet))
        {
            Stop();
        }
    }

    public void Error(string text) => Post(NetworkMessage.Create(MessageType.Error, new ErrorMessage(text)));

    private async Task SendLoopAsync(MessageConnection connection, CancellationToken token)
    {
        try
        {
            await foreach (var packet in _outgoing.Reader.ReadAllAsync(token))
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                timeout.CancelAfter(6000);
                await connection.SendAsync(packet, timeout.Token);
            }
        }
        catch (Exception e)
        {
            Trace.WriteLine(e.Message);
            Stop();
        }
    }

    public async Task RunAsync(GameServer server, X509Certificate2 certificate, CancellationToken token)
    {
        using var life = CancellationTokenSource.CreateLinkedTokenSource(token);
        Task sender = Task.CompletedTask;
        try
        {
            _tcp.NoDelay = true;
            using var ssl = new SslStream(_tcp.GetStream());
            life.CancelAfter(8000);
            await ssl.AuthenticateAsServerAsync(new SslServerAuthenticationOptions { ServerCertificate = certificate }, life.Token);
            var connection = new MessageConnection(ssl);
            sender = SendLoopAsync(connection, life.Token);
            while (!token.IsCancellationRequested)
            {
                life.CancelAfter(15000);
                var command = await connection.ReceiveAsync(life.Token);
                if (command == null)
                {
                    break;
                }

                await server.EnqueueAsync(this, command, life.Token);
            }
        }
        catch (Exception ex)
        {
            Trace.WriteLine(ex.Message);
        }
        finally
        {
            life.Cancel();
            Stop();
            await sender;
            if (!token.IsCancellationRequested)
            {
                await server.EnqueueAsync(this, null, token);
            }
        }
    }
}

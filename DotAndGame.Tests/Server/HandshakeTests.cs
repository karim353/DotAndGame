using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using DotAndGame.Core;
using DotAndGame.Protocol;
using DotAndGame.Server;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Tests.Server;

[TestClass]
public class HandshakeTests
{
    [TestMethod]
    public async Task Handshake_RejectsMissingOrMismatchedInventoryBeforeReservingSeat()
    {
        await using var server = new GameServer();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var socket = new TcpClient();
        await socket.ConnectAsync("127.0.0.1", server.Port, limit.Token);
        using var tls = new SslStream(socket.GetStream(), false, (_, cert, _, _) => cert?.GetCertHashString(HashAlgorithmName.SHA256) == server.Pin);
        await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = "DotAndGame" }, limit.Token);
        var wire = new MessageConnection(tls);
        var login = new JoinMessage("Аудит", 0, server.HostKey, null);
        var requests = new[]
        {
            NetworkMessage.Create(MessageType.Join, login),
            NetworkMessage.Create(MessageType.Join, login with { CatalogHash = "unknown" }),
            NetworkMessage.Create(MessageType.Reconnect, new ReconnectMessage(Guid.NewGuid(), "test", "unknown"))
        };
        foreach (var request in requests)
        {
            await wire.SendAsync(request, limit.Token);
            var rejected = await wire.ReceiveAsync(limit.Token);
            Assert.AreEqual(MessageType.Error, rejected!.Type);
            StringAssert.Contains(rejected.Read<ErrorMessage>().Text, "Наборы карт");
            Assert.IsFalse(rejected.Payload.TryGetProperty("Secret", out _));
            Assert.IsFalse(rejected.Payload.TryGetProperty("State", out _));
        }

        await wire.SendAsync(NetworkMessage.Create(MessageType.Join, login with { CatalogHash = CardCatalog.Fingerprint }), limit.Token);
        var welcome = await wire.ReceiveAsync(limit.Token);
        Assert.AreEqual(MessageType.Welcome, welcome!.Type);
        Assert.AreEqual(CardCatalog.Fingerprint, welcome.Read<WelcomeMessage>().CatalogHash);
        var lobby = (await wire.ReceiveAsync(limit.Token))!.Read<GameStateMessage>();
        Assert.AreEqual(1, lobby.People.Length);
        Assert.AreEqual(0, lobby.Me);
    }
}

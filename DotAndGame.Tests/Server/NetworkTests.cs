using Microsoft.VisualStudio.TestTools.UnitTesting;
using DotAndGame.Core;
using DotAndGame.Server;
using DotAndGame.Client;
using DotAndGame.Protocol;

namespace DotAndGame.Tests.Server;

[TestClass]
public class NetworkTests
{
    private static async Task WaitUntilAsync(Func<bool> ok, int seconds = 8)
    {
        using var timeout = new CancellationTokenSource(seconds * 1000);
        while (!ok())
        {
            await Task.Delay(12, timeout.Token);
        }
    }

    [TestMethod]
    public async Task Queue_FailedAction_DoesNotBlockNextLogin()
    {
        await using var server = new GameServer();
        await server.QueueAsync(new GameServer.WorkItem(() => throw new InvalidOperationException("test")), default);
        await using var host = new GameClient("127.0.0.1", server.Port, server.Pin, "Астра", 0, server.HostKey);
        await host.ConnectAsync();
        Assert.AreEqual(0, host.Snapshot!.Me);
    }

    [TestMethod]
    public async Task Shutdown_ClosesReaderAndReleasesPort()
    {
        var server = new GameServer();
        int port = server.Port;
        await using var host = new GameClient("127.0.0.1", port, server.Pin, "Луна", 0, server.HostKey);
        try
        {
            await host.ConnectAsync();
        }
        finally
        {
            await server.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
        }
        await WaitUntilAsync(() => !host.Online);
        await using var restarted = new GameServer(port);
        Assert.AreEqual(port, restarted.Port);
    }

    [TestMethod]
    public async Task Lan_Discovery_FindsHostOnLoopback()
    {
        await using var server = new GameServer(lan: true);
        await using var host = new GameClient("127.0.0.1", server.Port, server.Pin, "Аврора", 0, server.HostKey);
        await host.ConnectAsync();
        var games = await ServerInfo.FindAsync();
        Assert.IsTrue(games.Any(g => g.Name == "Аврора" && g.Port == server.Port && g.Count == 1), server.DiscoveryError);
    }

    private static void CheckViews(GameClient[] clients)
    {
        var common = clients[0].Snapshot!;
        var publicBoard = common.Game! with { Hand = [], Legal = [] };
        var hands = new HashSet<int>();
        for (int i = 0; i < clients.Length; i++)
        {
            var state = clients[i].Snapshot!;
            var board = state.Game!;
            Assert.AreEqual(i, state.Me);
            Assert.AreEqual(common.Revision, state.Revision);
            CollectionAssert.AreEqual(common.People, state.People);
            Assert.AreEqual(board.Players[i].Count, board.Hand.Length);
            Assert.IsTrue(board.Hand.All(hands.Add), "Один экземпляр виден в двух руках");
            Assert.AreEqual(board.Actor == i && board.Winner == null, board.Legal.Length > 0);
            Assert.AreEqual(System.Text.Json.JsonSerializer.Serialize(publicBoard),
                System.Text.Json.JsonSerializer.Serialize(board with { Hand = [], Legal = [] }));
        }
    }

    [TestMethod]
    public async Task Room_TlsRecoveryAndFullMatch_AllAgree()
    {
        await using var server = new GameServer(demoSeed: 14);
        GameClient Client(int i) => new("127.0.0.1", server.Port, server.Pin, "Игрок" + i, i, i == 0 ? server.HostKey : null);
        await using var bad = new GameClient("127.0.0.1", server.Port, "wrong", "Test", 0);
        await Assert.ThrowsAsync<System.Security.Authentication.AuthenticationException>(() => bad.ConnectAsync());
        var clients = Enumerable.Range(0, 4).Select(Client).ToArray();
        var host = clients[0];
        try
        {
            foreach (var c in clients)
            {
                await c.ConnectAsync();
                await c.SendAsync(MessageType.Ready, 1);
            }

            await WaitUntilAsync(() => host.Snapshot?.People.Count(x => x.Ready) == 4);
            await using var fifth = Client(4);
            await Assert.ThrowsExactlyAsync<IOException>(() => fifth.ConnectAsync());
            await host.SendAsync(MessageType.Settings, 15);
            await host.SendAsync(MessageType.StartGame);
            await WaitUntilAsync(() => clients.All(c => c.Snapshot?.Game != null));
            Assert.IsTrue(clients.All(c => c.Snapshot!.Game is { Deck: 94, Nursery.Length: 13, Phase: GamePhase.Выбор }));
            Assert.AreEqual(20, clients.SelectMany(c => c.Snapshot!.Game!.Hand).Distinct().Count());
            var invalid = clients[(host.Snapshot!.Game!.Actor + 1) % 4];
            int errors = 0;
            invalid.Received += p =>
            {
                if (p.Type == MessageType.Error)
                {
                    Interlocked.Increment(ref errors);
                }
            };
            var request = NetworkMessage.Create(MessageType.Move, new MoveMessage(Guid.NewGuid(), host.Snapshot.Revision, new Move(MoveType.DrawCard)));
            await invalid.SendAsync(request);
            await invalid.SendAsync(request);
            await WaitUntilAsync(() => errors == 2);
            var actor = clients[host.Snapshot.Game.Actor];
            long revision = host.Snapshot.Revision;
            string? rejection = null;
            actor.Received += message =>
            {
                if (message.Type == MessageType.Error)
                {
                    rejection = message.Read<ErrorMessage>().Text;
                }
            };
            await actor.MoveAsync(actor.Snapshot!.Game!.Legal[0], revision - 1);
            await WaitUntilAsync(() => rejection != null);
            Assert.AreEqual(revision, host.Snapshot.Revision);
            clients[2].Disconnect();
            await WaitUntilAsync(() => host.Snapshot!.Paused && !clients[2].Online);
            int seconds = host.Snapshot.Seconds;
            await Task.Delay(1200);
            Assert.AreEqual(seconds, host.Snapshot.Seconds);
            var hand = clients[2].Snapshot!.Game!.Hand;
            await clients[2].ConnectAsync();
            await WaitUntilAsync(() => clients.All(c => !c.Snapshot!.Paused && c.Snapshot.Revision == host.Snapshot!.Revision));
            CollectionAssert.AreEqual(hand, clients[2].Snapshot!.Game!.Hand);
            Assert.AreEqual(13, clients[2].Snapshot!.Game!.Nursery.Length);
            await WaitUntilAsync(() => host.Snapshot!.Seconds < seconds);
            for (int i = 0; i < 1100 && host.Snapshot!.Game!.Winner == null; i++)
            {
                CheckViews(clients);
                var state = host.Snapshot!;
                var p = state.Game!.Actor;
                await clients[p].MoveAsync(Bot.Choose(clients[p].Snapshot!.Game!, p), state.Revision);
                await WaitUntilAsync(() => clients.All(c => c.Snapshot!.Revision > state.Revision));
            }

            CheckViews(clients);
            Assert.IsNotNull(host.Snapshot.Game!.Winner);
            Assert.IsTrue(clients.All(c => c.Snapshot!.Game!.Winner == host.Snapshot.Game.Winner));
            int? winner = host.Snapshot.Game.Winner;

            // Отключение после завершения партии не должно закрыть экран итогов паузой.
            clients[2].Disconnect();
            await WaitUntilAsync(() => !host.Snapshot!.People[2].Online);
            Assert.IsFalse(host.Snapshot!.Paused);
            Assert.AreEqual(winner, host.Snapshot.Game!.Winner);
        }
        finally
        {
            foreach (var c in clients)
            {
                await c.DisposeAsync();
            }
        }
    }

    [TestMethod]
    public async Task Timer_ExpiredTurn_AutoDrawsAndAdvances()
    {
        await using var server = new GameServer(demoSeed: 1);
        var clients = Enumerable.Range(0, 4).Select(i => new GameClient("127.0.0.1", server.Port, server.Pin, "Участник" + i, i, i == 0 ? server.HostKey : null)).ToArray();
        try
        {
            foreach (var c in clients)
            {
                await c.ConnectAsync();
                await c.SendAsync(MessageType.Ready, 1);
            }

            var host = clients[0];
            await WaitUntilAsync(() => host.Snapshot?.People.Count(x => x.Ready) == 4);
            await host.SendAsync(MessageType.Settings, 15);
            await host.SendAsync(MessageType.StartGame);
            await WaitUntilAsync(() => clients.All(c => c.Snapshot?.Game != null));
            for (int i = 0; i < clients.Length; i++)
            {
                var state = clients[i].Snapshot!;
                Assert.AreEqual(i, state.Game!.Actor);
                await clients[i].MoveAsync(state.Game.Legal[0], state.Revision);
                await WaitUntilAsync(() => clients.All(c => c.Snapshot!.Revision > state.Revision));
            }

            Assert.IsTrue(clients.All(c => c.Snapshot!.Game is { Round: 1, Deck: 94, Nursery.Length: 9, Phase: GamePhase.Добор }));
            await WaitUntilAsync(() => host.Snapshot?.Game?.Round == 2, 20);
            var b = host.Snapshot!.Game!;
            Assert.AreEqual(7, b.Players[(b.Turn + 3) % 4].Count);
            Assert.AreEqual(GamePhase.Добор, b.Phase);
            Assert.AreEqual(92, b.Deck);
        }
        finally
        {
            foreach (var c in clients)
            {
                await c.DisposeAsync();
            }
        }
    }

    [TestMethod]
    public async Task Lobby_PortraitRangeAndReconnect()
    {
        await using var server = new GameServer();
        await using var host = new GameClient("127.0.0.1", server.Port, server.Pin, "Луна", 0, server.HostKey);
        await host.ConnectAsync();
        await using var invalid = new GameClient("127.0.0.1", server.Port, server.Pin, "Гость", PlayerInfo.AvatarCount);
        await Assert.ThrowsExactlyAsync<IOException>(() => invalid.ConnectAsync());
        await using var guest = new GameClient("127.0.0.1", server.Port, server.Pin, "Веста", PlayerInfo.AvatarCount - 1);
        await guest.ConnectAsync();
        await WaitUntilAsync(() => host.Snapshot?.People.Length == 2);
        Assert.AreEqual(PlayerInfo.AvatarCount - 1, host.Snapshot!.People[1].Avatar);
        guest.Disconnect();
        await WaitUntilAsync(() => !guest.Online && !host.Snapshot!.People[1].Online);
        await guest.ConnectAsync();
        Assert.AreEqual(PlayerInfo.AvatarCount - 1, guest.Snapshot!.People[1].Avatar);
    }

    [TestMethod]
    public async Task MalformedPayload_DoesNotStopLobby()
    {
        await using var server = new GameServer();
        await using var host = new GameClient("127.0.0.1", server.Port, server.Pin, "Луна", 1, server.HostKey);
        await host.ConnectAsync();
        int errors = 0;
        host.Received += message =>
        {
            if (message.Type == MessageType.Error)
            {
                Interlocked.Increment(ref errors);
            }
        };
        await host.SendAsync(NetworkMessage.Create(MessageType.Move, new { Id = Guid.NewGuid(), Revision = 1, Move = (Move? )null }));
        await host.SendAsync(MessageType.StartGame);
        await host.SendAsync(MessageType.Ready, 1);
        await WaitUntilAsync(() => errors == 2 && host.Snapshot!.People[0].Ready);
        Assert.IsNull(host.Snapshot!.Game);
    }

    [TestMethod]
    public async Task ReservedHostSeat_RequiresKeyAndUniqueName()
    {
        await using var server = new GameServer();
        await using var guest = new GameClient("127.0.0.1", server.Port, server.Pin, "луна", 0);
        await Assert.ThrowsExactlyAsync<IOException>(() => guest.ConnectAsync());
        await using var host = new GameClient("127.0.0.1", server.Port, server.Pin, "Луна", 0, server.HostKey);
        await host.ConnectAsync();
        await Assert.ThrowsExactlyAsync<IOException>(() => guest.ConnectAsync());
        Assert.AreEqual(1, host.Snapshot!.People.Length);
    }
}

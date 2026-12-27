using System.Net.Sockets;
using DotAndGame.Core;
using DotAndGame.Protocol;
using DotAndGame.Server;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Tests.Server;

[TestClass]
public class ReservationTests
{
    [TestMethod]
    public void ExpiredGuestSeatIsReleasedBeforeNextClockTick()
    {
        long now = 100;
        var lobby = new Lobby(39740, null, () => now);
        using var hostSocket = new TcpClient();
        using var guestSocket = new TcpClient();
        using var replacementSocket = new TcpClient();
        var host = new ClientSession(hostSocket);
        var guest = new ClientSession(guestSocket);
        var replacement = new ClientSession(replacementSocket);

        NetworkMessage Join(string name, string? key = null)
        {
            return NetworkMessage.Create(MessageType.Join, new JoinMessage(name, 0, key, CardCatalog.Fingerprint));
        }

        lobby.Handle(host, Join("Хост", lobby.HostKey));
        lobby.Handle(guest, Join("Гость"));
        Assert.AreEqual(2, lobby.Advertisement!.Count);
        lobby.Handle(guest, null);

        var leave = NetworkMessage.Create(MessageType.LeaveLobby, new LobbyMessage(Guid.NewGuid()));
        now += 119999;
        lobby.Handle(replacement, Join("Гость"));
        lobby.Handle(replacement, leave);
        Assert.AreEqual(2, lobby.Advertisement!.Count);

        // Ровно по завершении 120 секунд — даже если Tick ещё не вызван.
        now++;
        lobby.Handle(replacement, Join("Гость"));
        lobby.Handle(replacement, leave);
        Assert.AreEqual(1, lobby.Advertisement!.Count);
    }
}

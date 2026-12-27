using Microsoft.VisualStudio.TestTools.UnitTesting;
using DotAndGame.Protocol;

namespace DotAndGame.Tests.Protocol;

[TestClass]
public class MessageConnectionTests
{
    private class Split : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => base.ReadAsync(buffer[..1], cancellationToken);
    }

    [TestMethod]
    public async Task Connection_FragmentedConcurrent_RoundTrip()
    {
        using var buffer = new Split();
        var wire = new MessageConnection(buffer);
        await Task.WhenAll(Enumerable.Range(0, 50).Select(i => Task.Run(() => wire.SendAsync(NetworkMessage.Create(MessageType.Error, new ErrorMessage(i.ToString()))))));
        buffer.Position = 0;
        HashSet<int> seen = [];
        for (int i = 0; i < 50; i++)
        {
            seen.Add(int.Parse((await wire.ReceiveAsync())!.Read<ErrorMessage>().Text));
        }

        Assert.AreEqual(50, seen.Count);
        Assert.IsNull(await wire.ReceiveAsync());
    }

    [TestMethod, DataRow("00000000"), DataRow("FFFFFFFF"), DataRow("00020001")]
    public async Task Connection_InvalidSize_Rejected(string hex)
    {
        using var buffer = new MemoryStream(Convert.FromHexString(hex));
        var connection = new MessageConnection(buffer);
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => connection.ReceiveAsync());
    }


    [TestMethod]
    public async Task Connection_MalformedAndVersion_Rejected()
    {
        var malformed = new MessageConnection(new MemoryStream(Convert.FromHexString("000000017B")));
        await Assert.ThrowsExactlyAsync<System.Text.Json.JsonException>(() => malformed.ReceiveAsync());
        using var s = new MemoryStream();
        var wire = new MessageConnection(s);
        await wire.SendAsync(NetworkMessage.Create(MessageType.Error, new ErrorMessage("version")) with { Version = NetworkMessage.CurrentVersion + 1 });
        s.Position = 0;
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => wire.ReceiveAsync());
        s.Position = 0;
        await Assert.ThrowsAsync<OperationCanceledException>(() => wire.ReceiveAsync(new CancellationToken(true)));
    }

    [TestMethod]
    public async Task Connection_IncompletePayload_Throws()
    {
        var wire = new MessageConnection(new MemoryStream(Convert.FromHexString("000000037B7D")));
        await Assert.ThrowsExactlyAsync<EndOfStreamException>(() => wire.ReceiveAsync());
    }

    [TestMethod]
    public async Task PartialHeader_Throws()
    {
        using var buffer = new MemoryStream(new byte[2]);
        var connection = new MessageConnection(buffer);
        await Assert.ThrowsExactlyAsync<EndOfStreamException>(() => connection.ReceiveAsync());
    }

    [TestMethod]
    public async Task PayloadSize_Utf8BigEndianAndLimit()
    {
        using var buffer = new MemoryStream();
        var connection = new MessageConnection(buffer);
        await connection.SendAsync(NetworkMessage.Create(MessageType.Error, new ErrorMessage("Привет")));
        var bytes = buffer.ToArray();
        Assert.AreEqual(bytes.Length - 4, System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes));
        var large = NetworkMessage.Create(MessageType.Error, new ErrorMessage(new string ('x', MessageConnection.MaxMessageSize)));
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => connection.SendAsync(large));
        Assert.AreEqual((long)bytes.Length, buffer.Length);
    }

    [TestMethod]
    public async Task UnknownType_Throws()
    {
        using var stream = new MemoryStream();
        var connection = new MessageConnection(stream);
        await connection.SendAsync(NetworkMessage.Create((MessageType)999, new ErrorMessage("x")));
        stream.Position = 0;
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => connection.ReceiveAsync());
    }
}

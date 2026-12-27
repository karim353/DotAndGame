using System.Buffers.Binary;
using System.Text.Json;

namespace DotAndGame.Protocol;

// Поток принадлежит вызывающему коду. У одного соединения только один читатель.
public sealed class MessageConnection
{
    public const int MaxMessageSize = 128 * 1024;
    private readonly Stream _stream;
    private readonly SemaphoreSlim _sendLock = new(1, 1);

    public MessageConnection(Stream stream)
    {
        _stream = stream;
    }

    public async Task SendAsync(NetworkMessage message, CancellationToken token = default)
    {
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(message);
        ValidateSize(body.Length);
        byte[] prefix = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(prefix, body.Length);
        await _sendLock.WaitAsync(token);
        try
        {
            await _stream.WriteAsync(prefix, token);
            await _stream.WriteAsync(body, token);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public async Task<NetworkMessage?> ReceiveAsync(CancellationToken token = default)
    {
        byte[] prefix = new byte[4];
        int received = await _stream.ReadAsync(prefix, token);
        if (received == 0)
        {
            return null;
        }

        // После первого байта EOF означает оборванный кадр.
        await _stream.ReadExactlyAsync(prefix.AsMemory(received), token);
        int size = BinaryPrimitives.ReadInt32BigEndian(prefix);
        ValidateSize(size);
        byte[] body = new byte[size];
        await _stream.ReadExactlyAsync(body, token);
        var message = JsonSerializer.Deserialize<NetworkMessage>(body);
        if (message == null || message.Version != NetworkMessage.CurrentVersion || !Enum.IsDefined(message.Type))
        {
            throw new InvalidDataException("Неверная версия или тип сообщения");
        }

        if (message.Payload.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException("Ожидался JSON-объект");
        }

        return message;
    }

    private static void ValidateSize(int size)
    {
        if (size <= 0 || size > MaxMessageSize)
        {
            throw new InvalidDataException("Ошибка длины кадра");
        }
    }
}

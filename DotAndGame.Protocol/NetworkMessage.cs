using System.Text.Json;
using System.Text.Json.Serialization;

namespace DotAndGame.Protocol;

public record NetworkMessage(MessageType Type, JsonElement Payload)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };
    public const int CurrentVersion = 3;
    [JsonRequired]
    public int Version { get; init; } = CurrentVersion;

    public static NetworkMessage Create<T>(MessageType type, T payload)
    {
        return new NetworkMessage(type, JsonSerializer.SerializeToElement(payload));
    }

    public T Read<T>()
        where T : class
    {
        return Payload.Deserialize<T>(Options) ?? throw new JsonException("Отсутствуют данные сообщения");
    }
}

namespace DotAndGame.Protocol;

public record ReconnectMessage(Guid Session, string Secret, string? CatalogHash);

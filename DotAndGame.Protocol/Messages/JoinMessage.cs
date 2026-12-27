namespace DotAndGame.Protocol;

public record JoinMessage(string Name, int Avatar, string? HostKey, string? CatalogHash);

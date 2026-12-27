namespace DotAndGame.Protocol;

public record WelcomeMessage(Guid Session, string Secret, string CatalogHash);

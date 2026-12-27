namespace DotAndGame.Protocol;

public record PlayCardMessage(Guid Id, long Revision, int Card, int Target);

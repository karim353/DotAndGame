using DotAndGame.Core;

namespace DotAndGame.Protocol;

public record MoveMessage(Guid Id, long Revision, Move Move);

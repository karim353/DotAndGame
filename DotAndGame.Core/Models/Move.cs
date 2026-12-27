namespace DotAndGame.Core;

public record Move(MoveType Type, int Card = -1, int Target = -1);

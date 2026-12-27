namespace DotAndGame.Core;

public record GameEvent(int Index, int Player, string Kind, string Text, int Card = -1);

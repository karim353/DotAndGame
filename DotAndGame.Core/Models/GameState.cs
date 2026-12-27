namespace DotAndGame.Core;

public record GameState(int Turn, int Round, int Actor, GamePhase Phase, string Hint, int Actions, int Deck,
    int[] Nursery, int[] Discard, int[] Stack, PlayerView[] Players,
    int[] Hand, Move[] Legal, int? Winner, GameEvent[] Log);

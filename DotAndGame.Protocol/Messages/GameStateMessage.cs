using DotAndGame.Core;

namespace DotAndGame.Protocol;

public record GameStateMessage(long Revision, int Me, PlayerInfo[] People, int Timer, int Seconds, bool Paused,
    GameState? Game);

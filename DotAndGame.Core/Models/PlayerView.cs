namespace DotAndGame.Core;

public record PlayerView(int Count, int[] Stable, Score Progress, int Limit, bool Shielded, bool Frozen);

using static DotAndGame.Core.Effect;

namespace DotAndGame.Core;

internal sealed class Player
{
    public List<int> Hand { get; set; } = [];
    public List<int> Stable { get; } = [];
    public bool Frozen { get; set; }
    public bool Shielded { get; set; }

    public int Count(Effect e) => Stable.Count(c => CardCatalog.Get(c).Effects.Contains(e));

    public bool Has(Effect e) => Count(e) > 0;
    public int Limit => Math.Max(1, 7 + 2 * (Count(Pocket) - Count(Small)));

    public PlayerView View(bool empty = false) => new(Hand.Count, [..Stable],
        UnicornRules.Describe(this, empty),
        Limit, Shielded, Frozen);
}

namespace DotAndGame.Core;

internal static class UnicornRules
{
    internal const string Revision = "seven-unicorns/1";
    private const int Goal = 7;

    private static (int Count, int Letters) CountStable(Player player)
    {
        bool fog = player.Has(Effect.Fog);
        int count = 0, letters = 0;
        foreach (int id in player.Stable)
        {
            var card = CardCatalog.Get(id);
            if (card.IsAdultUnicorn || card.Kind == CardType.Малыш && !fog)
            {
                count++;
                letters += card.Name.Count(char.IsLetter);
            }
        }
        return (count, letters);
    }

    internal static Score Describe(Player player, bool empty)
    {
        var (count, letters) = CountStable(player);
        string caption = $"Единороги {count}/{Goal}";
        return new(count, Goal, empty ? $"{caption} · букв {letters}" : caption);
    }

    internal static int? Evaluate(Player[] players, bool empty)
    {
        var scores = players.Select(CountStable).ToArray();
        int winner = Array.FindIndex(scores, s => s.Count >= Goal);
        if (winner >= 0)
        {
            return winner;
        }
        if (!empty)
        {
            return null;
        }

        var best = scores.Max();
        return scores.Count(s => s == best) == 1 ? Array.IndexOf(scores, best) : -1;
    }
}

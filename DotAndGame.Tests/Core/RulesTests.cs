using Microsoft.VisualStudio.TestTools.UnitTesting;
using DotAndGame.Core;
using DotAndGame.Client;

namespace DotAndGame.Tests.Core;

[TestClass]
public class RulesTests
{
    private static void Check(GameEngine m)
    {
        var all = m.Players.SelectMany(x => x.Hand.Concat(x.Stable)).Concat(m.Deck).Concat(m.DiscardPile).Concat(m.Nursery).Concat(m.Stack).ToArray();
        Assert.AreEqual(CardCatalog.Count, all.Length);
        Assert.AreEqual(all.Length, all.Distinct().Count());
        Assert.IsTrue(m.Deck.Concat(m.DiscardPile).Concat(m.Players.SelectMany(p => p.Hand)).All(c => CardCatalog.Get(c).Kind != CardType.Малыш));
        Assert.IsTrue(m.Nursery.All(c => CardCatalog.Get(c).Kind == CardType.Малыш));
        if (m.Winner == null)
        {
            Assert.IsTrue(m.View(m.Actor).Legal.Length > 0);
            Assert.AreEqual(0, m.View((m.Actor + 1) % 4).Legal.Length);
        }
    }

    [TestMethod]
    public void Deal_IllegalMove_DoesNotMutate()
    {
        var m = TestMatch.Start(11);
        Assert.IsTrue(m.Players.All(x => x.Hand.Count == 5 && x.Stable.Count == 1));
        Assert.IsFalse(m.Apply(m.Actor, new(MoveType.PlayCard, 200)));
        Assert.IsFalse(m.Apply((m.Actor + 1) % 4, new(MoveType.DrawCard)));
        Check(m);
    }

    public static IEnumerable<object[]> Seeds =>
        Enumerable.Range(0, 200).Select(i => new object[] { i });

    [TestMethod, DynamicData(nameof(Seeds))]
    public void Automated_ConservesAndTerminates(int seed)
    {
        var m = new GameEngine(seed);
        var random = new Random(seed);
        for (int i = 0; i < 1500 && m.Winner == null; i++)
        {
            Check(m);
            int p = m.Actor;
            var b = m.View(p);
            var move = seed % 2 == 0 ? Bot.Choose(b, p) : b.Legal[random.Next(b.Legal.Length)];
            Assert.IsTrue(m.Apply(p, move));
        }

        Check(m);
        Assert.IsNotNull(m.Winner, $"seed {seed}");
    }

    [TestMethod]
    public void End_EmptyDeckAndTie_AllLose()
    {
        var m = TestMatch.Start(1, "Искра", "Север", "Нимфа", "Лучик");
        m.DiscardPile.AddRange(m.Deck);
        m.Deck.Clear();
        Assert.IsTrue(m.Finished());
        Assert.AreEqual(-1, m.Winner);
        Assert.AreEqual("Все проиграли", m.View(0).Hint);
        Check(m);
    }

    [TestMethod]
    public void End_SixIsNotEnough_SeventhWins()
    {
        var m = TestMatch.Start(1);
        for (int count = 2; count <= 7; count++)
        {
            m.Players[0].Stable.Add(m.Nursery[0]);
            m.Nursery.RemoveAt(0);
            Assert.AreEqual(count == 7, m.Finished());
        }

        Assert.AreEqual(0, m.Winner);
        Check(m);
    }

    [TestMethod]
    public void Counter_Twice_RestoresOriginal()
    {
        var m = TestMatch.Start(10);
        int p = m.Actor;
        m.Apply(p, new(MoveType.DrawCard));
        var move = m.View(p).Legal.First(x => x.Type == MoveType.PlayCard);
        foreach (var player in m.Players)
        {
            var c = m.Deck.First(x => CardCatalog.Get(x).Kind == CardType.Быстроножка);
            m.Deck.Remove(c);
            player.Hand.Add(c);
        }

        m.Apply(p, move);
        for (int i = 0; i < 2; i++)
        {
            m.Apply(m.Actor, m.View(m.Actor).Legal.First(x => x.Type == MoveType.CounterCard));
        }

        while (m.View(p).Phase == GamePhase.Ответ)
        {
            Assert.IsTrue(m.Apply(m.Actor, new(MoveType.PassReaction)));
        }

        Assert.IsTrue(m.View(p).Log.Any(x => x.Card == move.Card && x.Kind is "Enter" or "Magic"));
        Check(m);
    }
}

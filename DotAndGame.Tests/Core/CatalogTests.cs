using DotAndGame.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Tests.Core;

[TestClass]
public class CatalogTests
{
    public static IEnumerable<object[]> Definitions => CardCatalog.All.Select(d => new object[] { d.Id });

    [TestMethod, DynamicData(nameof(Definitions))]
    public void Card_ResolvesInPreparedRoom(int id)
    {
        var definition = CardCatalog.All[id];
        Assert.AreEqual(definition.Copies, Enumerable.Range(0, CardCatalog.Count).Count(c => CardCatalog.Get(c).Id == id));
        if (definition.Kind == CardType.Малыш)
        {
            var setup = new GameEngine(100);
            var choice = setup.View(0).Legal.Single(m => CardCatalog.Get(m.Card).Id == id);
            Assert.IsTrue(setup.Apply(0, choice));
            Assert.IsFalse(setup.Nursery.Contains(choice.Card));
            Assert.AreEqual(1, setup.Players[0].View().Progress.Value);
            Assert.AreEqual(choice.Card, setup.Players[0].Stable.Single());
            return;
        }

        var match = TestMatch.Start(100);
        int p = match.Actor, other = (p + 1) % 4;
        var me = match.Players[p];
        var rival = match.Players[other];
        foreach (var seat in match.Players)
        {
            match.Deck.AddRange(seat.Hand);
            seat.Hand.Clear();
        }

        int Take(int index)
        {
            int c = match.Deck.First(c => CardCatalog.Get(c).Id == index);
            match.Deck.Remove(c);
            return c;
        }

        var card = Take(id);
        var penalty = Take(42);
        var spell = Take(26);
        var unicorn = Take(5);
        var firstBaby = match.Players.First(x => x != me).Stable[0];
        me.Stable.Add(penalty);
        match.DiscardPile.AddRange([spell, unicorn]);
        rival.Hand.Add(Take(6));
        match.Deck.Add(Take(7));
        if (id == 46)
        {
            rival.Hand.Add(card);
            me.Hand.Add(Take(4));
        }
        else
        {
            me.Hand.Add(card);
        }

        void Execute(MoveType type, int c = -1, int target = -1) => Assert.IsTrue(match.Apply(match.Actor, new(type, c, target)), definition.Name + " " + type);
        Execute(MoveType.DrawCard);
        var played = me.Hand[0];
        Execute(MoveType.PlayCard, played, p);
        if (id == 46)
        {
            Execute(MoveType.CounterCard, card);
        }

        for (int i = 0; i < 15 && match.View(p).Phase is GamePhase.Выбор or GamePhase.Цель or GamePhase.Ответ; i++)
        {
            var options = match.View(match.Actor).Legal;
            var move = options.FirstOrDefault(x => x.Type is MoveType.Accept or MoveType.PassReaction) ?? options.First();
            Assert.IsTrue(match.Apply(match.Actor, move));
        }

        Assert.IsTrue(match.View(p).Phase is GamePhase.Действие or GamePhase.Завершение);
        if (definition.Kind is CardType.Заклинание or CardType.Быстроножка)
        {
            Assert.IsTrue(match.DiscardPile.Contains(card));
        }
        else if (id != 13)
        {
            Assert.IsTrue(me.Stable.Contains(card));
        }

        switch (id)
        {
            case 4:
            case 22:
            case 31:
                Assert.AreEqual(id == 31 ? 3 : 2, me.Hand.Count);
                break;
            case 6:
                Assert.IsFalse(me.Stable.Contains(penalty));
                break;
            case 7:
            case 24:
            case 32:
                Assert.AreEqual(1, match.View(p).Actions);
                break;
            case 8:
            case 27:
                Assert.IsTrue(me.Stable.Contains(firstBaby));
                Assert.AreEqual(id == 27 ? 10 : 9, match.Nursery.Count);
                break;
            case 9:
            case 26:
                Assert.AreEqual(10, match.Nursery.Count);
                break;
            case 10:
                Assert.AreEqual(3, me.View().Progress.Value);
                break;
            case 11:
                Assert.AreEqual(2, me.Hand.Count);
                break;
            case 12:
                Assert.IsTrue(me.Hand.Contains(spell));
                break;
            case 13:
            case 25:
                Assert.IsFalse(me.Stable.Any(c => CardCatalog.Get(c).Id == p));
                break;
            case 14:
                Assert.AreEqual(8, match.Nursery.Count);
                break;
            case 15:
                Assert.AreEqual(0, me.Hand.Count);
                Assert.AreEqual(10, match.Nursery.Count);
                break;
            case 16:
                Assert.AreEqual(2, me.Hand.Count);
                break;
            case 17:
                Assert.IsTrue(match.Players.Any(x => x.Frozen));
                break;
            case 18:
            case 29:
                Assert.IsTrue(me.Stable.Contains(unicorn));
                break;
            case 23:
            case 33:
                Assert.IsTrue(match.Players.Any(x => x != me && x.Hand.Any(c => CardCatalog.Get(c).Id == 7)));
                break;
            case 28:
                Assert.AreEqual(11, match.Nursery.Count);
                break;
            case 30:
                Assert.AreEqual(3, me.Hand.Count);
                break;
            case 34:
                Assert.AreEqual(0, rival.Hand.Count);
                break;
            case 35:
                Assert.IsTrue(me.Shielded);
                break;
            case 38:
                Assert.AreEqual(7, me.Limit);
                break;
            case 42:
                Assert.AreEqual(3, me.Limit);
                break;
            case 44:
                Assert.AreEqual(0, me.View().Progress.Value);
                break;
            case >= 56 and <= 59:
                Assert.AreEqual(CardType.Обычный, definition.Kind);
                Assert.AreEqual(Effect.None, definition.Effects.Single());
                Assert.AreEqual(2, me.View().Progress.Value);
                break;
            case 46:
                Assert.IsTrue(match.DiscardPile.Contains(played));
                break;
        }
    }
}

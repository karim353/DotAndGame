using DotAndGame.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Tests.Core;

[TestClass]
public class RuleRegressionTests
{
    [TestMethod, DataRow(0), DataRow(1), DataRow(2)]
    public void ReturnTicket_AllowsUpToTwoReturns(int count)
    {
        var game = TestMatch.Start(20);
        int player = game.Actor;

        // У соперников нет ответов: проверяем только эффект выбранной карты.
        foreach (var seat in game.Players)
        {
            game.Deck.AddRange(seat.Hand);
            seat.Hand.Clear();
        }

        int ticket = game.Deck.First(card => CardCatalog.Get(card).Id == 28);
        game.Deck.Remove(ticket);
        game.Players[player].Hand.Add(ticket);

        Assert.IsTrue(game.Apply(player, new Move(MoveType.DrawCard)));
        Assert.IsTrue(game.Apply(player, new Move(MoveType.PlayCard, ticket, player)));

        for (int i = 0; i < count; i++)
        {
            Assert.IsTrue(game.Apply(player, new Move(MoveType.Accept)));
            Move target = game.View(player).Legal.First(move => move.Type == MoveType.SelectCard);
            Assert.IsTrue(game.Apply(player, target));
        }

        if (count < 2)
        {
            Assert.IsTrue(game.Apply(player, new Move(MoveType.Skip)));
        }

        Assert.AreEqual(9 + count, game.Nursery.Count);
        Assert.IsTrue(game.DiscardPile.Contains(ticket));
        Assert.AreEqual(GamePhase.Завершение, game.View(player).Phase);
    }

    [TestMethod]
    public void EmptyDeck_StopsAnEffectChain()
    {
        var game = TestMatch.Start(20);
        int player = game.Actor;
        foreach (var seat in game.Players)
        {
            game.Deck.AddRange(seat.Hand);
            seat.Hand.Clear();
        }

        int spell = game.Deck.First(card => CardCatalog.Get(card).Id == 30);
        game.Deck.Remove(spell);
        game.Players[player].Hand.Add(spell);
        Assert.IsTrue(game.Apply(player, new Move(MoveType.DrawCard)));

        // Один добор возможен, второй уже нет. «Цветной сон» не должен
        // переходить к сбросу после невозможного добора.
        int lastCard = game.Deck[^1];
        game.DiscardPile.AddRange(game.Deck.Take(game.Deck.Count - 1));
        game.Deck.Clear();
        game.Deck.Add(lastCard);

        Assert.IsTrue(game.Apply(player, new Move(MoveType.PlayCard, spell, player)));
        Assert.AreEqual(0, game.Deck.Count);
        Assert.AreEqual(2, game.Players[player].Hand.Count);
        Assert.IsNotNull(game.Winner);
        Assert.AreEqual(GamePhase.Итог, game.View(player).Phase);
    }

    [TestMethod]
    public void InvalidMoveAndViewer_AreRejected()
    {
        var game = TestMatch.Start(1);
        Assert.IsFalse(game.Apply(game.Actor, null));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => game.View(-1));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => game.View(4));
        Assert.IsTrue(game.Apply(game.Actor, new Move(MoveType.DrawCard)));
    }
}

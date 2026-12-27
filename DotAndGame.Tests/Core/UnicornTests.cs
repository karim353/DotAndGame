using DotAndGame.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Tests.Core;

[TestClass]
public class UnicornTests
{
    [TestMethod]
    public void Deal_PersonalHandsAndFourDistinctChoices()
    {
        var game = new GameEngine(14);
        Assert.AreEqual(7, Enum.GetValues<CardType>().Length);
        Assert.AreEqual(114, CardCatalog.MainCount);
        Assert.AreEqual(13, CardCatalog.NurseryCount);
        Assert.AreEqual(127, CardCatalog.Count);
        Assert.AreEqual(7, CardCatalog.All.Select(d => d.Kind).Distinct().Count());
        Assert.AreEqual(60, CardCatalog.All.Select(d => d.Id).Distinct().Count());
        Assert.IsTrue(CardCatalog.All.All(d => d.Copies > 0));
        Assert.AreEqual(20, GameEngine.Seats.SelectMany(i => game.View(i).Hand).Distinct().Count());

        for (int i = 0; i < 4; i++)
        {
            var state = game.View(i);
            Assert.AreEqual(0, state.Round);
            Assert.AreEqual(i, state.Actor);
            Assert.AreEqual(5, state.Hand.Length);
            Assert.AreEqual(13 - i, state.Legal.Length);
            Assert.IsTrue(state.Hand.All(id => CardCatalog.Get(id).Kind != CardType.Малыш));
            Assert.IsTrue(state.Legal.All(m => m.Type == MoveType.SelectCard && state.Nursery.Contains(m.Card)));
            Assert.IsFalse(game.Apply(i, new(MoveType.DrawCard)));
            Assert.IsFalse(game.Apply((i + 1) % 4, state.Legal[0]));
            Assert.IsTrue(game.Apply(i, state.Legal[0]));
            Assert.IsFalse(game.Apply(game.Actor, state.Legal[0]));
        }

        var first = game.View(game.Actor);
        Assert.AreEqual(GamePhase.Добор, first.Phase);
        Assert.AreEqual(1, first.Round);
        Assert.AreEqual(94, first.Deck);
        Assert.AreEqual(9, first.Nursery.Length);
        Assert.IsTrue(first.Players.All(p => p.Stable.Length == 1 && p.Progress is { Value: 1, Goal: 7 }));
    }

    // Собираем позицию из настоящих экземпляров. Все карты с рук возвращаются в колоду.
    private static GameEngine Prepared(params string[] starters)
    {
        var game = TestMatch.Start(14, starters);
        foreach (int i in GameEngine.Seats)
        {
            game.Deck.AddRange(game.Players[i].Hand);
            game.Players[i].Hand.Clear();
        }
        return game;
    }

    private static int Take(GameEngine game, string name)
    {
        int id = game.Deck.First(c => CardCatalog.Get(c).Name == name);
        game.Deck.Remove(id);
        return id;
    }

    private static int Play(GameEngine game, string name)
    {
        int actor = game.Actor;
        int card = Take(game, name);
        game.Players[actor].Hand.Add(card);
        Assert.IsTrue(game.Apply(actor, new(MoveType.DrawCard)));
        Assert.IsTrue(game.Apply(actor, new(MoveType.PlayCard, card, actor)));
        return card;
    }

    [TestMethod, DataRow("Алый занавес"), DataRow("Леди Руж"), DataRow("Сирин")]
    public void Protection_ExcludesGuardedAndShieldedUnicorns(string name)
    {
        var game = Prepared();
        int me = game.Actor;
        var guarded = game.Players[(me + 1) % 4];
        guarded.Stable.Add(Take(game, "Бархатный плащ"));
        var shielded = game.Players[(me + 2) % 4];
        shielded.Shielded = true;
        var other = game.Players[(me + 3) % 4];
        other.Stable.Add(Take(game, "Индиго"));
        Play(game, name);
        var choices = game.View(me).Legal.Select(m => m.Card).ToArray();
        Assert.IsFalse(choices.Contains(guarded.Stable[0]));
        Assert.IsFalse(choices.Contains(shielded.Stable[0]));
        Assert.IsFalse(choices.Contains(other.Stable[1]));
        Assert.IsTrue(choices.Contains(other.Stable[0]));
        Assert.AreEqual(name == "Алый занавес", choices.Contains(guarded.Stable[1]));
    }

    [TestMethod, DataRow("Сумерки"), DataRow("Тихий час")]
    public void Silence_OrMute_PreventsCounter(string modifier)
    {
        var game = Prepared();
        int me = game.Actor;
        int other = (me + 1) % 4;
        game.Players[other].Hand.Add(Take(game, "Антракт"));
        game.Players[modifier == "Тихий час" ? other : me].Stable.Add(Take(game, modifier));
        int card = Play(game, "Сапфир");
        Assert.IsTrue(game.Players[me].Stable.Contains(card));
        Assert.AreEqual(1, game.Players[other].Hand.Count);
    }

    [TestMethod]
    public void SeventhUnicorn_WinsBeforeEntryAbility()
    {
        var game = Prepared();
        int me = game.Actor;
        foreach (var name in new[] { "Янтарь", "Опал", "Жемчужина", "Сапфир", "Индиго", "Золотой пропуск" })
        {
            game.Players[me].Stable.Add(Take(game, name));
        }
        Assert.AreEqual(6, game.View(me).Players[me].Progress.Value);
        Assert.IsFalse(game.Finished());

        Play(game, "Лунный барон");
        var result = game.View(me);
        Assert.AreEqual(me, result.Winner);
        Assert.AreEqual(7, result.Players[me].Progress.Value);
        Assert.AreEqual(GamePhase.Итог, result.Phase);
        Assert.AreEqual(0, result.Legal.Length);
    }

    [TestMethod]
    public void Baron_OnlyOffersBasicUnicornsAndPutsOneIntoStable()
    {
        var game = Prepared();
        int me = game.Actor;
        Play(game, "Лунный барон");
        var choice = game.View(me);
        Assert.IsTrue(choice.Legal.Length > 0);
        Assert.IsTrue(choice.Legal.All(m => CardCatalog.Get(m.Card).Kind == CardType.Обычный));
        Assert.AreEqual(0, game.View((me + 1) % 4).Legal.Length);
        var selected = choice.Legal[0];
        Assert.IsTrue(game.Apply(me, selected));
        var after = game.View(me);
        Assert.AreEqual(3, after.Players[me].Progress.Value);
        Assert.AreEqual(choice.Deck - 1, after.Deck);
        Assert.IsTrue(after.Players[me].Stable.Contains(selected.Card));
        Assert.AreEqual(GamePhase.Завершение, after.Phase);
    }

    [TestMethod]
    public void Spell_WaitsForChoiceAndBabyGoesToNursery()
    {
        var game = Prepared();
        int me = game.Actor;
        int spell = Play(game, "Алый занавес");
        Assert.IsFalse(game.DiscardPile.Contains(spell));
        Assert.AreEqual(spell, game.Stack.Single());
        var choice = game.View(me).Legal[0];
        Assert.IsTrue(game.Apply(me, choice));
        Assert.IsTrue(game.Nursery.Contains(choice.Card));
        Assert.AreEqual(spell, game.DiscardPile.Single());
        Assert.AreEqual(0, game.Stack.Count);
    }

    [TestMethod, DataRow(1), DataRow(2)]
    public void Reactions_OnlyOddNumberCancels(int replies)
    {
        var game = Prepared();
        int me = game.Actor;
        for (int i = 1; i <= replies; i++)
        {
            game.Players[(me + i) % 4].Hand.Add(Take(game, "Антракт"));
        }
        int card = Play(game, "Сапфир");
        for (int i = 1; i <= replies; i++)
        {
            Assert.AreEqual((me + i) % 4, game.Actor);
            var state = game.View(game.Actor);
            Assert.AreEqual(me, state.Turn);
            Assert.AreEqual(GamePhase.Ответ, state.Phase);
            Assert.IsTrue(game.Apply(game.Actor, state.Legal.Single(m => m.Type == MoveType.CounterCard)));
        }
        Assert.AreEqual(replies == 1, game.DiscardPile.Contains(card));
        Assert.AreEqual(replies == 2, game.Players[me].Stable.Contains(card));
        Assert.AreEqual(GamePhase.Завершение, game.View(me).Phase);
    }

    [TestMethod]
    public void EmptyDeck_BreaksTieByLettersThenEveryoneLoses()
    {
        foreach (string last in new[] { "Нимфа", "Пломбир" })
        {
            var game = Prepared("Искра", "Север", "Росинка", last);
            game.DiscardPile.AddRange(game.Deck.Skip(1));
            game.Deck.RemoveRange(1, game.Deck.Count - 1);
            Assert.IsTrue(game.Apply(game.Actor, new(MoveType.DrawCard)));
            var result = game.View(0);
            Assert.AreEqual(last == "Нимфа" ? 2 : -1, result.Winner);
            Assert.AreEqual(last == "Нимфа" ? "Победа" : "Все проиграли", result.Hint);
            Assert.IsTrue(result.Players[2].Progress.Caption.Contains("букв 7"));
        }
    }

    [TestMethod]
    public void LastDrawDuringSpell_EndsWithoutDemandingDiscard()
    {
        var game = Prepared();
        int me = game.Actor;
        int spell = Take(game, "Цветной сон");
        game.Players[me].Hand.Add(spell);
        game.DiscardPile.AddRange(game.Deck.Skip(2));
        game.Deck.RemoveRange(2, game.Deck.Count - 2);
        Assert.IsTrue(game.Apply(me, new(MoveType.DrawCard)));
        Assert.IsTrue(game.Apply(me, new(MoveType.PlayCard, spell, me)));
        Assert.AreEqual(GamePhase.Итог, game.View(me).Phase);
        Assert.AreEqual(2, game.View(me).Hand.Length);
        Assert.AreEqual(0, game.Stack.Count);
        Assert.AreEqual(spell, game.DiscardPile.Last());
    }
}

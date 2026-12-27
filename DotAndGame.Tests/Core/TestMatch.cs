using DotAndGame.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Tests.Core;

internal static class TestMatch
{
    // Завершаем выбор малышей через те же ходы, которые отправляет клиент.
    public static GameEngine Start(int seed, params string[] starters)
    {
        var game = new GameEngine(seed);
        foreach (int i in GameEngine.Seats)
        {
            var moves = game.View(i).Legal;
            Move choice = starters.Length == 0 ? moves[0] : moves.Single(m => CardCatalog.Get(m.Card).Name == starters[i]);
            Assert.IsTrue(game.Apply(i, choice));
        }
        return game;
    }
}

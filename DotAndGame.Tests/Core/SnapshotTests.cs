using DotAndGame.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Tests.Core;

[TestClass]
public class SnapshotTests
{
    [TestMethod]
    public void View_ChangingArraysDoesNotChangeEngine()
    {
        var game = TestMatch.Start(14);
        var view = game.View(game.Actor);
        int card = view.Hand[0];
        int baby = view.Players[0].Stable[0];
        view.Hand[0] = -1;
        view.Players[0].Stable[0] = -1;
        view.Legal[0] = new Move(MoveType.EndTurn);
        var next = game.View(game.Actor);
        Assert.AreEqual(card, next.Hand[0]);
        Assert.AreEqual(baby, next.Players[0].Stable[0]);
        Assert.AreEqual(MoveType.DrawCard, next.Legal[0].Type);
    }
}

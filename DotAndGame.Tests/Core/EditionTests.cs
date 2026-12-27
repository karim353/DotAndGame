using DotAndGame.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace DotAndGame.Tests.Core;

[TestClass]
public class EditionTests
{
    [TestMethod]
    public void Fingerprint_TracksOrderMultiplicityAndRuleChanges()
    {
        var a = new CardDefinition(0, "A", CardType.Заклинание, 2, "A", Effect.Draw);
        var b = new CardDefinition(1, "B", CardType.Заклинание, 1, "B", Effect.Discard);
        var expected = CardCatalog.ComputeFingerprint([a, b], "v1");
        Assert.AreEqual(expected, CardCatalog.ComputeFingerprint([a, b], "v1"));
        Assert.AreNotEqual(expected, CardCatalog.ComputeFingerprint([b, a], "v1"));
        Assert.AreNotEqual(expected, CardCatalog.ComputeFingerprint([a with { Copies = 1 }, b], "v1"));
        Assert.AreNotEqual(expected, CardCatalog.ComputeFingerprint([a with { Effects = [Effect.Discard] }, b], "v1"));
        Assert.AreNotEqual(expected, CardCatalog.ComputeFingerprint([a with { Name = "C" }, b], "v1"));
        Assert.AreNotEqual(expected, CardCatalog.ComputeFingerprint([a, b], "v2"));
    }

    [TestMethod]
    public void Catalog_EffectsCannotBeChangedAfterHandshake()
    {
        var definition = CardCatalog.All.Single(d => d.Name == "Лунный барон");
        var copy = definition.Effects.SetItem(0, Effect.None);
        Assert.AreEqual(Effect.None, copy[0]);
        Assert.AreEqual(Effect.RecruitBasic, definition.Effects[0]);
        Assert.AreEqual(CardCatalog.Fingerprint, CardCatalog.ComputeFingerprint(CardCatalog.All, UnicornRules.Revision));
    }

    [TestMethod]
    public void Inventory_SumsPhysicalCopiesAcrossZones()
    {
        var actual = Enumerable.Range(0, CardCatalog.Count).Select(CardCatalog.Get).ToArray();
        Assert.AreEqual(actual.Length, CardCatalog.NurseryCount + CardCatalog.MainCount);
        Assert.AreEqual(actual.Count(x => x.Kind == CardType.Малыш), CardCatalog.NurseryCount);
        Assert.AreEqual(CardCatalog.All.Count, CardCatalog.All.Select(x => x.Id).Distinct().Count());
        Assert.IsTrue(CardCatalog.All.All(d => d.Copies > 0));
        Assert.AreEqual(CardCatalog.All.Sum(x => x.Copies), actual.Length);
    }
}

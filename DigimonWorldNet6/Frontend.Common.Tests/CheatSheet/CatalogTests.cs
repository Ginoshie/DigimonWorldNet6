using Shared.Constants;
using DigimonWorld.Frontend.Common.CheatSheet;
using NUnit.Framework;
using Shouldly;

namespace Frontend.Common.Tests.CheatSheet;

[TestFixture]
public sealed class CatalogTests
{
    [Test]
    public void InventoryItems_ShouldHaveUniqueIdsAndNames_AndStartWithNone()
    {
        // Act & Assert
        InventoryItemCatalog.Items.Select(item => item.Id).ShouldBeUnique();
        InventoryItemCatalog.Items.Select(item => item.Name).ShouldBeUnique();
        InventoryItemCatalog.Items.ShouldAllBe(item => item.Id >= 0 && item.Id <= 255 && item.Name.Trim() == item.Name && item.Name != string.Empty);
        InventoryItemCatalog.Items[0].Id.ShouldBe(255);
    }

    [Test]
    public void EvolveTargets_ShouldHaveUniqueValuesAndNames_AndStartWithNoEvolution()
    {
        // Act & Assert
        EvolveTargetCatalog.Targets.Select(target => target.Value).ShouldBeUnique();
        EvolveTargetCatalog.Targets.Select(target => target.Name).ShouldBeUnique();
        EvolveTargetCatalog.Targets[0].Name.ShouldBe("No Evolution");
        EvolveTargetCatalog.Targets.Skip(1).Select(target => target.Name).ShouldBeInOrder(SortDirection.Ascending, StringComparer.Ordinal);
    }

    [Test]
    public void EvolveTargets_ShouldHaveTheIdsOfTheGame_ForDigimonThatCanBeRaised()
    {
        // Arrange: ID 62 is another Digimon in every version of Vice, so it is not in the list.
        Dictionary<int, string> names = DigimonTypes.AllDigimonTypes.Where(digimon => digimon.ByteValue != 62).GroupBy(digimon => (int)digimon.ByteValue).ToDictionary(group => group.Key, group => string.Join(' ', group.Select(digimon => digimon.DigimonName.ToString())).ToUpperInvariant());

        // Act & Assert
        foreach (EvolveTargetOption target in EvolveTargetCatalog.Targets.Where(target => target.Value is > 0 and < 256))
        {
            names[target.Value].Split(' ').ShouldContain(target.Name.ToUpperInvariant());
        }

        EvolveTargetCatalog.Targets.ShouldAllBe(target => target.Name != string.Empty);
    }
}
using System.Globalization;
using DigimonWorld.Frontend.Common.EvolutionTree;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.Common.Tests.EvolutionTree;

[TestFixture]
public sealed class EvolutionTreeLayoutTests
{
    [Test]
    public void Create_ShouldConnectCurrentDigimonToEvolution_WhenThereIsOne()
    {
        // Act
        EvolutionTreeLayout result = EvolutionTreeLayout.Create(DigimonName.Botamon, [DigimonName.Koromon]);

        // Assert
        result.Nodes.ShouldBe([new EvolutionTreeNode(DigimonName.Botamon, 91, 147), new EvolutionTreeNode(DigimonName.Koromon, 251, 147)]);
        result.Connections.ShouldBe([new EvolutionTreeConnection("M 114,170 L 196.28,170 L 232.76,170 L 251,170", "#5ED6D6", "#2A6060")]);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    [TestCase(6)]
    public void Create_ShouldFitCanvasWithOneLinePerEvolution(int count)
    {
        // Act
        EvolutionTreeLayout result = EvolutionTreeLayout.Create(DigimonName.Agumon, Enumerable.Repeat(DigimonName.Greymon, count).ToList());

        // Assert
        result.Nodes.Count.ShouldBe(count + 1);
        result.Nodes.ShouldAllBe(node => node.Y >= 0 && node.Y + EvolutionTreeLayout.NODE_SIZE <= EvolutionTreeLayout.HEIGHT);
        result.Connections.Count.ShouldBe(count);
        result.Connections.Select(connection => connection.Color).ShouldBeUnique();
    }

    [Test]
    [SetCulture("nl-NL")]
    public void Create_ShouldWritePathWithDecimalPoints_WhenCultureUsesCommas()
    {
        // Arrange
        CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator.ShouldBe(",");

        // Act
        EvolutionTreeLayout result = EvolutionTreeLayout.Create(DigimonName.Botamon, [DigimonName.Koromon]);

        // Assert
        result.Connections.Single().PathData.ShouldContain("196.28");
    }

    [Test]
    public void Create_ShouldThrow_WhenThereAreMoreEvolutionsThanTheGameHas()
    {
        // Act
        Action act = () => EvolutionTreeLayout.Create(DigimonName.Agumon, Enumerable.Repeat(DigimonName.Greymon, 7).ToList());

        // Assert
        act.ShouldThrow<ArgumentOutOfRangeException>();
    }

    [Test]
    public void Create_ShouldPutEverythingNextToEachOther_WhenThereAreMoreEvolutions()
    {
        // Act
        EvolutionTreeLayout result = EvolutionTreeLayout.Create(DigimonName.Agumon, [DigimonName.Greymon, DigimonName.Meramon, DigimonName.Birdramon]);

        // Assert: the lines start next to each other around the middle of Agumon, in the order of the evolutions, and end in the middle of their Digimon.
        result.Nodes.Skip(1).Select(node => (node.Digimon, node.X, node.Y)).ShouldBe([(DigimonName.Greymon, 251, 96), (DigimonName.Meramon, 251, 147), (DigimonName.Birdramon, 251, 198)]);
        result.Connections.Select(connection => connection.PathData).ShouldBe(
        [
            "M 114,164 L 166.64,164 L 232.76,119 L 251,119",
            "M 114,170 L 196.28,170 L 232.76,170 L 251,170",
            "M 114,176 L 166.64,176 L 232.76,221 L 251,221"
        ]);
    }
}
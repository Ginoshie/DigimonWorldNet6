using System.Globalization;
using DigimonWorld.Frontend.WPF.Conversion;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Conversion;

[TestFixture]
public sealed class GameFontCanShowConverterTests
{
    [TestCase("C:/games/Digimon World (USA).bin", true)]
    [TestCase("Digimon World [Vice].bin", false)]
    [TestCase("C:\\games", false)]
    [TestCase("Pokémon", false)]
    public void Convert_ShouldTellWhetherTheFontHasTheCharacters_WhenItGetsAText(string text, bool expected)
    {
        // Act
        object result = new GameFontCanShowConverter().Convert(text, typeof(bool), null, CultureInfo.InvariantCulture);

        // Assert
        result.ShouldBe(expected);
    }
}
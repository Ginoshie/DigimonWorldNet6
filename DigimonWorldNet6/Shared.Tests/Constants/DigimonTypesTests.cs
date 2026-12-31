using NUnit.Framework;
using Shared.Constants;
using Shared.Enums;
using Shared.Extensions;
using Shouldly;
using GameVariant = Shared.Enums.GameVariant;

namespace Shared.Tests.Constants;

public class DigimonTypesTests
{
    #region DigimonNameCollections

    private static readonly DigimonName[] _allOriginalDigimonNames =
    [
        DigimonName.Agumon,
        DigimonName.Airdramon,
        DigimonName.Andromon,
        DigimonName.Angemon,
        DigimonName.Bakemon,
        DigimonName.Betamon,
        DigimonName.Birdramon,
        DigimonName.Biyomon,
        DigimonName.Botamon,
        DigimonName.Centarumon,
        DigimonName.Coelamon,
        DigimonName.Devimon,
        DigimonName.Digitamamon,
        DigimonName.Drimogemon,
        DigimonName.Elecmon,
        DigimonName.Etemon,
        DigimonName.Frigimon,
        DigimonName.Gabumon,
        DigimonName.Garurumon,
        DigimonName.Giromon,
        DigimonName.Greymon,
        DigimonName.HerculesKabuterimon,
        DigimonName.Kabuterimon,
        DigimonName.Kokatorimon,
        DigimonName.Koromon,
        DigimonName.Kunemon,
        DigimonName.Kuwagamon,
        DigimonName.Leomon,
        DigimonName.Mamemon,
        DigimonName.Megadramon,
        DigimonName.MegaSeadramon,
        DigimonName.Meramon,
        DigimonName.MetalGreymon,
        DigimonName.MetalMamemon,
        DigimonName.Mojyamon,
        DigimonName.Monochromon,
        DigimonName.Monzaemon,
        DigimonName.Nanimon,
        DigimonName.Ninjamon,
        DigimonName.Numemon,
        DigimonName.Ogremon,
        DigimonName.Palmon,
        DigimonName.Patamon,
        DigimonName.Penguinmon,
        DigimonName.Phoenixmon,
        DigimonName.Piximon,
        DigimonName.Poyomon,
        DigimonName.Punimon,
        DigimonName.Seadramon,
        DigimonName.Shellmon,
        DigimonName.SkullGreymon,
        DigimonName.Sukamon,
        DigimonName.Tanemon,
        DigimonName.Tokomon,
        DigimonName.Tsunomon,
        DigimonName.Tyrannomon,
        DigimonName.Unimon,
        DigimonName.Vademon,
        DigimonName.Vegiemon,
        DigimonName.Whamon,
        DigimonName.Yuramon
    ];

    private static readonly DigimonName[] _allViceDigimonNames = _allOriginalDigimonNames
        .Concat([
            DigimonName.Weregarurumon,
            DigimonName.Gigadramon,
            DigimonName.MetalEtemon,
            DigimonName.Machinedramon
        ])
        .ToArray();

    private static readonly DigimonName[] _allMyotismonPatchDigimonNames = _allOriginalDigimonNames
        .Concat([
            DigimonName.Weregarurumon,
            DigimonName.Gigadramon,
            DigimonName.MetalEtemon,
            DigimonName.Myotismon
        ])
        .ToArray();

    private static readonly DigimonName[] _allPanjyamonPatchDigimonNames = _allOriginalDigimonNames
        .Concat([
            DigimonName.Gigadramon,
            DigimonName.MetalEtemon,
            DigimonName.Machinedramon,
            DigimonName.Panjyamon
        ])
        .ToArray();

    private static readonly DigimonName[] _allMyotismonAndPanjyamonPatchDigimonNames = _allOriginalDigimonNames
        .Concat([
            DigimonName.Gigadramon,
            DigimonName.MetalEtemon,
            DigimonName.Myotismon,
            DigimonName.Panjyamon
        ])
        .ToArray();

    #endregion

    [Test]
    public void Get_ShouldReturnValidCollectionOfDigimonTypes_WhenGameVariantIsOriginal()
    {
        // Act
        IEnumerable<DigimonName> result = DigimonTypes.Get(GameVariant.Original);

        // Assert
        Assert.That(result, Is.EquivalentTo(_allOriginalDigimonNames));
    }

    [Test]
    public void Get_ShouldReturnValidCollectionOfDigimonTypes_WhenGameVariantIsVice()
    {
        // Act
        IEnumerable<DigimonName> result = DigimonTypes.Get(GameVariant.Vice);

        // Assert
        Assert.That(result, Is.EquivalentTo(_allViceDigimonNames));
    }

    [Test]
    public void Get_ShouldReturnValidCollectionOfDigimonTypes_WhenGameVariantIsViceMyotismon()
    {
        // Act
        IEnumerable<DigimonName> result = DigimonTypes.Get(GameVariant.Vice | GameVariant.MyotismonPatch);

        // Assert
        Assert.That(result, Is.EquivalentTo(_allMyotismonPatchDigimonNames));
    }

    [Test]
    public void Get_ShouldReturnValidCollectionOfDigimonTypes_WhenGameVariantIsVicePanjyamon()
    {
        // Act
        IEnumerable<DigimonName> result = DigimonTypes.Get(GameVariant.Vice | GameVariant.PanjyamonPatch);

        // Assert
        Assert.That(result, Is.EquivalentTo(_allPanjyamonPatchDigimonNames));
    }

    [Test]
    public void Get_ShouldReturnValidCollectionOfDigimonTypes_WhenGameVariantIsViceMyotismonPanjyamon()
    {
        // Act
        IEnumerable<DigimonName> result = DigimonTypes.Get(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch);

        // Assert
        Assert.That(result, Is.EquivalentTo(_allMyotismonAndPanjyamonPatchDigimonNames));
    }

    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.PanjyamonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch)]
    public void Get_ShouldNeverContainDuplicates(GameVariant variant)
    {
        // Act
        DigimonName[] result = DigimonTypes.Get(variant).ToArray();

        // Assert
        Assert.That(result, Is.Unique);
    }

    [Test]
    public void Get_Original_ShouldNotContainViceExclusiveDigimon()
    {
        // Arrange
        DigimonName[] viceExclusives =
        [
            DigimonName.Weregarurumon,
            DigimonName.Gigadramon,
            DigimonName.MetalEtemon,
            DigimonName.Machinedramon,
            DigimonName.Myotismon,
            DigimonName.Panjyamon
        ];

        // Act
        DigimonName[] result = DigimonTypes.Get(GameVariant.Original).ToArray();

        // Assert
        Assert.That(result, Has.None.AnyOf(viceExclusives));
    }

    [Test]
    public void Get_Vice_ShouldNotContainMyotismonOrPanjyamon()
    {
        // Act
        DigimonName[] result = DigimonTypes.Get(GameVariant.Vice).ToArray();

        // Assert
        Assert.That(result, Has.None.EqualTo(DigimonName.Myotismon));
        Assert.That(result, Has.None.EqualTo(DigimonName.Panjyamon));
    }

    [Test]
    public void Get_ViceWithMyotismonPatch_ShouldContainMyotismonButNotMachinedramon()
    {
        // Act
        DigimonName[] result = DigimonTypes.Get(GameVariant.Vice | GameVariant.MyotismonPatch).ToArray();

        // Assert
        Assert.That(result, Has.Member(DigimonName.Myotismon));
        Assert.That(result, Has.None.EqualTo(DigimonName.Machinedramon));
    }

    [Test]
    public void Get_ViceWithPanjyamonPatch_ShouldContainPanjyamonButNotWeregarurumon()
    {
        // Act
        DigimonName[] result = DigimonTypes.Get(GameVariant.Vice | GameVariant.PanjyamonPatch).ToArray();

        // Assert
        Assert.That(result, Has.Member(DigimonName.Panjyamon));
        Assert.That(result, Has.None.EqualTo(DigimonName.Weregarurumon));
    }

    [Test]
    public void Get_ViceWithBothPatches_ShouldContainMyotismonAndPanjyamonButNotMachinedramonOrWeregarurumon()
    {
        // Act
        DigimonName[] result = DigimonTypes.Get(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch).ToArray();

        // Assert
        Assert.That(result, Has.Member(DigimonName.Myotismon));
        Assert.That(result, Has.Member(DigimonName.Panjyamon));
        Assert.That(result, Has.None.EqualTo(DigimonName.Machinedramon));
        Assert.That(result, Has.None.EqualTo(DigimonName.Weregarurumon));
    }

    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice)]
    [TestCase(GameVariant.Vice | GameVariant.PanjyamonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch | GameVariant.PanjyamonPatch)]
    public void AllDigimonTypes_ShouldHaveUniqueIds_WithinAVariant(GameVariant variant)
    {
        // Act
        string[] sharedIds = DigimonTypes.AllDigimonTypes
            .Where(digimon => digimon.IncludeGameVariantFlags.IsAvailableIn(digimon.ExcludeGameVariantFlags, variant))
            .GroupBy(digimon => digimon.ByteValue)
            .Where(group => group.Count() > 1)
            .Select(group => $"{group.Key}: {string.Join(", ", group.Select(digimon => digimon.DigimonName))}")
            .ToArray();

        // Assert
        sharedIds.ShouldBeEmpty();
    }

    [TestCase(GameVariant.Original)]
    [TestCase(GameVariant.Vice | GameVariant.MyotismonPatch)]
    [TestCase(GameVariant.Vice | GameVariant.PanjyamonPatch)]
    public void Get_ShouldFindTheDigimonOfAnId_InTheChosenVersion(GameVariant variant)
    {
        foreach (Digimon digimon in DigimonTypes.AllDigimonTypes.Where(digimon => digimon.IncludeGameVariantFlags.IsAvailableIn(digimon.ExcludeGameVariantFlags, variant)))
        {
            // Act & Assert
            DigimonTypes.Get(digimon.ByteValue, variant).ShouldBe(digimon);
        }
    }
}
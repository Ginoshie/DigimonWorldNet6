using Bunit;
using DigimonWorld.Frontend.Web.Services;
using Domain;
using Microsoft.JSInterop;
using NUnit.Framework;
using Shared.Enums;
using Shouldly;

namespace Frontend.Web.Tests.Services;

[TestFixture]
public sealed class BrowserStorageTests : WebTestBase
{
    [Test]
    public async Task LoadAsync_ShouldRestoreTheDataAndTheEngine_WhenTheBrowserHasSavedData()
    {
        // Arrange
        string json = TamerStorage.Serialize(new TamerData { Digimon = DigimonName.Gabumon, Hp = 42, HistoricEvolutions = [DigimonName.Greymon] });
        Context.JSInterop.Setup<string?>("localStorage.getItem", _ => true).SetResult(json);

        // Act
        await TamerStorage.LoadAsync(Context.JSInterop.JSRuntime);

        // Assert
        Data.Digimon.ShouldBe(DigimonName.Gabumon);
        Data.Hp.ShouldBe(42);
        Session.HistoricEvolutions.ShouldBe([DigimonName.Greymon]);
    }

    [Test]
    public async Task LoadAsync_ShouldStartEmpty_WhenTheBrowserBlocksStorage()
    {
        // Arrange
        Data.Hp = 42;
        Context.JSInterop.Setup<string?>("localStorage.getItem", _ => true).SetException(new JSException("blocked"));

        // Act
        await TamerStorage.LoadAsync(Context.JSInterop.JSRuntime);

        // Assert
        Data.Hp.ShouldBe(0);
    }

    [Test]
    public async Task SaveAsync_ShouldKeepTheDataAndTellTheScreens_WhenTheBrowserBlocksStorage()
    {
        // Arrange
        int changes = 0;
        Action onChanged = () => changes++;
        TamerStorage.Changed += onChanged;
        Data.Hp = 42;
        Context.JSInterop.SetupVoid("localStorage.setItem", _ => true).SetException(new JSException("blocked"));

        try
        {
            // Act
            await TamerStorage.SaveAsync(Context.JSInterop.JSRuntime);
        } finally
        {
            TamerStorage.Changed -= onChanged;
        }

        // Assert
        Data.Hp.ShouldBe(42);
        changes.ShouldBe(1);
    }
}
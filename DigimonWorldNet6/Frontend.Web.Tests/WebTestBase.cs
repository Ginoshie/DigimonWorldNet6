using Bunit;
using DigimonWorld.Frontend.Web.Services;
using Domain;
using NUnit.Framework;
using Shared.Enums;

namespace Frontend.Web.Tests;

/// <summary>Renders components without a browser, each test with an empty browser storage.</summary>
public abstract class WebTestBase
{
    protected BunitContext Context { get; private set; } = null!;

    protected static TamerData Data => TamerStorage.Current;

    [SetUp]
    public async Task SetUpContext()
    {
        Session.HistoricEvolutions.Clear();

        Context = new BunitContext();

        // Calls without a set up answer do nothing, so the storage is empty.
        Context.JSInterop.Mode = JSRuntimeMode.Loose;

        await TamerStorage.LoadAsync(Context.JSInterop.JSRuntime);
    }

    [TearDown]
    public async Task TearDownContext() => await Context.DisposeAsync();

    /// <summary>What the last change saved in the browser.</summary>
    protected TamerData GetSavedData() => TamerStorage.Parse((string?)Context.JSInterop.Invocations["localStorage.setItem"][^1].Arguments[1]);

    protected static async Task SetVersionAsync(BunitContext context, GameVariant variant)
    {
        Data.GameVariant = variant;
        await TamerStorage.SaveAsync(context.JSInterop.JSRuntime);
    }
}
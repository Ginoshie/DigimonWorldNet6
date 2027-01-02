using System.Text.Json;
using DigimonWorld.Evolution.Calculator.Core.Training;
using Domain;
using Microsoft.JSInterop;
using Shared.Constants;
using Shared.Enums;
using Shared.Services;

namespace DigimonWorld.Frontend.Web.Services;

/// <summary>
/// Holds the user's data and passes it on to the engine, which reads the game version and the historic evolutions from static state.
/// Static state is safe here: every browser tab runs its own copy of the app.
/// </summary>
public static class TamerStorage
{
    private const string STORAGE_KEY = "dw1tool";

    /// <summary>The screens that show the data redraw on this.</summary>
    public static event Action? Changed;

    public static TamerData Current { get; private set; } = new();

    public static async Task LoadAsync(IJSRuntime js)
    {
        string? json = null;

        try
        {
            json = await js.InvokeAsync<string?>("localStorage.getItem", STORAGE_KEY);
        } catch (JSException)
        {
            // The browser blocks storage: start empty.
        }

        Current = Parse(json);
        ApplyToEngine();
    }

    /// <remarks>Call after every change to <see cref="Current"/>.</remarks>
    public static async Task SaveAsync(IJSRuntime js)
    {
        ApplyToEngine();
        Changed?.Invoke();

        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", STORAGE_KEY, Serialize(Current));
        } catch (JSException)
        {
            // The browser blocks storage: the data lives until the tab closes.
        }
    }

    internal static string Serialize(TamerData data) => JsonSerializer.Serialize(data, TamerDataJsonContext.Default.TamerData);

    internal static TamerData Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new TamerData();
        }

        try
        {
            return Repair(JsonSerializer.Deserialize(json, TamerDataJsonContext.Default.TamerData) ?? new TamerData());
        } catch (JsonException)
        {
            return new TamerData();
        }
    }

    // The user, a browser extension or an older version can have saved anything.
    private static TamerData Repair(TamerData data)
    {
        if (data.GameVariant.HasFlag(GameVariant.Original) == data.GameVariant.HasFlag(GameVariant.Vice))
        {
            data.GameVariant = GameVariant.Original;
        }

        foreach (StatField field in StatField.All.Concat(StatField.Training))
        {
            field.Set(data, Math.Clamp(field.Get(data), field.Minimum, field.Maximum));
        }

        data.HistoricEvolutions = (data.HistoricEvolutions ?? []).Where(Enum.IsDefined).Distinct().ToList();
        data.UpgradedStations = (data.UpgradedStations ?? []).Where(Enum.IsDefined).Distinct().ToList();
        data.KnownMoves = (data.KnownMoves ?? []).Intersect(TrainingMoves.All).ToList();

        return data;
    }

    internal static void ApplyToEngine()
    {
        UserConfigurationManager.SetEvolutionCalculatorMode(Current.GameVariant);

        DigimonName[] available = DigimonTypes.Get(Current.GameVariant).ToArray();

        if (!available.Contains(Current.Digimon))
        {
            Current.Digimon = available[0];
        }

        Session.HistoricEvolutions.Clear();

        foreach (DigimonName digimon in Current.HistoricEvolutions)
        {
            Session.HistoricEvolutions.Add(digimon);
        }
    }
}
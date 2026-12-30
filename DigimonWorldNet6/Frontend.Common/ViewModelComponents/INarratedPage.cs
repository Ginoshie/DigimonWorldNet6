namespace DigimonWorld.Frontend.Common.ViewModelComponents;

/// <summary>A page of the menu with a Digimon that talks.</summary>
public interface INarratedPage
{
    /// <summary>Says the last text again from the start, for when the user comes back to the page.</summary>
    void SpeakAgain();
}
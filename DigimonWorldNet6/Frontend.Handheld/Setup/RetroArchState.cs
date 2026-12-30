namespace DigimonWorld.Frontend.Handheld.Setup;

public enum RetroArchState
{
    Missing,
    Outdated,

    /// <summary>Signed by another store, so Android does not update it with the one of the website.</summary>
    FromOtherStore,
    Ready
}
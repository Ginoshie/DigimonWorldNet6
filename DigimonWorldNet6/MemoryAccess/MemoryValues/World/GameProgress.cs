using MemoryAccess.Core;
using Shared.Services.Events;

namespace MemoryAccess.MemoryValues.World;

/// <summary>
/// How far the player is in the game.
/// </summary>
public sealed class GameProgress(ProcessMemory mem, PsxRam ram) : MemoryValueSyncBase
{
    private readonly ScreenScripts _scripts = new(mem, ram);

    private byte[] _triggers = [];

    private GameProgress() : this(ProcessMemory.Empty, PsxRam.Empty)
    {
    }

    public static GameProgress Empty { get; } = new();

    public Progress Progress { get; private set; } = new(_ => false, null);

    protected override void OnUpdateData()
    {
        byte[] triggers = _scripts.ReadTriggerBytes();
        Partner partner = EnemyMoves.ReadPartner(mem, ram);

        bool isChanged = !triggers.AsSpan().SequenceEqual(_triggers)
                         || partner.Digimon != Progress.Partner?.Digimon
                         || !partner.LearnedMoves.AsSpan().SequenceEqual(Progress.Partner.LearnedMoves);

        _triggers = triggers;
        Progress = new Progress(ScreenScripts.CreateTriggers(triggers), partner);

        if (isChanged)
        {
            EmulatorLinkEventHub.SignalGameProgressSynchronized();
        }
    }
}
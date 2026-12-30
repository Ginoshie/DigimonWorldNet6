namespace MemoryAccess.Core;

/// <summary>Finds the emulator, and opens the memory of the game in it.</summary>
public abstract class EmulatorSource
{
    /// <returns>Null when the emulator does not run. Another value than before means that it has another game, or was started again.</returns>
    public abstract object? Find();

    /// <param name="emulator">What <see cref="Find"/> returned.</param>
    public abstract (ProcessMemory Memory, PsxRam Ram) Open(object emulator);
}
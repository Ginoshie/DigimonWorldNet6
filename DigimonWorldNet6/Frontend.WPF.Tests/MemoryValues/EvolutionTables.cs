using System.Text;

namespace Frontend.WPF.Tests.MemoryValues;

/// <summary>
/// Writes entries of the game's evolution tables, through the given write action.
/// </summary>
public sealed class EvolutionTables(Action<int, byte> writeByte)
{
    public const short NOT_REQUIRED = -1;

    public void WriteName(int digimonId, string name) => Write(0x0012CEB4 + digimonId * 52, Encoding.ASCII.GetBytes(name));

    public void WriteEvolutions(int digimonId, params byte[] evolutions) =>
        Write(0x0012B661 + digimonId * 11 + 5, evolutions.Concat(Enumerable.Repeat((byte)0xFF, 6 - evolutions.Length)).ToArray());

    /// <param name="digimonId">The Digimon that is evolved into.</param>
    /// <param name="values">Precursor, HP / 10, MP / 10, offense, defense, speed, brains, care mistakes, weight, discipline, happiness, battles, techniques, flags.</param>
    public void WriteRequirement(int digimonId, params short[] values) =>
        Write(0x0012ABEC + digimonId * 28, values.SelectMany(BitConverter.GetBytes).ToArray());

    private void Write(int offset, byte[] bytes)
    {
        for (int i = 0; i < bytes.Length; i++)
        {
            writeByte(offset + i, bytes[i]);
        }
    }
}
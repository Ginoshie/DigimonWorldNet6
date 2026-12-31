using Frontend.WPF.Tests.MemoryValues;
using MemoryAccess.MemoryValues.World;
using NUnit.Framework;
using Shared.Services.Events;
using Shouldly;

namespace Frontend.WPF.Tests.ItemSpawns;

[TestFixture]
public sealed class GameProgressTests
{
    private const int TRIGGERS = 0x1BDFCD;
    private const int DIGIMON_TYPE = 0x1557A8;
    private const int LEARNED_MOVES = 0x155800;

    [Test]
    public void UpdateData_ShouldOnlyTellIt_WhenATriggerOrThePartnerChanges()
    {
        // Arrange
        FakeRam ram = new();
        using GameProgress sut = new(ram, FakeRam.Psx);
        int updates = 0;
        using IDisposable subscription = EmulatorLinkEventHub.GameProgressSynchronizedObservable.Subscribe(_ => updates++);

        // Act & Assert
        sut.UpdateData();
        updates.ShouldBe(1);
        sut.UpdateData();
        updates.ShouldBe(1);

        ram.WriteByte(TRIGGERS + 2, 0b1000);
        sut.UpdateData();
        updates.ShouldBe(2);
        Enumerable.Range(0, 1000).Where(trigger => sut.Progress.IsTriggerSet(trigger)).ShouldBe([19]);

        ram.WriteByte(DIGIMON_TYPE, 3);
        sut.UpdateData();
        updates.ShouldBe(3);

        ram.WriteByte(LEARNED_MOVES, 1);
        sut.UpdateData();
        updates.ShouldBe(4);

        sut.UpdateData();
        updates.ShouldBe(4);
    }
}
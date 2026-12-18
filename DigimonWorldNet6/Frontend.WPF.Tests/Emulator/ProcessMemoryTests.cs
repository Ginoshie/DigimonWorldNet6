using System.Diagnostics;
using MemoryAccess.Core;
using NUnit.Framework;
using Shouldly;

namespace Frontend.WPF.Tests.Emulator;

[TestFixture]
[Category("Emulator")]
public sealed class ProcessMemoryTests
{
    [Test]
    public void Constructor_ShouldNotLeakHandles_WhenInstancesAreNoLongerUsed()
    {
        // Arrange
        using Process process = Process.GetCurrentProcess();
        int before = process.HandleCount;

        // Act
        OpenMany(process);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        process.Refresh();

        // Assert
        process.HandleCount.ShouldBeLessThan(before + 250);
    }

    private static void OpenMany(Process process)
    {
        for (int i = 0; i < 500; i++)
        {
            _ = new ProcessMemory(process);
        }
    }
}
using FocusBloom.Infrastructure.Processes;
using System.IO;
using Xunit;

namespace FocusBloom.Tests;

public sealed class SingleInstanceTests
{
    [Fact]
    public async Task RepeatedStartsActivateTheOwnerAndDoNotAcquireOwnership()
    {
        var directory = Path.Combine(Path.GetTempPath(), "FocusBloom-instance-" + Guid.NewGuid());
        var activations = 0;
        try
        {
            using var owner = await SingleInstance.StartOrActivateAsync(directory, () => Interlocked.Increment(ref activations));
            Assert.NotNull(owner);
            Assert.Null(await SingleInstance.StartOrActivateAsync(directory, () => throw new Exception("Secondary instance became owner")));
            Assert.Null(await SingleInstance.StartOrActivateAsync(directory, () => throw new Exception("Secondary instance became owner")));
            Assert.Equal(2, activations);
            owner.Dispose();
            using var restarted = await SingleInstance.StartOrActivateAsync(directory, () => { });
            Assert.NotNull(restarted);
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task IndependentDataDirectoriesHaveIndependentOwners()
    {
        var directory = Path.Combine(Path.GetTempPath(), "FocusBloom-instance-" + Guid.NewGuid());
        try
        {
            using var first = await SingleInstance.StartOrActivateAsync(Path.Combine(directory, "first"), () => { });
            using var second = await SingleInstance.StartOrActivateAsync(Path.Combine(directory, "second"), () => { });
            Assert.NotNull(first);
            Assert.NotNull(second);
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task AStartDuringOwnerExitCanTakeOverAfterTheLockIsReleased()
    {
        var directory = Path.Combine(Path.GetTempPath(), "FocusBloom-instance-" + Guid.NewGuid());
        Directory.CreateDirectory(directory);
        try
        {
            using var exiting = new FileStream(Path.Combine(directory, "instance.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var start = SingleInstance.StartOrActivateAsync(directory, () => { });
            Assert.False(start.IsCompleted);
            exiting.Dispose();
            using var owner = await start;
            Assert.NotNull(owner);
        }
        finally { Directory.Delete(directory, true); }
    }
}

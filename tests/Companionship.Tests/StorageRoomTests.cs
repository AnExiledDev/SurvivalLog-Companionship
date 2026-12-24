using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

public class StorageRoomTests
{
    private const int StackLimit = 10;

    [Theory]
    [InlineData(false, 3, 4, null, true)]
    [InlineData(false, 4, 4, null, false)]
    [InlineData(false, 4, 4, 9, true)]
    [InlineData(false, 4, 4, 10, false)]
    [InlineData(true, 4, 4, 500, true)]
    [InlineData(true, 4, 4, null, false)]
    public void There_is_room_with_a_free_cell_or_a_stack_that_can_grow(bool isRack, int used, int total, int? stack, bool hasRoom)
    {
        var stacks = stack is { } count ? new[] { count } : Array.Empty<int>();

        Assert.Equal(hasRoom, StorageRoom.HasRoom(new[] { new StorageSpace(isRack, used, total, stacks) }, StackLimit));
    }

    [Fact]
    public void One_storage_with_room_is_enough()
    {
        var full = new StorageSpace(false, 4, 4, new[] { StackLimit });
        var open = new StorageSpace(false, 0, 4, Array.Empty<int>());

        Assert.True(StorageRoom.HasRoom(new[] { full, open }, StackLimit));
        Assert.False(StorageRoom.HasRoom(Array.Empty<StorageSpace>(), StackLimit));
    }
}

using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

public class BlockedPlacesTests
{
    private const long Fridge = 41;
    private const long Now = 100_000;

    private readonly BlockedPlaces _places = new();

    [Fact]
    public void One_miss_does_not_block_a_place()
    {
        _places.Missed(Fridge, Now);

        Assert.False(_places.IsBlocked(Fridge, Now));
    }

    [Fact]
    public void Two_misses_block_only_that_place_for_a_game_hour()
    {
        _places.Missed(Fridge, Now);
        _places.Missed(Fridge, Now + 10);

        Assert.True(_places.IsBlocked(Fridge, Now + 10));
        Assert.True(_places.IsBlocked(Fridge, Now + 3609));
        Assert.False(_places.IsBlocked(Fridge, Now + 3610));
        Assert.False(_places.IsBlocked(42, Now + 10));
    }

    [Fact]
    public void Misses_more_than_an_hour_apart_do_not_add_up()
    {
        _places.Missed(Fridge, Now);
        _places.Missed(Fridge, Now + 3600);

        Assert.False(_places.IsBlocked(Fridge, Now + 3600));
    }

    [Fact]
    public void Getting_there_starts_the_count_over()
    {
        _places.Missed(Fridge, Now);
        _places.Reached(Fridge);
        _places.Missed(Fridge, Now + 10);

        Assert.False(_places.IsBlocked(Fridge, Now + 10));
    }

    [Fact]
    public void A_clock_set_back_by_an_older_save_blocks_nothing()
    {
        _places.Missed(Fridge, Now);
        _places.Missed(Fridge, Now);

        Assert.False(_places.IsBlocked(Fridge, Now - 1));
    }

    [Fact]
    public void No_furniture_is_never_blocked()
    {
        _places.Missed(0, Now);
        _places.Missed(0, Now);

        Assert.False(_places.IsBlocked(0, Now));
    }
}

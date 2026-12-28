using System.Text.RegularExpressions;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// Which fertilizers she may use. PlantComponent.IsDailyFertItem is true for every fertilizer that speeds a crop up,
/// which is all of them (15501 to 15503). Up to 0.1.19 the job skipped every item it was true for, so she never had a
/// fertilizer to use and always said there wasn't enough. Whether a crop is fed daily depends on the crop, and the job
/// already leaves those crops alone. The job reads the game's tables, so this reads the job's source.
/// </summary>
public sealed class FertilizeItemsTests
{
    [Fact]
    public void SheNeverSkipsAFertilizerForBeingADailyOne()
    {
        Assert.DoesNotContain("IsDailyFertItem", Code());
    }

    [Fact]
    public void SheLeavesCropsFedDailyToYou()
    {
        Assert.Contains("NeedsDailyFertilizer()", Code());
    }

    /// <summary>Fertilize.cs as the plugin builds it, with comments taken out so only code counts.</summary>
    private static string Code()
    {
        using var stream = typeof(FertilizeItemsTests).Assembly.GetManifestResourceStream("Companionship.Fertilize.cs") ?? throw new InvalidOperationException("Fertilize.cs is not embedded in the test assembly");
        using var reader = new StreamReader(stream);

        return Regex.Replace(reader.ReadToEnd(), "//.*$", "", RegexOptions.Multiline);
    }
}

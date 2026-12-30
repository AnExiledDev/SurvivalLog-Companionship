using Companionship.Core;
using ExiledToolkit.Kit;
using Xunit;

namespace Companionship.Tests;

public class TranslationTests
{
    [Fact]
    public void Every_line_is_translated_in_every_language_the_mod_comes_in()
    {
        var problems = TranslationCheck.Problems(typeof(TranslationTests).Assembly, "Companionship", typeof(CraftTexts), typeof(FarmTexts), typeof(HerTexts), typeof(HouseTexts), typeof(KitchenTexts), typeof(PanelTexts), typeof(PenTexts), typeof(PickerTexts), typeof(RepairTexts));

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }
}

using System.Reflection;
using System.Text.RegularExpressions;
using Companionship.Core;
using ExiledToolkit.Kit;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// Every Farm and Craft line shows in both languages. A missing Chinese line shows blank to Chinese players, and a
/// placeholder the other language lacks drops the item or number from the line.
/// </summary>
public class FarmTextsTests
{
    public static IEnumerable<object[]> Phrases() =>
        new[] { typeof(FarmTexts), typeof(CraftTexts) }
            .SelectMany(type => type.GetFields(BindingFlags.Public | BindingFlags.Static))
            .SelectMany(field => field.GetValue(null) switch
            {
                Phrase phrase => new[] { phrase },
                Counted counted => new[] { counted.One, counted.Many },
                _ => Array.Empty<Phrase>(),
            })
            .Select(phrase => new object[] { phrase.En, phrase.Zh });

    [Theory]
    [MemberData(nameof(Phrases))]
    public void BothLanguagesHaveTheLineAndTheSamePlaceholders(string en, string zh)
    {
        Assert.False(string.IsNullOrWhiteSpace(en));
        Assert.False(string.IsNullOrWhiteSpace(zh));
        Assert.Equal(Placeholders(en), Placeholders(zh));
    }

    [Fact]
    public void ThereAreLinesToCheck()
    {
        Assert.True(Phrases().Count() > 20);
    }

    private static IReadOnlyList<string> Placeholders(string text) =>
        Regex.Matches(text, @"\{\d+\}").Select(match => match.Value).Distinct().OrderBy(value => value).ToList();
}

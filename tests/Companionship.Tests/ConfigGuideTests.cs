using System.Text.RegularExpressions;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>CONFIG.md and the game describe a setting in the same words, so a fix to one can't leave the other wrong.</summary>
public sealed class ConfigGuideTests
{
    private static readonly Regex Row = new(@"^\| `([^`]+)` \| .*? \| (.*) \|$");

    [Fact]
    public void EveryDescriptionInTheGuideIsTheOneInTheGame()
    {
        var checkedRows = 0;
        var section = "";

        foreach (var line in Guide().Split('\n').Select(line => line.TrimEnd('\r')))
        {
            if (line.StartsWith("## ", StringComparison.Ordinal)) section = line[3..];

            // A chore tab's own rows are short. The Chore tabs section explains them once for every tab.
            if (Row.Match(line) is not { Success: true } row || row.Groups[1].Value is "Enabled" or "Priority") continue;

            var setting = Settings.All.SingleOrDefault(setting => setting.Section == section && setting.Key == row.Groups[1].Value);

            if (setting == null) continue;

            // The guide also names the items behind a default that is a list of ids.
            var text = Regex.Replace(row.Groups[2].Value.Replace("`", ""), @" The default is [^.]*\.$", "");

            Assert.Equal(Regex.Replace(SettingText.Of(setting)!.Value.En, @" The default is [^.]*\.$", ""), text);
            checkedRows++;
        }

        Assert.True(checkedRows > 60, $"only {checkedRows} rows of CONFIG.md were found");
    }

    private static string Guide()
    {
        using var stream = typeof(ConfigGuideTests).Assembly.GetManifestResourceStream("Companionship.CONFIG.md") ?? throw new InvalidOperationException("CONFIG.md is not embedded in the test assembly");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}

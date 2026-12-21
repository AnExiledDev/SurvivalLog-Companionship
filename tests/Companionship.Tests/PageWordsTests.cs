using System.Text.RegularExpressions;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// Every word page.js shows comes from PanelTexts, in English and Chinese. A key with no word shows as the key itself
/// ("row.Farm.Plant.What"), so each key the page can ask for must be there.
/// </summary>
public class PageWordsTests
{
    private static readonly HashSet<string> Keys = PanelTexts.Page.Select(word => word.Key).Concat(PanelTexts.PageCounts.Select(count => count.Name)).ToHashSet(StringComparer.Ordinal);

    private static readonly string Script = ReadScript();

    [Fact]
    public void Every_key_the_page_names_has_a_word()
    {
        var named = Regex.Matches(Script, @"\b(?:say|sayWith|has)\('([^']*)'\s*[,)]").Select(match => match.Groups[1].Value).Distinct().ToList();

        Assert.True(named.Count > 100, $"found only {named.Count} keys; the pattern no longer matches how page.js asks for words");
        Assert.Empty(named.Where(key => !Keys.Contains(key)));
    }

    [Fact]
    public void Every_key_the_page_builds_has_a_word()
    {
        var built = new List<string>();

        built.AddRange(PageCommand.Tabs.Select(tab => "tab." + tab));
        built.AddRange(Chores.Tabs.Select(tab => "tabWhat." + tab.Id));
        built.AddRange(new[] { "TwoHours", "Tomorrow", "UntilISay" }.Select(pause => "pause." + pause));
        built.AddRange(new[] { "now", "skip", "wait" }.Select(pill => "pill." + pill));
        built.AddRange(new[] { "Satiety", "Stamina", "Morale", "Life" }.SelectMany(stat => new[] { "stat." + stat, "kind." + stat }));
        built.AddRange(Settings.StorageNoRoom.Choices.SelectMany(choice => new[] { "noRoom." + choice, "noRoomNote." + choice }));
        built.AddRange(Settings.FarmPriority.Choices.SelectMany(priority => new[] { "prioNote." + priority, "ch.prio." + priority }));
        built.AddRange(new[] { "seeds", "craftable", "foods" }.SelectMany(picker => new[] { "add." + picker, "pick." + picker }));
        built.AddRange(new[] { "ok", "full", "none" }.Select(fill => "cov." + fill));
        built.AddRange(new[] { "colItem", "colKeep", "colNow", "colGoes", "covTag", "covWho", "covStorage", "covRoom" });

        Assert.Empty(built.Where(key => !Keys.Contains(key)));
    }

    [Fact]
    public void Every_setting_row_has_a_label()
    {
        var labels = Settings.All.Where(IsDrawnAsRow).Select(setting => "row." + setting.Name);

        Assert.Empty(labels.Where(key => !Keys.Contains(key)));
    }

    [Fact]
    public void Every_choice_has_a_word()
    {
        var words = Settings.All
            .Where(setting => setting.Kind == SettingKind.Choice && setting.Key != "Priority" && setting != Settings.Model)
            .SelectMany(setting => setting.Choices.Select(choice => $"ch.{setting.Name}.{choice}"));

        Assert.Empty(words.Where(key => !Keys.Contains(key)));
    }

    [Fact]
    public void Every_job_has_its_details_and_a_summary()
    {
        foreach (var tab in Chores.Tabs)
        {
            foreach (var job in tab.Jobs)
            {
                Assert.True(Keys.Contains($"desc.{job.ActionId}"), $"desc.{job.ActionId}");
                Assert.True(Keys.Contains($"uses.{job.ActionId}"), $"uses.{job.ActionId}");
                Assert.True(HasSummary(tab, job), $"{job.Name} has no summary for some value of its first setting");
            }
        }
    }

    [Fact]
    public void Each_key_is_used_once_and_every_word_has_both_languages()
    {
        var keys = PanelTexts.Page.Select(word => word.Key).Concat(PanelTexts.PageCounts.SelectMany(count => new[] { count.Name, count.Name + ".one" })).ToList();
        var phrases = PanelTexts.Page.Select(word => (word.Key, word.Phrase))
            .Concat(PanelTexts.PageCounts.SelectMany(count => new[] { (count.Name + ".one", count.Counted.One), (count.Name, count.Counted.Many) }));

        Assert.Equal(keys.Count, keys.Distinct(StringComparer.Ordinal).Count());
        Assert.Empty(phrases.Where(word => word.Item2.En.Length == 0 || word.Item2.Zh.Length == 0).Select(word => word.Item1));
    }

    [Fact]
    public void The_page_gets_the_chinese_words_in_a_chinese_game()
    {
        var page = new PageScript(isChinese: true);

        page.OpenHud();
        page.Poll();
        page.Live(true);
        page.Show(SampleView.Home());
        page.Open("today");

        Assert.Contains(PanelTexts.Page.First(word => word.Key == "tab.today").Phrase.Zh, page.Text("panel().querySelector('.tab.on').textContent"));
    }

    // The job and tab switches, the priority and the move-in and look choices have their own controls and no label.
    private static bool IsDrawnAsRow(Setting setting) =>
        !setting.IsAdvanced
        && !setting.Key.EndsWith("Enabled", StringComparison.Ordinal)
        && setting.Key != "Priority"
        && setting != Settings.MoveInWhen
        && setting != Settings.Model;

    // sum.<id> covers every value. Without it, a first setting that is a choice needs one for each of its choices.
    private static bool HasSummary(ChoreTab tab, Job job)
    {
        if (Keys.Contains($"sum.{job.ActionId}")) return true;

        var first = PanelJson.RowsOf(tab, job).FirstOrDefault();

        return first is { Kind: SettingKind.Choice } && first.Choices.All(choice => Keys.Contains($"sum.{job.ActionId}.{choice}"));
    }

    private static string ReadScript()
    {
        using var stream = typeof(PageWordsTests).Assembly.GetManifestResourceStream("Companionship.page.js") ?? throw new InvalidOperationException("page.js is not embedded in the test assembly");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}

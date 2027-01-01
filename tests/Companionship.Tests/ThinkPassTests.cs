using System.Text.RegularExpressions;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// How often she reads the house when she thinks. Each think checks every chore, then tries a meal or sleep, then
/// plans the chore or a pastime, and each of those reads the furniture, the storages and the kitchen. In a big home
/// that is a walk over everything in the world each time. Up to 0.4.1 each step read it all again, and the kitchen jobs
/// asked the game for the furniture that holds items several times per step. Now one look over the house (HomePass)
/// is shared by the whole think. The code reads the game, so this reads its source.
/// </summary>
public sealed class ThinkPassTests
{
    [Fact]
    public void OneLookOverTheHouseCoversTheWholeThink()
    {
        var think = Method(Code("HerBrain.cs"), "Think(BattleLogicWorld world)");
        var queueCheck = think.IndexOf("JobRunner.CheckStillQueued(", StringComparison.Ordinal);
        var pass = think.IndexOf("using var pass = HomePass.Open();", StringComparison.Ordinal);
        var chores = think.IndexOf("Thought?.Invoke();", StringComparison.Ordinal);

        Assert.True(queueCheck >= 0 && pass >= 0 && chores >= 0, "Think should check her queue, open a pass and check the chores");
        Assert.True(queueCheck < pass, "ending a chore that left her queue can move items, so it comes before the pass");
        Assert.True(pass < chores, "the pass has to be open before the chores are checked, or they read the house on their own");
    }

    [Fact]
    public void NoStepOfTheThinkOpensALookOfItsOwn()
    {
        Assert.Single(Regex.Matches(Code("HerBrain.cs"), @"HomePass\.Open\(\)"));
    }

    [Theory]
    [InlineData("GameKitchen.cs")]
    [InlineData("Disinfect.cs")]
    public void TheKitchenJobsShareTheFurnitureThatHoldsItems(string file)
    {
        var code = Code(file);

        Assert.DoesNotContain("GetFurnituresWithBag", code);
        Assert.Contains("HomePass.WithBag(", code);
    }

    /// <summary>The body of the method whose signature ends with <paramref name="signature"/>, up to its closing brace.</summary>
    private static string Method(string code, string signature)
    {
        var start = code.IndexOf(signature, StringComparison.Ordinal);

        Assert.True(start >= 0, $"{signature} is missing");

        var open = code.IndexOf('{', start);
        var depth = 0;

        for (var i = open; i < code.Length; i++)
        {
            if (code[i] == '{') depth++;
            else if (code[i] == '}' && --depth == 0) return code.Substring(open, i - open + 1);
        }

        return code.Substring(open);
    }

    /// <summary>A source file as the plugin builds it, with comments taken out so only code counts.</summary>
    private static string Code(string file)
    {
        using var stream = typeof(ThinkPassTests).Assembly.GetManifestResourceStream($"Companionship.{file}") ?? throw new InvalidOperationException($"{file} is not embedded in the test assembly");
        using var reader = new StreamReader(stream);

        return Regex.Replace(reader.ReadToEnd(), "//.*$", "", RegexOptions.Multiline);
    }
}

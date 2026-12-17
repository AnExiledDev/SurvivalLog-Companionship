using System.Reflection;
using System.Text.RegularExpressions;
using Companionship.Core;
using Xunit;

namespace Companionship.Tests;

/// <summary>
/// The food rate she counts a rat cage's days with. Every 600 seconds the game feeds each live rat
/// RatCageComponent.GetEffectiveFoodRate (Furniture.SettleRatCageTick), and the cage's panel counts days left with
/// the same rate (Furniture.BuildRatCagePanelData). That rate is PerMouseFoodRate lowered by the Large Feed Trough and
/// Careful Feeding. Counting with PerMouseFoodRate made an upgraded cage look shorter on food than it was, so she
/// filled it past the days picked; 0.1.6 fixed that. The count itself is HouseDue (HouseDueTests), but the rate comes
/// from the game, so this reads the job's source to check which rate it passes.
/// </summary>
public sealed class CageRateTests
{
    private const string RateTheCageEats = "rats.GetEffectiveFoodRate()";

    [Fact]
    public void EveryCageCountUsesTheRateTheCageEatsAtNow()
    {
        var rates = RatesPassed(Code());

        Assert.NotEmpty(rates);
        Assert.All(rates, rate => Assert.Equal(RateTheCageEats, rate));
    }

    [Fact]
    public void TheJobNeverReadsTheRateWithoutTheUpgrades()
    {
        Assert.DoesNotContain("PerMouseFoodRate", Code());
    }

    /// <summary>What the job passes as the rate in every HouseDue call that takes one, as written.</summary>
    private static List<string> RatesPassed(string code)
    {
        var rateAt = typeof(HouseDue).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(method => RateIndex(method) >= 0).ToDictionary(method => method.Name, RateIndex);
        var calls = Regex.Matches(code, @"HouseDue\.(?<method>\w+)\(").Where(call => rateAt.ContainsKey(call.Groups["method"].Value));

        return calls.Select(call => Arguments(code, call.Index + call.Length)[rateAt[call.Groups["method"].Value]]).ToList();
    }

    private static int RateIndex(MethodInfo method) => Array.FindIndex(method.GetParameters(), parameter => parameter.Name == "rate");

    /// <summary>The arguments of the call whose list starts at <paramref name="start"/>, split on the commas outside any brackets.</summary>
    private static List<string> Arguments(string code, int start)
    {
        var arguments = new List<string>();
        var depth = 0;
        var from = start;

        for (var i = start; i < code.Length; i++)
        {
            var c = code[i];

            if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c == ')' && depth == 0)
            {
                arguments.Add(code[from..i].Trim());

                return arguments;
            }
            else if (c is ')' or ']' or '}')
            {
                depth--;
            }
            else if (c == ',' && depth == 0)
            {
                arguments.Add(code[from..i].Trim());
                from = i + 1;
            }
        }

        throw new InvalidOperationException("a HouseDue call in FeedRatCages.cs never closes");
    }

    /// <summary>FeedRatCages.cs as the plugin builds it, with comments taken out so only code counts.</summary>
    private static string Code()
    {
        using var stream = typeof(CageRateTests).Assembly.GetManifestResourceStream("Companionship.FeedRatCages.cs") ?? throw new InvalidOperationException("FeedRatCages.cs is not embedded in the test assembly");
        using var reader = new StreamReader(stream);

        return Regex.Replace(reader.ReadToEnd(), "//.*$", "", RegexOptions.Multiline);
    }
}

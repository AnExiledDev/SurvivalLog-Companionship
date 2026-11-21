using System.Globalization;
using Companionship.Core;
using ExiledToolkit;

namespace Companionship.Tests;

/// <summary>Settings for tests: every setting starts at its default, and a test changes the ones it cares about.</summary>
internal sealed class TestSettings : ISettings
{
    private readonly Dictionary<string, string> _values = Settings.All.ToDictionary(setting => setting.Name, setting => setting.Default);

    public TestSettings With(Setting setting, string value)
    {
        _values[setting.Name] = value;
        return this;
    }

    public TestSettings With(Setting setting, bool value) => With(setting, value ? "true" : "false");

    public TestSettings With(Setting setting, int value) => With(setting, value.ToString(CultureInfo.InvariantCulture));

    public bool IsOn(Setting setting) => bool.Parse(_values[setting.Name]);

    public int Number(Setting setting) => int.Parse(_values[setting.Name], CultureInfo.InvariantCulture);

    public string Choice(Setting setting) => _values[setting.Name];

    public IReadOnlyList<int> Ids(Setting setting) => ItemValues.ParseList(_values[setting.Name]);

    public IReadOnlyList<ItemCount> Counts(Setting setting) => ItemValues.ParseCounts(_values[setting.Name]);
}

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Companionship.Core;

/// <summary>
/// Where things went: what she made, picked or moved and where it ended up, for the last 7 game days. The panel shows
/// today's lines, newest first.
/// </summary>
public sealed class WentLog
{
    public const int KeepDays = 7;

    private readonly List<WentEntry> _entries = new();

    public IReadOnlyList<WentEntry> All => _entries;

    /// <summary>Goes up on every change, so the file is only written again when there is something new.</summary>
    public int Version { get; private set; }

    public void Add(WentEntry entry)
    {
        _entries.Add(entry);
        DropOld();
        Version++;
    }

    /// <summary>Replaces everything with what a file held, keeping only the last 7 days of it.</summary>
    public void Load(IEnumerable<WentEntry> entries)
    {
        _entries.Clear();
        _entries.AddRange(entries);
        DropOld();
        Version++;
    }

    /// <summary>Why the last of an item she put in a shopping bag went there, "" when she never did (you put it there).</summary>
    public string BagWhy(int itemId) => _entries.LastOrDefault(entry => entry.ItemId == itemId && entry.Storage.Length == 0)?.BagWhy ?? "";

    /// <summary>That day's lines, the newest first.</summary>
    public IReadOnlyList<WentEntry> Today(int day) => _entries.Where(entry => entry.Day == day).Reverse().ToList();

    /// <summary>"Harvest: Corn x3 to Pantry", or "to a shopping bag (why)" when Storage is "". Did is the job's name.</summary>
    public static string Line(WentEntry entry, string did, bool isChinese)
    {
        var what = entry.ItemId == 0 ? entry.What : PickerTexts.ItemCount.Say(isChinese, entry.What, entry.Count);

        return entry.Storage.Length == 0
            ? PickerTexts.WentToBag.Say(isChinese, did, what, entry.BagWhy)
            : PickerTexts.WentTo.Say(isChinese, did, what, entry.Storage);
    }

    /// <summary>One entry as one line of the save's file: the fields split by tabs, with tabs, line breaks and backslashes escaped.</summary>
    public static string ToLine(WentEntry entry) => string.Join("\t", new[]
    {
        Number(entry.Day), Escape(entry.Time), Number(entry.ActionId), Number(entry.ItemId), Number(entry.Count),
        Escape(entry.What), Escape(entry.Icon), Escape(entry.Storage), Escape(entry.BagWhy),
    });

    /// <summary>The entry a line holds, or null when the line is not one ToLine wrote.</summary>
    public static WentEntry? Parse(string line)
    {
        var parts = line.Split('\t');

        if (parts.Length != 9) return null;
        if (!TryNumber(parts[0], out var day) || !TryNumber(parts[2], out var actionId)) return null;
        if (!TryNumber(parts[3], out var itemId) || !TryNumber(parts[4], out var count)) return null;

        var fields = new string[9];

        foreach (var index in new[] { 1, 5, 6, 7, 8 })
        {
            var text = Unescape(parts[index]);

            if (text == null) return null;

            fields[index] = text;
        }

        return new WentEntry(day, fields[1], actionId, itemId, count, fields[5], fields[6], fields[7], fields[8]);
    }

    private void DropOld()
    {
        if (_entries.Count == 0) return;

        var oldestKept = _entries.Max(entry => entry.Day) - (KeepDays - 1);

        _entries.RemoveAll(entry => entry.Day < oldestKept);
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static bool TryNumber(string text, out int value) =>
        int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

    internal static string Escape(string text) => text.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\n", "\\n").Replace("\r", "\\r");

    internal static string? Unescape(string text)
    {
        var result = new StringBuilder(text.Length);

        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] != '\\')
            {
                result.Append(text[i]);
                continue;
            }

            if (i + 1 == text.Length) return null;

            i++;

            switch (text[i])
            {
                case '\\': result.Append('\\'); break;
                case 't': result.Append('\t'); break;
                case 'n': result.Append('\n'); break;
                case 'r': result.Append('\r'); break;
                default: return null;
            }
        }

        return result.ToString();
    }
}

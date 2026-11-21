using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Companionship.Core;

namespace Companionship.Adapters;

/// <summary>
/// Keeps Where things went in one text file per save, named after the save. A file it can't read is left alone: it is
/// never written over while that save is loaded, so a bad read can't wipe the week's lines.
/// </summary>
public sealed class WentLogOnDisk
{
    private readonly string _folder;
    private readonly Action<string> _log;
    private string? _path;
    private bool _isUnreadable;
    private int _savedVersion;

    public WentLogOnDisk(string folder, Action<string> log)
    {
        _folder = folder;
        _log = log;
    }

    /// <summary>
    /// Loads the save's file into <paramref name="went"/>, or starts it empty for a save with no file yet. A null key
    /// (no save loaded) empties it and writes nothing.
    /// </summary>
    public void Load(string? saveKey, WentLog went)
    {
        _path = saveKey == null ? null : Path.Combine(_folder, Safe(saveKey) + ".txt");
        _isUnreadable = false;

        var entries = _path == null ? Array.Empty<WentEntry>() : Read(_path);

        went.Load(entries ?? Array.Empty<WentEntry>());
        _savedVersion = went.Version;

        if (entries == null) _isUnreadable = true;
    }

    /// <summary>Writes the file when something changed since the last load or write.</summary>
    public void Save(WentLog went)
    {
        if (_path == null || _isUnreadable || went.Version == _savedVersion) return;

        try
        {
            var temp = _path + ".tmp";

            Directory.CreateDirectory(_folder);
            File.WriteAllLines(temp, went.All.Select(WentLog.ToLine));
            File.Move(temp, _path, true);
            _savedVersion = went.Version;
        }
        catch (Exception e)
        {
            _log($"couldn't write where things went to {_path}: {e.Message}");
        }
    }

    /// <summary>The file's entries, none for a missing file, or null when it can't be read or a line is bad.</summary>
    private IReadOnlyList<WentEntry>? Read(string path)
    {
        string[] lines;

        try
        {
            if (!File.Exists(path)) return Array.Empty<WentEntry>();

            lines = File.ReadAllLines(path);
        }
        catch (Exception e)
        {
            _log($"couldn't read {path}, so where things went starts empty and the file is left as it is: {e.Message}");
            return null;
        }

        var entries = new List<WentEntry>();

        foreach (var line in lines.Where(line => line.Length > 0))
        {
            if (WentLog.Parse(line) is not { } entry)
            {
                _log($"{path} has a line that can't be read, so where things went starts empty and the file is left as it is");
                return null;
            }

            entries.Add(entry);
        }

        return entries;
    }

    private static string Safe(string saveKey)
    {
        var bad = Path.GetInvalidFileNameChars().Concat(new[] { '/', '\\', ':' }).ToHashSet();

        return new string(saveKey.Select(c => bad.Contains(c) ? '_' : c).ToArray());
    }
}

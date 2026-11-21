using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Companionship.Core;

namespace Companionship.Adapters;

/// <summary>
/// Keeps Where things went and each job's Last line in two text files per save, named after the save. A file it
/// can't read is left alone: it is never written over while that save is loaded, so a bad read can't wipe the
/// week's lines.
/// </summary>
public sealed class WentLogOnDisk
{
    private readonly string _folder;
    private readonly SaveFile<WentEntry> _went;
    private readonly SaveFile<DoneAt> _last;

    public WentLogOnDisk(string folder, Action<string> log)
    {
        _folder = folder;
        _went = new SaveFile<WentEntry>(folder, "where things went", WentLog.Parse, WentLog.ToLine, log);
        _last = new SaveFile<DoneAt>(folder, "when each job was last done", LastDone.Parse, LastDone.ToLine, log);
    }

    /// <summary>
    /// Loads the save's files, or starts empty for a save with none yet. A null key (no save loaded) empties both and
    /// writes nothing.
    /// </summary>
    public void Load(string? saveKey, WentLog went, LastDone last)
    {
        var name = saveKey == null ? null : Safe(saveKey);

        went.Load(_went.Load(name == null ? null : Path.Combine(_folder, name + ".txt")));
        _went.Loaded(went.Version);
        last.Load(_last.Load(name == null ? null : Path.Combine(_folder, name + ".last.txt")));
        _last.Loaded(last.Version);
    }

    /// <summary>Writes each file when something in it changed since the last load or write.</summary>
    public void Save(WentLog went, LastDone last)
    {
        _went.Save(went.All, went.Version);
        _last.Save(last.All, last.Version);
    }

    private static string Safe(string saveKey)
    {
        var bad = Path.GetInvalidFileNameChars().Concat(new[] { '/', '\\', ':' }).ToHashSet();

        return new string(saveKey.Select(c => bad.Contains(c) ? '_' : c).ToArray());
    }

    /// <summary>One per-save file: one line per entry, read whole and written whole through a temp file.</summary>
    private sealed class SaveFile<T> where T : class
    {
        private readonly string _folder;
        private readonly string _what;
        private readonly Func<string, T?> _parse;
        private readonly Func<T, string> _toLine;
        private readonly Action<string> _log;
        private string? _path;
        private bool _isUnreadable;
        private int _savedVersion;

        public SaveFile(string folder, string what, Func<string, T?> parse, Func<T, string> toLine, Action<string> log)
        {
            _folder = folder;
            _what = what;
            _parse = parse;
            _toLine = toLine;
            _log = log;
        }

        /// <summary>The file's entries, none for a missing file or a null path. A file it can't read loads as none and is kept.</summary>
        public IReadOnlyList<T> Load(string? path)
        {
            _path = path;
            _isUnreadable = false;

            if (path == null) return Array.Empty<T>();

            var entries = Read(path);

            _isUnreadable = entries == null;

            return entries ?? Array.Empty<T>();
        }

        /// <summary>What was loaded counts as saved.</summary>
        public void Loaded(int version) => _savedVersion = version;

        public void Save(IEnumerable<T> entries, int version)
        {
            if (_path == null || _isUnreadable || version == _savedVersion) return;

            try
            {
                var temp = _path + ".tmp";

                Directory.CreateDirectory(_folder);
                File.WriteAllLines(temp, entries.Select(_toLine));
                File.Move(temp, _path, true);
                _savedVersion = version;
            }
            catch (Exception e)
            {
                _log($"couldn't write {_what} to {_path}: {e.Message}");
            }
        }

        /// <summary>The file's entries, none for a missing file, or null when it can't be read or a line is bad.</summary>
        private IReadOnlyList<T>? Read(string path)
        {
            string[] lines;

            try
            {
                if (!File.Exists(path)) return Array.Empty<T>();

                lines = File.ReadAllLines(path);
            }
            catch (Exception e)
            {
                _log($"couldn't read {path}, so {_what} starts empty and the file is left as it is: {e.Message}");
                return null;
            }

            var entries = new List<T>();

            foreach (var line in lines.Where(line => line.Length > 0))
            {
                if (_parse(line) is not { } entry)
                {
                    _log($"{path} has a line that can't be read, so {_what} starts empty and the file is left as it is");
                    return null;
                }

                entries.Add(entry);
            }

            return entries;
        }
    }
}

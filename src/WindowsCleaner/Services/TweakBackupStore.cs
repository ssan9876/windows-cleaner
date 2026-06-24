using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using WindowsCleaner.Models;

namespace WindowsCleaner.Services;

/// <summary>Records the pre-tweak state of each registry value so changes can be reverted.</summary>
public sealed class TweakBackupStore
{
    private readonly string _path;
    private Dictionary<string, Entry> _entries = new();

    public TweakBackupStore()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "WindowsCleaner");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "tweak-backup.json");
        Load();
    }

    public sealed class Entry
    {
        public bool Existed { get; set; }
        public int Kind { get; set; }
        public string? Value { get; set; } // string-encoded original value
    }

    private static string KeyOf(RegistryOp op) => $"{op.Hive}|{op.SubKey}|{op.ValueName}";

    private void Load()
    {
        try
        {
            if (File.Exists(_path))
                _entries = JsonSerializer.Deserialize<Dictionary<string, Entry>>(File.ReadAllText(_path)) ?? new();
        }
        catch { _entries = new(); }
    }

    private void Save()
    {
        try
        {
            File.WriteAllText(_path, JsonSerializer.Serialize(_entries,
                new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { /* best effort */ }
    }

    /// <summary>Capture the current value of an op (only once — the first, pristine state).</summary>
    public void CaptureIfAbsent(RegistryOp op)
    {
        string k = KeyOf(op);
        if (_entries.ContainsKey(k)) return;

        using var baseKey = op.OpenBaseKey();
        using var sub = baseKey.OpenSubKey(op.SubKey, writable: false);
        object? current = sub?.GetValue(op.ValueName, null);

        _entries[k] = current is null
            ? new Entry { Existed = false }
            : new Entry { Existed = true, Kind = (int)(sub!.GetValueKind(op.ValueName)), Value = current.ToString() };
        Save();
    }

    /// <summary>Restore an op to its captured pre-tweak state, then forget the backup.</summary>
    public void Restore(RegistryOp op)
    {
        string k = KeyOf(op);
        if (!_entries.TryGetValue(k, out var e)) return;

        using var baseKey = op.OpenBaseKey();
        if (!e.Existed)
        {
            using var sub = baseKey.OpenSubKey(op.SubKey, writable: true);
            try { sub?.DeleteValue(op.ValueName, throwOnMissingValue: false); } catch { }
        }
        else
        {
            using var sub = baseKey.CreateSubKey(op.SubKey);
            var kind = (RegistryValueKind)e.Kind;
            object value = kind == RegistryValueKind.DWord
                ? int.Parse(e.Value ?? "0")
                : (object)(e.Value ?? "");
            try { sub?.SetValue(op.ValueName, value, kind); } catch { }
        }

        _entries.Remove(k);
        Save();
    }

    public bool HasBackup(RegistryOp op) => _entries.ContainsKey(KeyOf(op));
}

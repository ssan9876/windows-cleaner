using System.IO;
using System.Runtime.InteropServices;
using WindowsCleaner.Models;

namespace WindowsCleaner.Services;

/// <summary>Defines junk categories and performs sizing / deletion.</summary>
public sealed class JunkScanner
{
    public static List<CleanupCategory> BuildCategories()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string temp = Path.GetTempPath();
        string windir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);

        var list = new List<CleanupCategory>
        {
            new()
            {
                Name = "User temporary files",
                Description = "Per-user %TEMP% folder. Files in use are skipped.",
                Directories = new[] { temp },
            },
            new()
            {
                Name = "Windows temporary files",
                Description = @"C:\Windows\Temp — system scratch files.",
                Directories = new[] { Path.Combine(windir, "Temp") },
            },
            new()
            {
                Name = "Windows Update cache",
                Description = "Downloaded update payloads (SoftwareDistribution). Safe to clear; updates re-download if needed.",
                Directories = new[] { Path.Combine(windir, "SoftwareDistribution", "Download") },
            },
            new()
            {
                Name = "Delivery Optimization files",
                Description = "Peer-to-peer update cache.",
                Directories = new[] { Path.Combine(windir, "SoftwareDistribution", "DeliveryOptimization") },
            },
            new()
            {
                Name = "Prefetch data",
                Description = "Boot/app launch prefetch. Rebuilds automatically.",
                Directories = new[] { Path.Combine(windir, "Prefetch") },
            },
            new()
            {
                Name = "Windows error reports",
                Description = "Crash dumps and WER queued reports.",
                Directories = new[]
                {
                    Path.Combine(local, "Microsoft", "Windows", "WER"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Microsoft", "Windows", "WER"),
                },
            },
            new()
            {
                Name = "Thumbnail cache",
                Description = "Explorer thumbnail database. Rebuilds on demand.",
                Directories = new[] { Path.Combine(local, "Microsoft", "Windows", "Explorer") },
            },
            new()
            {
                Name = "Microsoft Edge cache",
                Description = "Edge browser cache. Risky: may sign you out of some sites.",
                Risky = true,
                Directories = new[]
                {
                    Path.Combine(local, "Microsoft", "Edge", "User Data", "Default", "Cache"),
                    Path.Combine(local, "Microsoft", "Edge", "User Data", "Default", "Code Cache"),
                },
            },
            new()
            {
                Name = "Google Chrome cache",
                Description = "Chrome browser cache. Risky: may sign you out of some sites.",
                Risky = true,
                Directories = new[]
                {
                    Path.Combine(local, "Google", "Chrome", "User Data", "Default", "Cache"),
                    Path.Combine(local, "Google", "Chrome", "User Data", "Default", "Code Cache"),
                },
            },
            new()
            {
                Name = "Recycle Bin",
                Description = "Permanently empties the Recycle Bin for all drives.",
                Kind = CleanupKind.RecycleBin,
                Risky = true,
            },
        };
        return list;
    }

    /// <summary>Computes size + file count for a category without deleting anything.</summary>
    public ScanResult Scan(CleanupCategory cat)
    {
        if (cat.Kind == CleanupKind.RecycleBin)
        {
            var info = new NativeMethods.SHQUERYRBINFO { cbSize = Marshal.SizeOf<NativeMethods.SHQUERYRBINFO>() };
            int hr = NativeMethods.SHQueryRecycleBin(null, ref info);
            return hr == 0 ? new ScanResult(info.i64Size, (int)info.i64NumItems) : new ScanResult(0, 0);
        }

        long bytes = 0;
        int count = 0;
        DateTime cutoff = cat.MinAgeDays > 0 ? DateTime.Now.AddDays(-cat.MinAgeDays) : DateTime.MinValue;

        foreach (var dir in cat.Directories)
        {
            foreach (var file in EnumerateFiles(dir))
            {
                try
                {
                    var fi = new FileInfo(file);
                    if (cat.MinAgeDays > 0 && fi.LastWriteTime > cutoff) continue;
                    bytes += fi.Length;
                    count++;
                }
                catch { /* inaccessible — ignore */ }
            }
        }
        return new ScanResult(bytes, count);
    }

    /// <summary>Deletes a category's files. Returns bytes freed and any errors.</summary>
    public CleanResult Clean(CleanupCategory cat)
    {
        if (cat.Kind == CleanupKind.RecycleBin)
        {
            const NativeMethods.RecycleFlags flags =
                NativeMethods.RecycleFlags.SHERB_NOCONFIRMATION |
                NativeMethods.RecycleFlags.SHERB_NOPROGRESSUI |
                NativeMethods.RecycleFlags.SHERB_NOSOUND;
            long before = cat.SizeBytes;
            // Return code can be non-zero when the bin is already empty; treat that as success.
            _ = NativeMethods.SHEmptyRecycleBin(IntPtr.Zero, null, flags);
            return new CleanResult(before, 0);
        }

        long freed = 0;
        int errors = 0;
        DateTime cutoff = cat.MinAgeDays > 0 ? DateTime.Now.AddDays(-cat.MinAgeDays) : DateTime.MinValue;

        foreach (var dir in cat.Directories)
        {
            foreach (var file in EnumerateFiles(dir))
            {
                try
                {
                    var fi = new FileInfo(file);
                    if (cat.MinAgeDays > 0 && fi.LastWriteTime > cutoff) continue;
                    long len = fi.Length;
                    fi.Attributes = FileAttributes.Normal;
                    fi.Delete();
                    freed += len;
                }
                catch { errors++; /* locked / in use — skip */ }
            }

            // Remove now-empty subdirectories (leave the root intact).
            TryRemoveEmptyDirs(dir);
        }
        return new CleanResult(freed, errors);
    }

    private static IEnumerable<string> EnumerateFiles(string root)
    {
        if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) yield break;

        IEnumerable<string> files;
        try
        {
            files = Directory.EnumerateFiles(root, "*", new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.ReparsePoint, // don't follow junctions/symlinks
            });
        }
        catch { yield break; }

        foreach (var f in files) yield return f;
    }

    private static void TryRemoveEmptyDirs(string root)
    {
        if (!Directory.Exists(root)) return;
        try
        {
            foreach (var dir in Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories)
                                         .OrderByDescending(d => d.Length))
            {
                try
                {
                    if (!Directory.EnumerateFileSystemEntries(dir).Any())
                        Directory.Delete(dir, false);
                }
                catch { /* ignore */ }
            }
        }
        catch { /* ignore */ }
    }
}

public readonly record struct ScanResult(long Bytes, int FileCount);
public readonly record struct CleanResult(long BytesFreed, int Errors);

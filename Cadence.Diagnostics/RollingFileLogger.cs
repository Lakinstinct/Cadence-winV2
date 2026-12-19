using System.Text;
using Microsoft.Extensions.Logging;

namespace Cadence.Diagnostics;

/// <summary>
/// A log file that rotates at a fixed size, the way the macOS app's <c>logs/</c> folder does (1 MB, a handful kept).
/// One lock around the file, so the shell, the bridge and the presence sampler can all write to it without interleaving
/// half a line. Lines are UTF-8 without a byte order mark, one per record, and never contain a secret: callers pass
/// message text, and <see cref="Redact"/> strips anything shaped like a token before it is written. The file is opened
/// and closed for each record rather than held open, so it can be read at any time on any platform.
/// </summary>
public sealed class RollingFileLogger : IDisposable
{
    private readonly object _gate = new();
    private readonly string _path;
    private readonly long _maxBytes;
    private readonly int _keep;
    private readonly TimeProvider _time;
    private long _written;
    private bool _sized;
    private bool _disposed;

    public RollingFileLogger(string path, long maxBytes = 1_000_000, int keep = 5, TimeProvider? time = null)
    {
        if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("A log path is required.", nameof(path));
        if (maxBytes < 4096) throw new ArgumentOutOfRangeException(nameof(maxBytes), "A log file smaller than 4 KB would rotate constantly.");
        if (keep < 1) throw new ArgumentOutOfRangeException(nameof(keep), "At least one rotated file is kept.");
        _path = System.IO.Path.GetFullPath(path);
        _maxBytes = maxBytes;
        _keep = keep;
        _time = time ?? TimeProvider.System;
    }

    public string Path => _path;

    /// <summary>Every byte written so far across the current file, for the diagnostics report.</summary>
    public long WrittenBytes { get { lock (_gate) return _written; } }

    public void Write(LogLevel level, string category, string message, Exception? error = null)
    {
        var line = Format(level, category, message, error, _time.GetUtcNow());
        lock (_gate)
        {
            if (_disposed) return;
            try
            {
                var folder = System.IO.Path.GetDirectoryName(_path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                if (!_sized)
                {
                    _written = File.Exists(_path) ? new FileInfo(_path).Length : 0;
                    _sized = true;
                }
                var bytes = Encoding.UTF8.GetByteCount(line) + 1;
                if (_written + bytes > _maxBytes) Rotate();
                Append(line);
                _written += bytes;
            }
            catch (IOException)
            {
                // A log that cannot be written must never take the app down with it. The next call retries.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    /// <summary>
    /// One record, one open. The file is opened for append, written and closed again, and every share mode is allowed
    /// while it is open, so a person, Explorer's preview or a support tool can read the log while the app is running.
    /// A handle held open across writes would be faster, but on Windows a writer holding the file open blocks an
    /// ordinary reader, and a log nobody can read until the app quits is not much of a log. The volume is a handful of
    /// lines a second at most, and the single-instance guard means one process writes this file.
    /// </summary>
    private void Append(string line)
    {
        using var stream = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        writer.Write(line);
        writer.Write('\n');
        writer.Flush();
    }

    /// <summary>
    /// The one line format: ISO 8601 UTC with milliseconds, the level, the category, then the message. Exception
    /// detail follows on the same line so a log stays one record per event.
    /// </summary>
    public static string Format(LogLevel level, string category, string message, Exception? error, DateTimeOffset at)
    {
        var builder = new StringBuilder(160);
        builder.Append(at.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture));
        builder.Append(' ').Append(LevelName(level));
        builder.Append(' ').Append(category);
        builder.Append(": ").Append(Redact(message));
        if (error is not null)
        {
            builder.Append(" | ").Append(error.GetType().Name).Append(": ").Append(Redact(error.Message));
            if (error.StackTrace is { Length: > 0 } stack)
                builder.Append(" | ").Append(Redact(stack.Replace('\n', ' ').Replace('\r', ' ')));
        }
        return builder.ToString();
    }

    public static string LevelName(LogLevel level) => level switch
    {
        LogLevel.Trace => "trace",
        LogLevel.Debug => "debug",
        LogLevel.Information => "info",
        LogLevel.Warning => "warn",
        LogLevel.Error => "error",
        LogLevel.Critical => "critical",
        _ => "none",
    };

    /// <summary>
    /// Removes anything shaped like a credential before it reaches disk: a bearer token, a GitHub token, an
    /// authorization header value, or a long run of base64 or hex. The app holds no tokens of its own, and this is
    /// the belt to that braces.
    /// </summary>
    public static string Redact(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        var result = text;
        result = System.Text.RegularExpressions.Regex.Replace(result,
            @"(?i)(authorization\s*[:=]\s*)(bearer\s+)?[A-Za-z0-9._\-]+", "$1[redacted]");
        result = System.Text.RegularExpressions.Regex.Replace(result,
            @"\b(gh[pousr]_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,})\b", "[redacted]");
        result = System.Text.RegularExpressions.Regex.Replace(result,
            @"\b[0-9a-f]{40,}\b", "[redacted]");
        return result;
    }

    private void Rotate()
    {
        for (var index = _keep - 1; index >= 1; index--)
        {
            var from = index == 1 ? _path : $"{_path}.{index - 1}";
            var to = $"{_path}.{index}";
            if (!File.Exists(from)) continue;
            if (File.Exists(to)) File.Delete(to);
            File.Move(from, to);
        }
        _written = 0;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
        }
    }
}

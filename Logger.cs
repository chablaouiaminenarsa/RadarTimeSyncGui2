namespace RadarTimeSync.GUI;

/// <summary>
/// Thread-safe logger that writes to the console (with colour) and to a
/// daily rotating log file under a "logs" sub-folder next to the executable.
///
/// Log file name format : logs/radar-YYYY-MM-DD.log
/// Log line format      : [YYYY-MM-DD HH:mm:ss.fff] [LEVEL]  message
/// </summary>
internal static class Logger
{
    // ── Configuration ─────────────────────────────────────────────────────────

    private static readonly string LogDir =
        Path.Combine(AppContext.BaseDirectory, "logs");

    // ── State ─────────────────────────────────────────────────────────────────

    private static readonly object _lock = new();
    private static string  _currentLogPath = "";
    private static StreamWriter? _writer;

    // ── Public API ────────────────────────────────────────────────────────────

    public static void Info (string msg) => Log("INFO ", ConsoleColor.DarkCyan,  msg);
    public static void Ok   (string msg) => Log("OK   ", ConsoleColor.Green,     msg);
    public static void Warn (string msg) => Log("WARN ", ConsoleColor.Yellow,    msg);
    public static void Error(string msg) => Log("ERROR", ConsoleColor.Red,       msg);

    /// <summary>Write a visual section separator — console only (not to file).</summary>
    public static void Separator()
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("  " + new string('─', 60));
        Console.ResetColor();
    }

    /// <summary>
    /// Write a session header block to both console and file, marking the
    /// start of a new invocation (command, radar IP, timestamp).
    /// </summary>
    public static void SessionHeader(string command, string radarIp, int port)
    {
        string ts    = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        string line  = $"[SESSION] {ts}  cmd={command}  radar={radarIp}:{port}";
        string ruler = new string('=', 70);

        // Console
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine();
        Console.WriteLine("  " + ruler);
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"  {line}");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("  " + ruler);
        Console.ResetColor();

        // File
        WriteToFile(ruler);
        WriteToFile(line);
        WriteToFile(ruler);
    }

    public static void Flush()
    {
        lock (_lock) { _writer?.Flush(); }
    }

    // ── Core ──────────────────────────────────────────────────────────────────

    private static void Log(string level, ConsoleColor color, string msg)
    {
        var now      = DateTime.Now;
        string ts    = now.ToString("yyyy-MM-dd HH:mm:ss.fff");
        string fileLine = $"[{ts}] [{level}]  {msg}";

        // Console output
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write($"  {now:HH:mm:ss}  ");
        Console.ForegroundColor = color;
        Console.Write($"[{level}]  ");
        Console.ResetColor();
        Console.WriteLine(msg);

        // File output
        WriteToFile(fileLine);
    }

    private static void WriteToFile(string line)
    {
        lock (_lock)
        {
            EnsureWriter();
            try
            {
                _writer!.WriteLine(line);
                _writer.Flush();
            }
            catch
            {
                // Never crash the program because of a logging failure.
            }
        }
    }

    /// <summary>
    /// Opens (or rotates) the log file writer for today's date.
    /// Must be called inside <see cref="_lock"/>.
    /// </summary>
    private static void EnsureWriter()
    {
        string todayPath = Path.Combine(LogDir,
            $"radar-{DateTime.Now:yyyy-MM-dd}.log");

        if (_currentLogPath == todayPath && _writer != null)
            return; // already open for today

        // Close previous writer (day roll-over or first open)
        _writer?.Flush();
        _writer?.Dispose();
        _writer = null;

        try
        {
            Directory.CreateDirectory(LogDir);
            _writer          = new StreamWriter(todayPath, append: true) { AutoFlush = false };
            _currentLogPath  = todayPath;
        }
        catch
        {
            // Silently swallow — console output still works.
        }
    }
}

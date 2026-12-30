using System.IO;
using System.Text;
using SnipShot.Core;

namespace SnipShot.Services;

/// <summary>Tiny file logger: %LOCALAPPDATA%\SnipShot\logs\snipshot.log (rotates at ~1 MB). Used for testing and bug reports.</summary>
internal static class Logger
{
    private static readonly object Gate = new();

    public static string LogDirectory { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppInfo.Name, "logs");

    public static string LogFilePath => Path.Combine(LogDirectory, "snipshot.log");

    public static void Info(string message) => Write("INFO ", message);
    public static void Warn(string message) => Write("WARN ", message);

    public static void Error(string message, Exception? ex = null)
        => Write("ERROR", ex is null ? message : $"{message}{Environment.NewLine}{ex}");

    private static void Write(string level, string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(LogDirectory);
                var info = new FileInfo(LogFilePath);
                if (info.Exists && info.Length > 1_000_000)
                    File.Move(LogFilePath, LogFilePath + ".old", overwrite: true);

                var line = new StringBuilder()
                    .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                    .Append(" [").Append(level).Append("] ")
                    .Append(message)
                    .AppendLine();
                File.AppendAllText(LogFilePath, line.ToString());
            }
        }
        catch
        {
            // logging must never crash the app
        }
    }
}

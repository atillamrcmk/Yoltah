using System.Diagnostics;
using System.IO;

namespace Yoltah.Desktop;

static class StartupLog
{
    private static readonly long FirstMark = Environment.TickCount64;
    private static readonly List<string> Lines = [];

    public static bool Enabled { get; set; }

    public static void Mark(string name)
    {
        if (!Enabled)
            return;
        var process = Process.GetCurrentProcess();
        var sinceProcess = (DateTime.UtcNow - process.StartTime.ToUniversalTime()).TotalMilliseconds;
        Lines.Add($"{sinceProcess,8:0} ms süreç  {Environment.TickCount64 - FirstMark,6} ms kod  {name}");
    }

    public static void Write(string directory)
    {
        if (!Enabled)
            return;
        Directory.CreateDirectory(directory);
        File.WriteAllLines(Path.Combine(directory, "acilis-olcum.txt"), Lines);
    }
}

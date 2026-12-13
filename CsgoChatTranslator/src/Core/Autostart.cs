using System.Diagnostics;
using Microsoft.Win32;

namespace CsgoChatTranslator;

/// <summary>
/// "Start when the game starts". Windows has no per-user hook for a program starting, so a small
/// copy of this app with no window runs from sign-in, waits for the game and then starts the app.
/// </summary>
public static class Autostart
{
    public const string WatchArgument = "--watch";

    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "CsgoChatTranslator";
    private const string WatchMutexName = @"Local\CsgoChatTranslatorWatch";
    private const string StopEventName = @"Local\CsgoChatTranslatorWatchStop";

    public static bool Enabled
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey);
                return key?.GetValue(ValueName) is string;
            }
            catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException)
            {
                return false;
            }
        }
    }

    /// <summary>Adds or removes the sign-in entry and starts or stops the watcher now. False when it could not.</summary>
    public static bool Set(bool on)
    {
        var exe = Environment.ProcessPath;
        if (exe is null) return false;

        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (on)
            {
                key.SetValue(ValueName, $"\"{exe}\" {WatchArgument}");
                Process.Start(new ProcessStartInfo(exe) { ArgumentList = { WatchArgument }, UseShellExecute = false })?.Dispose();
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
                using var stop = new EventWaitHandle(false, EventResetMode.ManualReset, StopEventName);
                stop.Set();
            }
            return true;
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException
            or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    /// <summary>The watcher itself: starts the app each time the game goes from closed to running.</summary>
    public static void RunWatcher(string gameProcess, string? configDirectory)
    {
        using var single = new Mutex(true, WatchMutexName, out var isFirst);
        if (!isFirst) return;

        var exe = Environment.ProcessPath;
        if (exe is null) return;

        using var stop = new EventWaitHandle(false, EventResetMode.ManualReset, StopEventName);
        var wasRunning = false;
        do
        {
            var running = GameWatcher.IsProcessRunning(gameProcess);

            // Once per game session, so quitting the app by hand mid-game does not bring it back.
            if (running && !wasRunning) StartApp(exe, configDirectory);
            wasRunning = running;
        }
        while (!stop.WaitOne(2000));
    }

    private static void StartApp(string exe, string? configDirectory)
    {
        var start = new ProcessStartInfo(exe) { UseShellExecute = false };
        start.ArgumentList.Add("--quiet");
        if (configDirectory is not null)
        {
            start.ArgumentList.Add("--config");
            start.ArgumentList.Add(configDirectory);
        }

        try
        {
            Process.Start(start)?.Dispose();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // The exe was moved or deleted. Try again at the next game start.
        }
    }
}

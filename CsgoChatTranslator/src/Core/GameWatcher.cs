using System.Diagnostics;

namespace CsgoChatTranslator;

/// <summary>
/// Tells when the game has closed. It only counts as closed after it was seen running,
/// so starting the app before the game never looks like the game closing.
/// </summary>
public sealed class GameWatcher(Func<bool> isRunning, int missesNeeded = 2)
{
    private bool _seen;
    private int _misses;

    /// <summary>The game was running earlier and is gone now. False again once it is back.</summary>
    public bool Closed { get; private set; }

    public void Poll()
    {
        if (isRunning())
        {
            _seen = true;
            _misses = 0;
            Closed = false;
            return;
        }

        // One missed check is not enough: the process list can be read mid-restart.
        if (_seen && ++_misses >= missesNeeded) Closed = true;
    }

    public static bool IsProcessRunning(string name)
    {
        name = name.Trim();
        if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
        if (name.Length == 0) return true;

        try
        {
            var found = Process.GetProcessesByName(name);
            foreach (var process in found) process.Dispose();
            return found.Length > 0;
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // The process list could not be read. Never close the app on a guess.
            return true;
        }
    }
}

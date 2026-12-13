namespace CsgoChatTranslator;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var directory = Settings.DefaultDirectory;
        var configIndex = Array.IndexOf(args, "--config");
        var customConfig = configIndex >= 0 && configIndex + 1 < args.Length;
        if (customConfig) directory = args[configIndex + 1];

        // "--autostart on|off": the same switch as the tray menu item, for setups without a mouse.
        var autostartIndex = Array.IndexOf(args, "--autostart");
        if (autostartIndex >= 0 && autostartIndex + 1 < args.Length)
        {
            var on = args[autostartIndex + 1].Equals("on", StringComparison.OrdinalIgnoreCase);
            if (!Autostart.Set(on)) Environment.ExitCode = 1;
            return;
        }

        if (args.Contains(Autostart.WatchArgument))
        {
            Autostart.RunWatcher(Settings.Load(directory).GameProcess, customConfig ? directory : null);
            return;
        }

        using var instance = new Mutex(true, @"Local\CsgoChatTranslator", out var isFirstInstance);
        if (!isFirstInstance) return;

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp(Settings.Load(directory), args.Contains("--quiet"), args.Contains("--setup")));
    }
}

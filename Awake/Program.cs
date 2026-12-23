namespace Awake;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--self-test"])
        {
            try
            {
                using var power = new PowerController();
                _ = SessionLock.IsLocked();
                bool active = power.Apply(true, false, false);
                bool display = power.Apply(true, true, false);
                bool released = power.Apply(false, false, false);
                return active && display && released ? 0 : 1;
            }
            catch { return 1; }
        }
        using var instance = new Mutex(true, @"Local\StandaloneAwake.Tray", out bool created);
        if (!created) return 0;
        ApplicationConfiguration.Initialize();
        using var context = new TrayContext();
        Application.Run(context);
        return 0;
    }
}

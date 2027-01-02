using Microsoft.UI.Xaml;

namespace Awake.Modern;

public partial class App : Application
{
    private const string InstanceName = @"Local\Awake.Modern.Instance";
    private const string ActivationName = @"Local\Awake.Modern.Activate";
    private MainWindow? window;
    private Mutex? instance;
    private EventWaitHandle? activation;
    private RegisteredWaitHandle? activationWait;
    public App() => InitializeComponent();
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        // Create the activation event first so a simultaneous launch can signal it
        // even while the first window is still being initialized.
        activation = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationName);
        instance = new Mutex(false, InstanceName);
        bool ownsInstance;
        try
        {
            ownsInstance = instance.WaitOne(0);
        }
        catch (AbandonedMutexException)
        {
            // The previous process ended without releasing the mutex.
            ownsInstance = true;
        }
        if (!ownsInstance)
        {
            activation.Set();
            activation.Dispose();
            activation = null;
            instance.Dispose();
            instance = null;
            Exit();
            return;
        }
        window = new MainWindow();
        bool startInTray = string.Equals(args.Arguments, StartupRegistration.StartupArgument, StringComparison.OrdinalIgnoreCase) ||
            Array.Exists(Environment.GetCommandLineArgs(), argument =>
                string.Equals(argument, StartupRegistration.StartupArgument, StringComparison.OrdinalIgnoreCase));
        if (!startInTray) window.Activate();
        activationWait = ThreadPool.RegisterWaitForSingleObject(activation, (_, _) =>
            window.DispatcherQueue.TryEnqueue(window.ShowWindow), null, Timeout.Infinite, false);
    }

    internal void ExitApp()
    {
        activationWait?.Unregister(null);
        activation?.Dispose();
        if (instance is not null)
        {
            instance.ReleaseMutex();
            instance.Dispose();
        }
        Exit();
    }
}

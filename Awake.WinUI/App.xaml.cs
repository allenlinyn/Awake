using Microsoft.UI.Xaml;

namespace Awake.Modern;

public partial class App : Application
{
#if DEBUG
    private const string InstanceName = @"Local\Awake.Modern.Debug.Instance";
    private const string ActivationName = @"Local\Awake.Modern.Debug.Activate";
#else
    private const string InstanceName = @"Local\Awake.Modern.Instance";
    private const string ActivationName = @"Local\Awake.Modern.Activate";
#endif
    private MainWindow? window;
    private Mutex? instance;
    private EventWaitHandle? activation;
    private RegisteredWaitHandle? activationWait;
    public App() => InitializeComponent();
    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        instance = new Mutex(true, InstanceName, out bool created);
        if (!created)
        {
            for (int i = 0; i < 20; i++)
            {
                try
                {
                    using var existing = EventWaitHandle.OpenExisting(ActivationName);
                    existing.Set();
                    break;
                }
                catch (WaitHandleCannotBeOpenedException) { Thread.Sleep(50); }
            }
            instance.Dispose();
            Exit();
            return;
        }
        activation = new EventWaitHandle(false, EventResetMode.AutoReset, ActivationName);
        window = new MainWindow();
        window.Activate();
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

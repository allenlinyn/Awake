using Forms = System.Windows.Forms;
using Awake.Core;
using Awake.Modern.Services;

namespace Awake.Modern;

// The notification icon owns a WinForms message loop. Its menu is rendered by WinUI.
internal sealed class TrayService : IDisposable
{
    private readonly Thread thread;
    private readonly TaskCompletionSource<Forms.Control> ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Forms.Control? dispatcher;
    private Forms.NotifyIcon? tray;
    private TrayIcons? icons;
    private bool disposed;

    public TrayService(Action show, Action<int, int> showMenu)
    {
        thread = new Thread(() => Run(show, showMenu)) { IsBackground = true, Name = "Awake tray" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        dispatcher = ready.Task.GetAwaiter().GetResult();
    }

    private void Run(Action show, Action<int, int> showMenu)
    {
        try
        {
            using var control = new Forms.Control();
            _ = control.Handle;
            using var localIcons = new TrayIcons();
            icons = localIcons;
            using var localTray = new Forms.NotifyIcon { Icon = localIcons.ForMode(SessionMode.Off), Text = $"Awake · {Strings.Get("Inactive")}", Visible = true };
            tray = localTray;
            tray.MouseDoubleClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) show(); };
            tray.MouseUp += (_, e) =>
            {
                if (e.Button == Forms.MouseButtons.Right)
                {
                    var point = Forms.Cursor.Position;
                    showMenu(point.X, point.Y);
                }
            };
            ready.TrySetResult(control);
            Forms.Application.Run();
            localTray.Visible = false;
        }
        catch (Exception ex) { ready.TrySetException(ex); }
    }

    public void Update(SessionMode mode, bool keepDisplay, string description)
    {
        if (disposed || dispatcher is null) return;
        try
        {
            dispatcher.BeginInvoke(new Action(() =>
            {
                if (tray is null || icons is null) return;
                tray.Icon = icons.ForMode(mode);
                tray.Text = $"Awake · {description}{(mode != SessionMode.Off && keepDisplay ? " · " + Strings.Get("DisplayOn") : "")}";
            }));
        }
        catch (InvalidOperationException) { }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        if (dispatcher is not null)
        {
            try
            {
                dispatcher.BeginInvoke(new Action(() =>
                {
                    if (tray is not null) tray.Visible = false;
                    Forms.Application.ExitThread();
                }));
            }
            catch (InvalidOperationException) { }
        }
        thread.Join(TimeSpan.FromSeconds(5));
    }
}

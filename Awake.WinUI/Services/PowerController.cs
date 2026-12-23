using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using Awake.Core;

namespace Awake.Modern.Services;

// SetThreadExecutionState applies to the calling thread. All calls use this worker.
internal sealed class PowerController : IDisposable
{
    private readonly BlockingCollection<(uint Flags, TaskCompletionSource<bool> Result)> requests = new();
    private readonly Thread worker;
    private bool disposed;

    [DllImport("kernel32.dll")]
    private static extern uint SetThreadExecutionState(uint flags);

    public PowerController()
    {
        worker = new Thread(Run) { IsBackground = true, Name = "Awake power requests" };
        worker.Start();
    }

    public bool Apply(bool active, bool displayOn, bool locked)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        var result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        requests.Add((ExecutionFlags.ForSession(active, displayOn, locked), result));
        return result.Task.GetAwaiter().GetResult();
    }

    private void Run()
    {
        try
        {
            foreach (var request in requests.GetConsumingEnumerable())
            {
                try { request.Result.TrySetResult(SetThreadExecutionState(request.Flags) != 0); }
                catch (Exception ex) { request.Result.TrySetException(ex); }
            }
        }
        finally
        {
            SetThreadExecutionState(ExecutionFlags.Continuous);
        }
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        requests.CompleteAdding();
        worker.Join();
        requests.Dispose();
    }
}

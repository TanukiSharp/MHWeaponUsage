using System;
using System.Threading;

namespace MHWWeaponUsage;

/// <summary>
/// Debounces an action: every call to <see cref="Reset"/> restarts the delay, and the action runs
/// on the synchronization context captured at construction time once the delay elapses undisturbed.
/// </summary>
public sealed class Throttler : IDisposable
{
    private readonly TimerCallback callback;
    private readonly int timeBuffer;

    private Timer? timer;

    public Throttler(Action action, int timeBuffer)
    {
        ArgumentNullException.ThrowIfNull(action);

        SynchronizationContext context = SynchronizationContext.Current
            ?? throw new InvalidOperationException($"A '{nameof(Throttler)}' must be created on a thread that has a synchronization context.");

        var post = new SendOrPostCallback(_ => action());

        callback = _ => context.Post(post, null);
        this.timeBuffer = timeBuffer;
    }

    public void Reset()
    {
        if (timer is null)
            timer = new Timer(callback, null, timeBuffer, Timeout.Infinite);
        else
            timer.Change(timeBuffer, Timeout.Infinite);
    }

    public void Dispose()
    {
        timer?.Dispose();
        timer = null;
    }
}

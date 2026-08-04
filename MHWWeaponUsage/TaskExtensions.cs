using System;
using System.Threading;
using System.Threading.Tasks;

namespace MHWWeaponUsage;

public static class TaskExtensions
{
    /// <summary>
    /// Observes a task without awaiting it.
    /// Failures are reported to <paramref name="onError"/> when provided, and left unhandled otherwise.
    /// </summary>
    public static async void Forget(this Task task, Action<Exception>? onError = null)
    {
        ArgumentNullException.ThrowIfNull(task);

        try
        {
            if (ExecutionContext.IsFlowSuppressed() == false)
                ExecutionContext.SuppressFlow();

            await task;
        }
        catch (Exception ex) when (onError is not null)
        {
            onError(ex);
        }
    }
}

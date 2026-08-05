using System.Threading;

namespace MHWildsSaveUtils;

public class SaveDataChangedEventArgs(string saveDataFullFilename, CancellationToken cancellationToken) : EventArgs
{
    public string SaveDataFullFilename { get; } = saveDataFullFilename;
    public CancellationToken CancellationToken { get; } = cancellationToken;
}

/// <summary>
/// Watches a save data file and raises an event when the game rewrites it.
/// </summary>
public sealed class SaveDataFileMonitor : IDisposable
{
    private readonly int delay;
    private readonly SynchronizationContext? synchronizationContext = SynchronizationContext.Current;

    private FileSystemWatcher? watcher;

    public string SaveDataFullFilename { get; }
    public event EventHandler<SaveDataChangedEventArgs>? SaveDataFileChanged;

    public SaveDataFileMonitor(WildsSaveDataInfo saveDataInfo, int delay = 500)
        : this(saveDataInfo.SaveDataFullFilename, delay)
    {
    }

    public SaveDataFileMonitor(string saveDataFullFilename, int delay = 500)
    {
        ArgumentNullException.ThrowIfNull(saveDataFullFilename);

        if (File.Exists(saveDataFullFilename) == false)
            throw new ArgumentException($"File '{saveDataFullFilename}' does not exist");

        SaveDataFullFilename = saveDataFullFilename;
        this.delay = delay;

        watcher = new FileSystemWatcher(
            Path.GetDirectoryName(saveDataFullFilename)!,
            Path.GetFileName(saveDataFullFilename))
        {
            IncludeSubdirectories = false
        };

        // The game writes to a temporary file and renames it over the save data one, but it also
        // happens to write the file in place, so both have to be watched.
        watcher.Renamed += OnSaveDataChanged;
        watcher.Changed += OnSaveDataChanged;

        watcher.EnableRaisingEvents = true;
    }

    public void Dispose()
    {
        if (watcher != null)
        {
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
            watcher = null;
        }
    }

    private CancellationTokenSource? cancellationTokenSource;

    private async void OnSaveDataChanged(object sender, FileSystemEventArgs e)
    {
        if (cancellationTokenSource != null)
        {
            cancellationTokenSource.Cancel();
            cancellationTokenSource.Dispose();
        }

        cancellationTokenSource = new CancellationTokenSource();

        if (delay > 0)
        {
            try
            {
                await Task.Delay(delay, cancellationTokenSource.Token);
            }
            catch (TaskCanceledException)
            {
                return;
            }
        }

        var evt = new SaveDataChangedEventArgs(SaveDataFullFilename, cancellationTokenSource.Token);

        if (synchronizationContext != null)
            synchronizationContext.Send(_ => SaveDataFileChanged?.Invoke(this, evt), null);
        else
            SaveDataFileChanged?.Invoke(this, evt);
    }
}

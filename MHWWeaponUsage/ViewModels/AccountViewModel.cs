using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using MHWSaveUtils;

namespace MHWWeaponUsage.ViewModels;

public sealed class AccountViewModel : ViewModelBase, IDisposable
{
    public string UserId { get; }

    private readonly ObservableCollection<SaveDataSlotViewModel> saveDataItems = [];
    public ReadOnlyObservableCollection<SaveDataSlotViewModel> SaveDataItems { get; }

    public bool IsVisible
    {
        get;
        set => SetValue(ref field, value);
    } = true;

    public ICommand MiniModeToggleCommand => rootViewModel.MiniModeToggleCommand;

    private readonly RootViewModel rootViewModel;
    private readonly string saveDataFullFilename;

    private SaveDataFileMonitor? saveDataFileMonitor;

    public AccountViewModel(RootViewModel rootViewModel, SaveDataInfo saveDataInfo)
    {
        ArgumentNullException.ThrowIfNull(rootViewModel);

        if (saveDataInfo.SaveDataFullFilename is null)
            throw new ArgumentException($"Argument '{nameof(saveDataInfo)}' is invalid", nameof(saveDataInfo));

        this.rootViewModel = rootViewModel;

        UserId = saveDataInfo.UserId;
        saveDataFullFilename = saveDataInfo.SaveDataFullFilename;

        SaveDataItems = new ReadOnlyObservableCollection<SaveDataSlotViewModel>(saveDataItems);
    }

    public async Task InitializeAsync()
    {
        await LoadSaveDataAsync(CancellationToken.None);

        saveDataFileMonitor = new SaveDataFileMonitor(saveDataFullFilename, 0);
        saveDataFileMonitor.SaveDataFileChanged += OnSaveDataFileChanged;
    }

    private async void OnSaveDataFileChanged(object? sender, SaveDataChangedEventArgs e)
    {
        while (e.CancellationToken.IsCancellationRequested == false)
        {
            try
            {
                await LoadSaveDataAsync(e.CancellationToken);
                break;
            }
            catch (IOException)
            {
                // The game is probably still writing the file, retry in 500 ms.
                await Task.Delay(500);
            }
        }
    }

    private async Task LoadSaveDataAsync(CancellationToken cancellationToken)
    {
        byte[] buffer = await File.ReadAllBytesAsync(saveDataFullFilename, cancellationToken);

        var crypto = new Crypto();
        await crypto.DecryptAsync(buffer);

        if (cancellationToken.IsCancellationRequested)
            return;

        using var weaponUsageReader = new WeaponUsageReader(new MemoryStream(buffer));

        foreach (SaveDataSlotViewModel saveDataItem in saveDataItems)
            saveDataItem.Dispose();

        saveDataItems.Clear();

        foreach (WeaponUsageSaveSlotInfo saveSlotInfo in weaponUsageReader.Read())
        {
            saveSlotInfo.SetSaveDataInfo(new SaveDataInfo(UserId, saveDataFullFilename));
            saveDataItems.Add(new SaveDataSlotViewModel(rootViewModel, saveSlotInfo));
        }

        rootViewModel.ApplyMiniModeVisibility();
    }

    public void Dispose()
    {
        foreach (SaveDataSlotViewModel saveDataItem in saveDataItems)
            saveDataItem.Dispose();

        saveDataFileMonitor?.Dispose();
        saveDataFileMonitor = null;
    }
}

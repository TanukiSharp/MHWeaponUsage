using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using MHWildsSaveUtils;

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
    private readonly WildsSaveDataInfo saveDataInfo;

    private SaveDataFileMonitor? saveDataFileMonitor;

    public AccountViewModel(RootViewModel rootViewModel, WildsSaveDataInfo saveDataInfo)
    {
        ArgumentNullException.ThrowIfNull(rootViewModel);

        if (saveDataInfo.SaveDataFullFilename is null)
            throw new ArgumentException($"Argument '{nameof(saveDataInfo)}' is invalid", nameof(saveDataInfo));

        this.rootViewModel = rootViewModel;
        this.saveDataInfo = saveDataInfo;

        UserId = saveDataInfo.SteamAccountId.ToString();

        SaveDataItems = new ReadOnlyObservableCollection<SaveDataSlotViewModel>(saveDataItems);
    }

    public async Task InitializeAsync()
    {
        await LoadSaveDataAsync(CancellationToken.None);

        // The game writes the file in bursts, so the monitor debounces before firing.
        saveDataFileMonitor = new SaveDataFileMonitor(saveDataInfo.SaveDataFullFilename);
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
        byte[] encryptedContent = await File.ReadAllBytesAsync(saveDataInfo.SaveDataFullFilename, cancellationToken);

        // Decrypting, decompressing and scanning a 16 MB payload is far too slow for the UI thread.
        System.Collections.Generic.IReadOnlyList<WeaponUsageSaveSlot> saveSlots = await Task.Run(
            () =>
            {
                byte[] saveData = WildsSaveFile.Decrypt(encryptedContent, saveDataInfo.SteamId64);
                return WildsWeaponUsageReader.ReadUsedSaveSlots(saveData);
            },
            cancellationToken);

        if (cancellationToken.IsCancellationRequested)
            return;

        foreach (SaveDataSlotViewModel saveDataItem in saveDataItems)
            saveDataItem.Dispose();

        saveDataItems.Clear();

        foreach (WeaponUsageSaveSlot saveSlot in saveSlots)
        {
            saveSlot.SaveDataInfo = saveDataInfo;
            saveDataItems.Add(new SaveDataSlotViewModel(rootViewModel, saveSlot));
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

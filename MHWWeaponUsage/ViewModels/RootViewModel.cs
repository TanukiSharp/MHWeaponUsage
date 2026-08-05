using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using MHWildsSaveUtils;
using MHWWeaponUsage.ScalableVectorGraphics;

namespace MHWWeaponUsage.ViewModels;

public class RootViewModel : ViewModelBase, IZoomFactorController
{
    private readonly ObservableCollection<AccountViewModel> accounts = [];
    public ReadOnlyObservableCollection<AccountViewModel> Accounts { get; }

    public event EventHandler? MiniModeChanged;
    public event EventHandler? SortingChanged;
    public event EventHandler? ViewTypeChanged;

    public bool IsMiniMode
    {
        get;
        set
        {
            if (SetValue(ref field, value))
                MiniModeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ICommand CloseCommand { get; }
    public ICommand MiniModeToggleCommand { get; }

    public int MainSortingIndex
    {
        get => (int)MainSorting;
        set => MainSorting = (Sorting)value;
    }

    /// <summary>
    /// Sorting of the main weapon row. The secondary weapon row sorts separately, so that both
    /// rows can be read on their own terms.
    /// </summary>
    public Sorting MainSorting
    {
        get;
        set
        {
            if (SetValue(ref field, value))
                SortingChanged?.Invoke(this, EventArgs.Empty);
        }
    } = Sorting.UsageAscending;

    public int SubSortingIndex
    {
        get => (int)SubSorting;
        set => SubSorting = (SubSorting)value;
    }

    /// <summary>
    /// Sorting of the secondary weapon row, which by default mirrors the main one so that both
    /// rows line up weapon by weapon.
    /// </summary>
    public SubSorting SubSorting
    {
        get;
        set
        {
            if (SetValue(ref field, value))
                SortingChanged?.Invoke(this, EventArgs.Empty);
        }
    } = SubSorting.FollowMain;

    public int ViewTypeIndex
    {
        get => (int)ViewType;
        set => ViewType = (ViewType)value;
    }

    public ViewType ViewType
    {
        get;
        set
        {
            if (SetValue(ref field, value))
                ViewTypeChanged?.Invoke(this, EventArgs.Empty);
        }
    } = ViewType.AllQuests;

    /// <summary>
    /// Zoom factor of the weapon rows. It is shared by every row of every slot, otherwise the two
    /// rows of a same view would drift apart as the mouse wheel only ever reaches one of them.
    /// </summary>
    /// <remarks>
    /// Zooming is a mini mode affordance: it is the only mode whose layout scales with it, so the
    /// setter ignores anything coming in while the regular mode is up.
    /// </remarks>
    public double ZoomFactor
    {
        get;
        set
        {
            if (IsMiniMode == false)
                return;

            if (SetValue(ref field, value))
            {
                PersistedZoomFactor = field;

                // Right away, so the layout transforms follow the mouse wheel and the mini mode
                // window resizes as the user scrolls.
                ZoomFactorChanged?.Invoke(this, EventArgs.Empty);

                // Re-rasterizing the icons is expensive, so it waits for the scrolling to settle.
                refreshRendersThrottler.Reset();
            }
        }
    } = PersistedZoomFactor;

    /// <summary>
    /// Raised as soon as the zoom changes, to let the rows scale immediately.
    /// </summary>
    public event EventHandler? ZoomFactorChanged;

    /// <summary>
    /// Raised once the zoom settled, to let the rows re-render at the new resolution.
    /// </summary>
    public event EventHandler? RenderRefreshRequested;

    private static double PersistedZoomFactor = 1.0;

    private readonly Throttler refreshRendersThrottler;

    static RootViewModel()
    {
        RasterizedImageContainer.Initialize(() => PersistedZoomFactor);
    }

    private void ForceRender()
    {
        // The icons are rasterized at the zoom factor, so the cache has to go before re-rendering.
        RasterizedImageContainer.ClearCache();

        RenderRefreshRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Labels of the view selector, in the order of the <see cref="ViewType"/> values.
    /// </summary>
    public static IReadOnlyList<string> ViewTypeNames { get; } =
        [.. ViewTypeExtensions.All.Select(x => x.ToDisplayName())];

    public SaveSlotSelectorViewModel SelectorViewModel { get; } = new SaveSlotSelectorViewModel();

    private readonly Func<Task<WeaponUsageSaveSlot?>> onBeginMiniMode;

    private WeaponUsageSaveSlot? miniModeSelection;

    public RootViewModel(Func<Task<WeaponUsageSaveSlot?>> onBeginMiniMode)
    {
        ArgumentNullException.ThrowIfNull(onBeginMiniMode);

        this.onBeginMiniMode = onBeginMiniMode;

        refreshRendersThrottler = new Throttler(ForceRender, 500);

        Accounts = new ReadOnlyObservableCollection<AccountViewModel>(accounts);

        MiniModeToggleCommand = new AnonymousCommand(OnMiniMode);
        CloseCommand = new AnonymousCommand(() => Application.Current.Shutdown());
    }

    private async void OnMiniMode()
    {
        var command = (AnonymousCommand)MiniModeToggleCommand;

        command.IsEnabled = false;

        try
        {
            if (IsMiniMode == false)
                await TurnMiniModeOn();
            else
                TurnMiniModeOff();
        }
        finally
        {
            command.IsEnabled = true;
        }
    }

    private async Task TurnMiniModeOn()
    {
        miniModeSelection = await onBeginMiniMode();

        if (miniModeSelection is null)
            return;

        ApplyMiniModeVisibility();

        IsMiniMode = true;
    }

    private void TurnMiniModeOff()
    {
        miniModeSelection = null;

        foreach (AccountViewModel account in Accounts)
        {
            foreach (SaveDataSlotViewModel saveDataItem in account.SaveDataItems)
                saveDataItem.IsVisible = true;

            account.IsVisible = true;
        }

        IsMiniMode = false;
    }

    public void ApplyMiniModeVisibility()
    {
        if (miniModeSelection is null)
            return;

        foreach (AccountViewModel account in Accounts)
        {
            if (account.UserId != miniModeSelection.SaveDataInfo.SteamAccountId.ToString())
            {
                account.IsVisible = false;
                continue;
            }

            account.IsVisible = true;

            foreach (SaveDataSlotViewModel saveDataItem in account.SaveDataItems)
                saveDataItem.IsVisible = saveDataItem.SlotNumber == miniModeSelection.SlotNumber;
        }
    }

    public async Task Reload()
    {
        foreach (AccountViewModel account in accounts)
            account.Dispose();

        accounts.Clear();

        var taskList = new List<Task>();

        foreach (WildsSaveDataInfo saveDataInfo in WildsSaveLocator.EnumerateSaveDataInfo())
        {
            var accountViewModel = new AccountViewModel(this, saveDataInfo);
            accounts.Add(accountViewModel);
            taskList.Add(accountViewModel.InitializeAsync());
        }

        await Task.WhenAll(taskList);

        SelectorViewModel.Clear();

        foreach (AccountViewModel account in accounts)
            SelectorViewModel.AddSaveData(account.UserId, account.SaveDataItems.Select(x => x.SaveSlotInfo));

        if (IsMiniMode)
            ApplyMiniModeVisibility();
    }
}

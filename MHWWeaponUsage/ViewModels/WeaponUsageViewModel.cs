using System;
using System.Collections.Generic;
using System.Linq;
using MHWildsSaveUtils;
using MHWWeaponUsage.ScalableVectorGraphics;

namespace MHWWeaponUsage.ViewModels;

public sealed class WeaponUsageValueViewModel
{
    private const double ScaleMin = 1.5;
    private const double ScaleMax = 0.75;

    public WeaponType WeaponType { get; }
    public int Count { get; }
    public double Ratio { get; }
    public double Scale { get; }

    public WeaponUsageValueViewModel(WeaponType weaponType, int count, double ratio)
    {
        WeaponType = weaponType;
        Count = count;
        Ratio = ratio;

        Scale = ScaleMin + ratio * (ScaleMax - ScaleMin);
    }
}

public interface IZoomFactorController
{
    double ZoomFactor { get; set; }
}

/// <summary>
/// One row of weapon counters, either the main weapon one or the secondary weapon one. Each row
/// sorts itself independently, which is why the sorting it listens to is passed in.
/// </summary>
public sealed class WeaponUsageRowViewModel : ViewModelBase, IDisposable, IZoomFactorController
{
    public IList<WeaponUsageValueViewModel>? Values
    {
        get;
        private set => SetValue(ref field, value);
    }

    /// <summary>
    /// Zoom of the row, which is really the application wide one: rows have to stay in step, as
    /// the mouse wheel only ever reaches the row it is over.
    /// </summary>
    public double ZoomFactor
    {
        get => rootViewModel.ZoomFactor;
        set => rootViewModel.ZoomFactor = value;
    }

    /// <summary>
    /// The weapons in their current display order, which the secondary row uses to mirror the
    /// main one.
    /// </summary>
    public IReadOnlyList<WeaponType> WeaponOrder => [.. (Values ?? []).Select(x => x.WeaponType)];

    private readonly RootViewModel rootViewModel;
    private readonly IReadOnlyList<WeaponUsageValueViewModel> viewModels;

    public WeaponUsageRowViewModel(RootViewModel rootViewModel, IReadOnlyList<int> counts)
    {
        ArgumentNullException.ThrowIfNull(rootViewModel);
        ArgumentNullException.ThrowIfNull(counts);

        this.rootViewModel = rootViewModel;

        int min = counts.Min();
        int max = counts.Max();

        double length = max - min;

        viewModels =
        [
            .. WeaponTypeExtensions.DisplayOrder.Select(weaponType =>
            {
                int count = counts[(int)weaponType];
                return new WeaponUsageValueViewModel(weaponType, count, length > 0 ? (count - min) / length : 1.0);
            })
        ];

        rootViewModel.ZoomFactorChanged += OnZoomFactorChanged;
        rootViewModel.RenderRefreshRequested += OnRenderRefreshRequested;
    }

    private void OnZoomFactorChanged(object? sender, EventArgs e) => NotifyPropertyChanged(nameof(ZoomFactor));

    private void OnRenderRefreshRequested(object? sender, EventArgs e) => ForceRender();

    /// <summary>
    /// Orders the row by one of the plain sortings.
    /// </summary>
    public void ApplySorting(Sorting sorting) => Values = sorting switch
    {
        // The view models are built in the order the game displays the weapons, which is what
        // 'Tree' means here, so their natural order is already the right one.
        Sorting.Tree => [.. viewModels],
        Sorting.UsageAscending => [.. viewModels.OrderBy(x => x.Count)],
        Sorting.UsageDescending => [.. viewModels.OrderByDescending(x => x.Count)],
        _ => throw new InvalidOperationException($"Unknown sorting type '{sorting}'")
    };

    /// <summary>
    /// Orders the row to match the given weapon order, so that it lines up with another row.
    /// </summary>
    public void ApplySorting(IReadOnlyList<WeaponType> weaponOrder)
    {
        ArgumentNullException.ThrowIfNull(weaponOrder);

        Values = [.. weaponOrder.Select(weaponType => viewModels.First(x => x.WeaponType == weaponType))];
    }

    private void ForceRender()
    {
        // Classic MVVM hack to force re-render of the view from view model.
        IList<WeaponUsageValueViewModel>? originalValues = Values;
        Values = null;
        Values = originalValues;
    }

    public void Dispose()
    {
        rootViewModel.ZoomFactorChanged -= OnZoomFactorChanged;
        rootViewModel.RenderRefreshRequested -= OnRenderRefreshRequested;
    }
}

/// <summary>
/// Weapon usage of one quest category view: a main weapon row and a secondary weapon row.
/// </summary>
public sealed class WeaponUsageViewModel : ViewModelBase, IDisposable
{
    public ViewType ViewType { get; }
    public string Title { get; }

    public WeaponUsageRowViewModel Main { get; }
    public WeaponUsageRowViewModel Sub { get; }

    public bool IsVisible
    {
        get;
        private set => SetValue(ref field, value);
    }

    private readonly RootViewModel rootViewModel;

    public WeaponUsageViewModel(RootViewModel rootViewModel, ViewType viewType, IReadOnlyList<int> main, IReadOnlyList<int> sub)
    {
        ArgumentNullException.ThrowIfNull(rootViewModel);

        this.rootViewModel = rootViewModel;

        ViewType = viewType;
        Title = viewType.ToDisplayName();

        Main = new WeaponUsageRowViewModel(rootViewModel, main);
        Sub = new WeaponUsageRowViewModel(rootViewModel, sub);

        ApplySorting();

        IsVisible = viewType == rootViewModel.ViewType;

        rootViewModel.ViewTypeChanged += OnViewTypeChanged;
        rootViewModel.SortingChanged += OnSortingChanged;
    }

    private void OnViewTypeChanged(object? sender, EventArgs e) => IsVisible = ViewType == rootViewModel.ViewType;

    private void OnSortingChanged(object? sender, EventArgs e) => ApplySorting();

    /// <summary>
    /// Sorts both rows. The main one goes first, as the secondary one may have to mirror it.
    /// </summary>
    private void ApplySorting()
    {
        Main.ApplySorting(rootViewModel.MainSorting);

        if (rootViewModel.SubSorting.ToSorting() is Sorting subSorting)
            Sub.ApplySorting(subSorting);
        else
            Sub.ApplySorting(Main.WeaponOrder);
    }

    public void Dispose()
    {
        rootViewModel.ViewTypeChanged -= OnViewTypeChanged;
        rootViewModel.SortingChanged -= OnSortingChanged;

        Main.Dispose();
        Sub.Dispose();
    }
}

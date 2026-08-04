using System;
using System.Collections.Generic;
using System.Linq;
using MHWSaveUtils;
using MHWWeaponUsage.ScalableVectorGraphics;

namespace MHWWeaponUsage.ViewModels;

public enum WeaponType
{
    GreatSword,
    LongSword,
    SwordAndShield,
    DualBlades,
    Hammer,
    HuntingHorn,
    Lance,
    Gunlance,
    SwitchAxe,
    ChargeBlade,
    InsectGlaive,
    LightBowgun,
    HeavyBowgun,
    Bow
}

public sealed class WeaponUsageValueViewModel
{
    private const double ScaleMin = 1.5;
    private const double ScaleMax = 0.75;

    public WeaponType WeaponType { get; }
    public ushort Count { get; }
    public double Ratio { get; }
    public double Scale { get; }

    public WeaponUsageValueViewModel(WeaponType weaponType, ushort count, double ratio)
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

public sealed class WeaponUsageViewModel : ViewModelBase, IDisposable, IZoomFactorController
{
    private static readonly WeaponType[] weaponTypes = Enum.GetValues<WeaponType>();

    public static double PersistedZoomFactor { get; private set; } = 1.0;

    public bool IsVisible
    {
        get;
        private set => SetValue(ref field, value);
    }

    public IList<WeaponUsageValueViewModel>? Values
    {
        get;
        private set => SetValue(ref field, value);
    }

    public double ZoomFactor
    {
        get;
        set
        {
            if (SetValue(ref field, value))
            {
                PersistedZoomFactor = field;
                refreshRendersThrottler.Reset();
            }
        }
    } = PersistedZoomFactor;

    private readonly Throttler refreshRendersThrottler;
    private readonly RootViewModel rootViewModel;
    private readonly IReadOnlyList<WeaponUsageValueViewModel> viewModels;
    private readonly ViewType viewType;

    static WeaponUsageViewModel()
    {
        RasterizedImageContainer.Initialize(() => PersistedZoomFactor);
    }

    public WeaponUsageViewModel(RootViewModel rootViewModel, ViewType viewType, WeaponUsage weaponUsage)
    {
        ArgumentNullException.ThrowIfNull(rootViewModel);

        this.rootViewModel = rootViewModel;
        this.viewType = viewType;

        refreshRendersThrottler = new Throttler(ForceRender, 500);

        ushort[] arrayValues =
        [
            weaponUsage.GreatSword,
            weaponUsage.LongSword,
            weaponUsage.SwordAndShield,
            weaponUsage.DualBlades,
            weaponUsage.Hammer,
            weaponUsage.HuntingHorn,
            weaponUsage.Lance,
            weaponUsage.Gunlance,
            weaponUsage.SwitchAxe,
            weaponUsage.ChargeBlade,
            weaponUsage.InsectGlaive,
            weaponUsage.LightBowgun,
            weaponUsage.HeavyBowgun,
            weaponUsage.Bow
        ];

        ushort min = arrayValues.Min();
        ushort max = arrayValues.Max();

        double length = max - min;

        viewModels = [.. arrayValues.Select((wu, i) => new WeaponUsageValueViewModel(weaponTypes[i], wu, length > 0 ? (wu - min) / length : 1.0))];

        Values = [.. ApplySorting()];
        IsVisible = viewType == rootViewModel.ViewType;

        rootViewModel.SortingChanged += OnSortingChanged;
        rootViewModel.ViewTypeChanged += OnViewTypeChanged;
    }

    private void OnSortingChanged(object? sender, EventArgs e) => Values = [.. ApplySorting()];

    private void OnViewTypeChanged(object? sender, EventArgs e) => IsVisible = viewType == rootViewModel.ViewType;

    private IEnumerable<WeaponUsageValueViewModel> ApplySorting() => rootViewModel.Sorting switch
    {
        Sorting.Tree => viewModels.OrderBy(x => x.WeaponType),
        Sorting.UsageAscending => viewModels.OrderBy(x => x.Count),
        Sorting.UsageDescending => viewModels.OrderByDescending(x => x.Count),
        _ => throw new InvalidOperationException($"Unknown sorting type '{rootViewModel.Sorting}'")
    };

    public void ForceRender()
    {
        RasterizedImageContainer.ClearCache();

        // Classic MVVM hack to force re-render of the view from view model.
        IList<WeaponUsageValueViewModel>? originalValues = Values;
        Values = null;
        Values = originalValues;
    }

    public void Dispose()
    {
        rootViewModel.SortingChanged -= OnSortingChanged;
        rootViewModel.ViewTypeChanged -= OnViewTypeChanged;

        refreshRendersThrottler.Dispose();
    }
}

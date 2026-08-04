using System;
using System.Windows;
using System.Windows.Input;
using MHWWeaponUsage.ViewModels;

namespace MHWWeaponUsage.Behaviors;

public static class MouseWheelToZoomFactorBehavior
{
    private const double ZoomStep = 0.1;
    private const double ZoomMin = 0.5;
    private const double ZoomMax = 5.0;

    public static readonly DependencyProperty IsAttachedProperty = DependencyProperty.RegisterAttached(
        "IsAttached",
        typeof(bool),
        typeof(MouseWheelToZoomFactorBehavior),
        new PropertyMetadata(OnIsAttachedPropertyChanged)
    );

    public static bool GetIsAttached(DependencyObject target) => (bool)target.GetValue(IsAttachedProperty);

    public static void SetIsAttached(DependencyObject target, bool value) => target.SetValue(IsAttachedProperty, value);

    private static void OnIsAttachedPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        if (sender is not FrameworkElement element)
            return;

        if (e.NewValue is true)
            element.MouseWheel += ControlMouseWheel;
        else
            element.MouseWheel -= ControlMouseWheel;
    }

    private static void ControlMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: IZoomFactorController zoomFactorController })
            return;

        double newZoomFactor = Math.Round(zoomFactorController.ZoomFactor + ZoomStep * Math.Sign(e.Delta), 1);

        zoomFactorController.ZoomFactor = Math.Clamp(newZoomFactor, ZoomMin, ZoomMax);
    }
}

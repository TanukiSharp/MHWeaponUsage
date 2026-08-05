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
        if (sender is not FrameworkElement { DataContext: IZoomFactorController zoomFactorController } element)
            return;

        double previousZoomFactor = zoomFactorController.ZoomFactor;
        double newZoomFactor = Math.Clamp(
            Math.Round(previousZoomFactor + ZoomStep * Math.Sign(e.Delta), 1),
            ZoomMin,
            ZoomMax);

        if (newZoomFactor == previousZoomFactor)
            return;

        Window? window = Window.GetWindow(element);

        // Where the cursor sits inside the window, in device independent pixels, before the
        // content scales. Going through the window keeps this correct on scaled desktops, as both
        // this and Left/Top are expressed in the same units.
        Point cursor = window is null
            ? default
            : window.PointFromScreen(element.PointToScreen(e.GetPosition(element)));

        zoomFactorController.ZoomFactor = newZoomFactor;

        // Read back rather than trust the assignment: the controller is free to refuse or clamp
        // the value, and the window must not slide when the zoom did not actually move.
        double appliedZoomFactor = zoomFactorController.ZoomFactor;

        if (window is null || appliedZoomFactor == previousZoomFactor)
            return;

        // The window resizes from its top left corner, so whatever was under the cursor drifts
        // away from it. Moving the window by that same drift pins it back under the cursor, the
        // way zooming a map does. Only horizontally though: the window is a thin bar that the
        // user places at a chosen height, and having it creep up and down on every wheel notch
        // is more of a nuisance than the vertical anchoring is worth.
        double ratio = appliedZoomFactor / previousZoomFactor;

        window.Left += cursor.X * (1 - ratio);
    }
}

using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace MHWWeaponUsage.ValueConverters;

public sealed class RatioToBrushValueConverter : IValueConverter
{
    private static readonly Color[] colors =
    [
        Colors.Red,
        Colors.Gold,
        Colors.LimeGreen
    ];

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not double ratio)
            return Brushes.Black;

        var brush = new SolidColorBrush(ColorUtils.Interpolate(ratio, colors));
        if (brush.CanFreeze)
            brush.Freeze();

        return brush;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

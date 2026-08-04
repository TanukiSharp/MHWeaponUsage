using System;
using System.Globalization;
using System.Windows.Data;
using MHWWeaponUsage.ScalableVectorGraphics;

namespace MHWWeaponUsage.ValueConverters;

public sealed class WeaponEnumToImageSourceValueConverter() : EnumToImageSourceValueConverter("Icons/Weapons");

public abstract class EnumToImageSourceValueConverter(string relativeDirectory) : IValueConverter
{
    public virtual object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null)
            return null;

        if (parameter is string strParam && int.TryParse(strParam, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rasterSize))
            return RasterizedImageContainer.GetRasterizedImage(rasterSize, $"{relativeDirectory}/{value}.svg");

        return null;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

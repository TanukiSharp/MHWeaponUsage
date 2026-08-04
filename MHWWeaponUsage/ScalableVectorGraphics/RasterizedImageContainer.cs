using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Resources;

namespace MHWWeaponUsage.ScalableVectorGraphics;

public static class RasterizedImageContainer
{
    private static readonly Dictionary<string, ImageSource?> renders = [];

    private static Func<double>? zoomFactor;

    public static void Initialize(Func<double> zoomFactor)
    {
        ArgumentNullException.ThrowIfNull(zoomFactor);

        RasterizedImageContainer.zoomFactor = zoomFactor;
    }

    public static ImageSource? GetRasterizedImage(int size, string imageResourceLocation)
    {
        size = (int)(size * 2.0 * (zoomFactor?.Invoke() ?? 1.0));

        string key = $"{size}|{imageResourceLocation}";

        if (renders.TryGetValue(key, out ImageSource? result))
            return result;

        try
        {
            StreamResourceInfo? streamResourceInfo = Application.GetResourceStream(new Uri($"pack://application:,,,/{imageResourceLocation}"));

            if (streamResourceInfo is not null)
            {
                using Stream stream = streamResourceInfo.Stream;

                VectorGraphicsInfo? vectorGraphicsInfo = Loader.LoadFromStream(stream);

                if (vectorGraphicsInfo is not null)
                    result = Rasterizer.Render(size, size, vectorGraphicsInfo);
            }
        }
        catch
        {
            result = null;
        }

        renders[key] = result;

        return result;
    }

    public static void ClearCache() => renders.Clear();
}

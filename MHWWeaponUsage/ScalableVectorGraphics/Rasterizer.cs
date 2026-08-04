using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace MHWWeaponUsage.ScalableVectorGraphics;

public static class Rasterizer
{
    public static ImageSource Render(int width, int height, VectorGraphicsInfo vectorGraphicsInfo)
    {
        ArgumentNullException.ThrowIfNull(vectorGraphicsInfo);

        DpiScale dpiInfo = VisualTreeHelper.GetDpi(Application.Current.MainWindow);

        var bitmap = new RenderTargetBitmap(
            width,
            height,
            dpiInfo.PixelsPerInchX / dpiInfo.DpiScaleX,
            dpiInfo.PixelsPerInchY / dpiInfo.DpiScaleY,
            PixelFormats.Pbgra32
        );

        var canvas = new Canvas
        {
            Width = vectorGraphicsInfo.Viewbox.Width,
            Height = vectorGraphicsInfo.Viewbox.Height,
            SnapsToDevicePixels = false,
            UseLayoutRounding = true
        };

        foreach (Path path in vectorGraphicsInfo.Paths)
            canvas.Children.Add(path);

        var viewbox = new Viewbox
        {
            Stretch = Stretch.Fill,
            Width = width,
            Height = height,
            SnapsToDevicePixels = false,
            UseLayoutRounding = true,
            Child = canvas
        };

        var size = new Size(width, height);

        viewbox.Measure(size);
        viewbox.Arrange(new Rect(size));

        bitmap.Render(viewbox);
        bitmap.Freeze();

        return bitmap;
    }
}

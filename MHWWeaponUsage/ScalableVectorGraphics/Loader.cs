using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Xml.Linq;
using Stream = System.IO.Stream;

namespace MHWWeaponUsage.ScalableVectorGraphics;

public sealed class VectorGraphicsInfo(IList<Path> paths, Rect viewbox)
{
    public IList<Path> Paths { get; } = paths;
    public Rect Viewbox { get; } = viewbox;
}

public static class Loader
{
    private const string SvgNamespace = "http://www.w3.org/2000/svg";

    private static readonly XName GroupName = XName.Get("g", SvgNamespace);
    private static readonly XName PathName = XName.Get("path", SvgNamespace);

    public static VectorGraphicsInfo? LoadFromFile(string svgFullFilename)
    {
        ArgumentNullException.ThrowIfNull(svgFullFilename);

        return LoadFromXml(XDocument.Load(svgFullFilename));
    }

    public static VectorGraphicsInfo? LoadFromStream(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        return LoadFromXml(XDocument.Load(stream));
    }

    public static VectorGraphicsInfo? LoadFromXml(XDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        XElement? root = document.Root;

        XAttribute? viewboxAttribute = root?.Attribute("viewBox");
        if (viewboxAttribute is null)
            return null;

        Rect viewbox = Rect.Parse(viewboxAttribute.Value);

        var paths = new List<Path>();

        foreach (XElement group in root!.Elements(GroupName))
        {
            var geometry = new PathGeometry();

            foreach (XElement path in group.Elements(PathName))
            {
                XAttribute? dAttribute = path.Attribute("d");
                if (dAttribute is null)
                    continue;

                geometry.AddGeometry(Geometry.Parse(dAttribute.Value));
            }

            paths.Add(new Path
            {
                Fill = CreateFillBrush(group.Attribute("fill")),
                Data = geometry
            });
        }

        return new VectorGraphicsInfo(paths, viewbox);
    }

    private static Brush CreateFillBrush(XAttribute? fillAttribute)
    {
        if (fillAttribute is null)
            return Brushes.Black;

        var color = (Color)ColorConverter.ConvertFromString(fillAttribute.Value)!;

        var brush = new SolidColorBrush(color);
        if (brush.CanFreeze)
            brush.Freeze();

        return brush;
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LabelMaker;
public static class PreviewDisplay
{
    public static void Apply(Image image,bool actualSize)
    {
        var dpi=VisualTreeHelper.GetDpi(image);
        // WPF sizes are logical units. Compensate for Windows display scaling
        // so one exported pixel occupies one physical screen pixel.
        image.Width=actualSize?256/dpi.DpiScaleX:double.NaN;
        image.Height=actualSize?256/dpi.DpiScaleY:double.NaN;
        image.HorizontalAlignment=actualSize?HorizontalAlignment.Center:HorizontalAlignment.Stretch;
        image.VerticalAlignment=actualSize?VerticalAlignment.Center:VerticalAlignment.Stretch;
        image.Stretch=actualSize?Stretch.Fill:Stretch.Uniform;
        image.UseLayoutRounding=true;image.SnapsToDevicePixels=true;
        RenderOptions.SetBitmapScalingMode(image,actualSize?BitmapScalingMode.NearestNeighbor:BitmapScalingMode.HighQuality);
    }
    public const string ActualCaption="256 × 256 export preview · Displayed at actual pixel size";
    public const string LiveCaption="Enlarged preview · Transparent PNG output at 256 × 256";
}

// SPDX-License-Identifier: GPL-2.0-only
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace NekoDrop;

// A single travelling highlight in the navigation layer. Its contrast comes
// from a neutral core, a narrow reflected lip and one translucent base.
public sealed class GlassLens : FrameworkElement
{
    internal static bool SystemTransparency { get; set; } = Native.TransparencyEnabled();
    public static bool Opaque => !SystemTransparency || SystemParameters.HighContrast || Application.Current is App { Settings.SolidControls: true };

    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth < 2 || ActualHeight < 2) return;
        var area = new Rect(.5, .5, ActualWidth - 1, ActualHeight - 1);
        var dark = Theme.Dark;
        var edge = (Brush)FindResource("Border");
        if (Opaque)
        {
            dc.DrawRoundedRectangle((Brush)FindResource("Lens"), new Pen((Brush)FindResource("BorderStrong"),1), area,7,7);
            return;
        }
        var color = ((SolidColorBrush)FindResource("Lens")).Color;
        var core = new LinearGradientBrush(color, Color.FromArgb(185,color.R,color.G,color.B), 88);
        var lip = new LinearGradientBrush(Color.FromArgb(dark?(byte)41:(byte)245,255,255,255), Colors.Transparent, 91);
        lip.GradientStops.Add(new(Color.FromArgb(0,255,255,255), .24));
        dc.DrawRoundedRectangle(core, new Pen(edge,1),area,7,7);
        area.Inflate(-1,-1);
        dc.DrawRoundedRectangle(null,new Pen(lip,1),area,6,6);
    }
}

// Move one continuous selection between controls. Interruptions begin at the
// current presentation value and the completed animation releases its clock.
internal static class GlassMotion
{
    public static void Select(FrameworkElement lens, FrameworkElement item, UIElement rail)
    {
        if (!item.IsLoaded || item.ActualHeight == 0) return;
        var y = item.TranslatePoint(new Point(), rail).Y;
        var move = (TranslateTransform)lens.RenderTransform;
        double from = move.Y;
        move.BeginAnimation(TranslateTransform.YProperty, null);
        move.Y = y;
        if (lens.Height > 0 && !Motion.Reduced && Math.Abs(from - y) > 1)
            move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(from, y, TimeSpan.FromMilliseconds(210))
                { EasingFunction = new FluentEase(), FillBehavior = FillBehavior.Stop });
        lens.Height = item.ActualHeight;
    }
}

public sealed class GlassTextExtension(string zh, string en) : System.Windows.Markup.MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) => L.Code == "zh" ? zh : en;
}

// Draw at the target DPI. The same silhouettes are used on the radar and in
// both device pickers. The shell stays distinct from the protocol status ring.
public sealed class DevicePortrait : FrameworkElement
{
    public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
        nameof(Glyph), typeof(string), typeof(DevicePortrait), new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.AffectsRender));
    public string Glyph { get => (string)GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        var laptop = Glyph == "\uE7F8";
        var tablet = Glyph == "\uE70A";
        var k = Math.Min(RenderSize.Width, RenderSize.Height) / 48;
        if (k <= 0) return;
        dc.PushTransform(new ScaleTransform(k,k));
        var bounds = laptop ? new Rect(5,9,38,27) : tablet ? new Rect(3,9,42,31) : new Rect(13,3,22,42);
        var radius = laptop ? 2.8 : tablet ? 4 : 5.5;
        var metal = new LinearGradientBrush(Color.FromRgb(194,196,203),Color.FromRgb(97,100,108),62);
        dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(30,31,34)),new Pen(metal,1.1),bounds,radius,radius);
        bounds.Inflate(-1.9,-1.9);
        var screen = new LinearGradientBrush
        {
            StartPoint = new Point(0,0), EndPoint = new Point(.65,1)
        };
        var hues = laptop ? new[]{"#C0E1E7","#6395AB","#315273"} :
            tablet ? new[]{"#FFDEC1","#E69584","#854266"} : new[]{"#D5D2FB","#908AE1","#524884"};
        for (int i=0;i<3;i++)
            screen.GradientStops.Add(new((Color)ColorConverter.ConvertFromString(hues[i]),i*.5));
        var screenShape = new RectangleGeometry(bounds,radius-1.9,radius-1.9);
        dc.PushClip(screenShape);
        dc.DrawRectangle(screen,null,bounds);
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(80,255,255,255)),null,
            new Point(bounds.Left,bounds.Bottom+2), bounds.Width*.91,bounds.Height*.72);
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(110,30,34,61)),null,
            new Point(bounds.Right+3,bounds.Bottom+2), bounds.Width*1.07,bounds.Height*.51);
        dc.Pop();
        if (laptop)
        {
            dc.DrawRoundedRectangle(metal,null,new Rect(1,36,46,2.7),1.3,1.3);
            dc.DrawRectangle(Brushes.DimGray,null,new Rect(20,36,8,1));
        }
        else if (!tablet)
            dc.DrawRoundedRectangle(Brushes.Black,null,new Rect(20,6,8,2.3),1.15,1.15);
        dc.Pop();
    }
}

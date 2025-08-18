using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using RadialLauncher.Models;
using RadialLauncher.Services;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace RadialLauncher.Views.RadialOverlay;


public partial class RadialOverlay : Window
{
    private Canvas _root => this.FindControl<Canvas>("Root")!;
    private const double _margin = 24;

    private double _outerRadius;
    private double _innerRadius;

    private List<AppLink> _items = SettingsService.config!.Apps;

    public RadialOverlay()
    {
        InitializeComponent();

        Background = Brushes.Transparent;
        SystemDecorations = SystemDecorations.None;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        ShowInTaskbar = false;
        Topmost = true;         

        Deactivated += (_, __) => Hide();
        Opened += (_, __) => BuildRadial();
        SizeChanged += (_, __) => BuildRadial();
    }

    public void Toggle(Window owner)
    {
        if (IsVisible) { Hide(); return; }
        Owner ??= owner;
        Width = Height = 720;
        Show();
        Activate();
    }

    private void BuildRadial()
    {
        if (_root == null || Width <= 0 || Height <= 0) return;
        _root.Children.Clear();

        var cx = Width / 2.0;
        var cy = Height / 2.0;

        int n = Math.Max(1, _items.Count);

        // ===== SKALOWANIE =====
        var maxRadius = Math.Max(0, Math.Min(Width, Height) / 2.0 - _margin);

        // Grubość pierścienia: dla 1 elementu nieco grubszy
        double tMin = 0.25, tMax = 0.45;
        double t = (n == 1)
            ? 0.52
            : Lerp(tMax, tMin, Normalize(n, 3, 12));

        double ringThickness = maxRadius * t;
        _outerRadius = maxRadius;
        _innerRadius = Math.Max(10, _outerRadius - ringThickness);

        // Font
        double baseFont = Math.Clamp(ringThickness * 0.24, 12, 28);
        double font = (n == 1)
            ? Math.Min(32, baseFont * 1.1)
            : baseFont * (1.0 - Normalize(n, 6, 16) * 0.25);

        // Kąty
        double step = 2 * Math.PI / n;
        double overlap = (n == 1) ? 0.0 : Math.Min(0.012, step * 0.06);
        const double eps360 = 1e-4; // by uniknąć szwu przy 360°

        // ===== WYCINKI =====
        for (int i = 0; i < n; i++)
        {
            double start, end;

            if (n < 2)
            {
                start = -Math.PI / 2;
                end = start + 2 * Math.PI - eps360; // „pełny” pierścień bez szwu
            }
            else
            {
                start = -Math.PI / 2 + i * step - overlap;
                end = -Math.PI / 2 + (i + 1) * step + overlap;
            }

            var slice = new Avalonia.Controls.Shapes.Path
            {
                Data = CreateDonutSliceGeometry(cx, cy, _innerRadius, _outerRadius, start, end),
                Fill = new SolidColorBrush(Color.FromArgb(190, 60, 60, 70)),
                StrokeThickness = 0,
                Cursor = new Cursor(StandardCursorType.Hand),
                Tag = _items[i]
            };

            slice.PointerEntered += (_, __) =>
                slice.Fill = new SolidColorBrush(Color.FromArgb(220, 90, 90, 110));
            slice.PointerExited += (_, __) =>
                slice.Fill = new SolidColorBrush(Color.FromArgb(190, 60, 60, 70));
            slice.PointerPressed += (_, e) =>
            {
                if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                {
                    var item = (AppLink)slice.Tag!;
                    Launch(item);
                    Hide();
                }
            };

            _root.Children.Add(slice);

            // Etykieta
            double mid = (n == 1) ? (-Math.PI / 2) : (start + end) / 2.0; // godz. 12 przy 1 elemencie
            var labelR = (_innerRadius + _outerRadius) / 2.0;
            var lx = cx + labelR * Math.Cos(mid);
            var ly = cy + labelR * Math.Sin(mid);

            var icon = _items[i].Icon;                
            const double iconSize = 44; // dostosuj
            if (!string.IsNullOrEmpty(icon))
            {
                var img = new Image
                {
                    Source = Base64ToImage(icon),
                    Width = iconSize,
                    Height = iconSize,
                    Stretch = Stretch.Uniform
                };
                // ikona lekko wyżej, żeby pod nią zmieścił się napis
                Canvas.SetLeft(img, lx - iconSize / 2.0);
                Canvas.SetTop(img, ly - iconSize / 2.0 - 14); // -14 = podniesienie
                _root.Children.Add(img);
            }

            var name = _items[i].Name;
            if (!string.IsNullOrEmpty(name))
            {
                var tb = new TextBlock
                {
                    Text = name,
                    FontSize = font,
                    Foreground = Brushes.White,
                    TextAlignment = TextAlignment.Center
                };

                TruncateToWidth(tb, Width * 0.28);
                tb.Measure(Size.Infinity);
                Canvas.SetLeft(tb, lx - tb.DesiredSize.Width / 2.0);
                Canvas.SetTop(tb, ly - tb.DesiredSize.Height / 2.0);
                _root.Children.Add(tb);
            }        
        }

        // ===== OBRYS ZEWNĘTRZNY (opcjonalny) =====
        var outerRing = new Ellipse
        {
            Width = _outerRadius * 2,
            Height = _outerRadius * 2,
            Fill = null,
            Stroke = new SolidColorBrush(Color.FromArgb(110, 255, 255, 255)),
            StrokeThickness = 1.5
        };
        Canvas.SetLeft(outerRing, cx - _outerRadius);
        Canvas.SetTop(outerRing, cy - _outerRadius);
        _root.Children.Add(outerRing);
    }

    // --- geometria „donut slice” ---
    private static Geometry CreateDonutSliceGeometry(
        double cx, double cy,
        double innerR, double outerR,
        double startAngle, double endAngle)
    {
        const double eps = 0.0001;
        if (endAngle - startAngle < eps)
            endAngle = startAngle + eps;

        var sg = new StreamGeometry();
        using (var ctx = sg.Open())
        {
            var ox1 = cx + outerR * Math.Cos(startAngle);
            var oy1 = cy + outerR * Math.Sin(startAngle);
            var ox2 = cx + outerR * Math.Cos(endAngle);
            var oy2 = cy + outerR * Math.Sin(endAngle);

            var ix2 = cx + innerR * Math.Cos(endAngle);
            var iy2 = cy + innerR * Math.Sin(endAngle);
            var ix1 = cx + innerR * Math.Cos(startAngle);
            var iy1 = cy + innerR * Math.Sin(startAngle);

            bool largeArc = (endAngle - startAngle) > Math.PI;

            ctx.BeginFigure(new Point(ox1, oy1), isFilled: true);
            ctx.ArcTo(new Point(ox2, oy2),
                      new Size(outerR, outerR),
                      rotationAngle: 0,
                      isLargeArc: largeArc,
                      sweepDirection: SweepDirection.Clockwise);

            ctx.LineTo(new Point(ix2, iy2));

            ctx.ArcTo(new Point(ix1, iy1),
                      new Size(innerR, innerR),
                      rotationAngle: 0,
                      isLargeArc: largeArc,
                      sweepDirection: SweepDirection.CounterClockwise);

            ctx.EndFigure(isClosed: true);
        }
        return sg;
    }

    private static void Launch(AppLink item)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = item.Path,
                UseShellExecute = true
            };
            if (!string.IsNullOrWhiteSpace(item.Args))
                psi.Arguments = item.Args!;
            Process.Start(psi);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
        }
    }

    // ===== Helpers =====
    private static double Normalize(int n, int nMin, int nMax)
    {
        if (n <= nMin) return 0.0;
        if (n >= nMax) return 1.0;
        return (double)(n - nMin) / (nMax - nMin);
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * Math.Clamp(t, 0, 1);

    private static void TruncateToWidth(TextBlock tb, double maxWidth)
    {
        if (string.IsNullOrEmpty(tb.Text)) return;
        tb.Measure(Size.Infinity);
        if (tb.DesiredSize.Width <= maxWidth) return;

        var text = tb.Text!;
        while (text.Length > 1)
        {
            text = text[..^1];
            tb.Text = text + "…";
            tb.Measure(Size.Infinity);
            if (tb.DesiredSize.Width <= maxWidth) break;
        }
    }

     public Bitmap Base64ToImage(string base64String)
    {
        byte[] bytes = Convert.FromBase64String(base64String);

        using (MemoryStream ms = new MemoryStream(bytes))
        {
            return new Bitmap(ms); 
        }
    }
}

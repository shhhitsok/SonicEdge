using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using SonicEdge.ViewModels;

namespace SonicEdge.Views;

public partial class MainWindow : Window
{
    private static readonly Brush GridBrush = Frozen(0xFF, 0x2A, 0x2A, 0x36);
    private static readonly Brush ZeroBrush = Frozen(0xFF, 0x44, 0x44, 0x52);
    private static readonly Brush LabelBrush = Frozen(0xFF, 0x6A, 0x6A, 0x78);
    private static readonly Color AccentTop = Color.FromRgb(0x5B, 0x8C, 0xFF);
    private static readonly Color AccentBottom = Color.FromRgb(0x7C, 0x5C, 0xFF);

    private const double DbMin = -15, DbMax = 15;

    public MainWindow()
    {
        InitializeComponent();
        StateChanged += OnStateChanged;
        Loaded += OnLoaded;
        Activated += OnActivated;
    }

    /// <summary>After a reboot (e.g. following engine install), re-check without a manual click.</summary>
    private void OnActivated(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel vm && !vm.ApoInstalled)
            vm.RefreshCommand.Execute(null);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.CurveChanged += () => Dispatcher.BeginInvoke(DrawCurve);
            vm.PropertyChanged += (_, ev) =>
            {
                if (ev.PropertyName is nameof(MainViewModel.SpatialWidth)
                    or nameof(MainViewModel.Crossfeed)
                    or nameof(MainViewModel.SpatialEnabled))
                    Dispatcher.BeginInvoke(DrawSpatialPad);
            };
        }
        CurveCanvas.SizeChanged += (_, _) => DrawCurve();
        DrawCurve();

        SpatialPad.SizeChanged += (_, _) => DrawSpatialPad();
        SpatialPad.MouseLeftButtonDown += SpatialPad_MouseDown;
        SpatialPad.MouseMove += SpatialPad_MouseMove;
        SpatialPad.MouseLeftButtonUp += SpatialPad_MouseUp;
        DrawSpatialPad();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ApplyDwmStyling();
    }

    /// <summary>Dark chrome + Windows 11 rounded corners for the borderless window.</summary>
    private void ApplyDwmStyling()
    {
        try
        {
            var handle = new WindowInteropHelper(this).Handle;
            var darkMode = 1;
            DwmSetWindowAttribute(handle, DwmwaUseImmersiveDarkMode, ref darkMode, sizeof(int));
            var cornerPreference = DwmwcpRound;
            DwmSetWindowAttribute(handle, DwmwaWindowCornerPreference, ref cornerPreference, sizeof(int));
        }
        catch
        {
            // Cosmetic only.
        }
    }

    // ---- Response curve ----------------------------------------------------------
    private void DrawCurve()
    {
        var canvas = CurveCanvas;
        double w = canvas.ActualWidth, h = canvas.ActualHeight;
        if (w < 4 || h < 4 || DataContext is not MainViewModel vm) return;

        canvas.Children.Clear();

        double XForHz(double hz) =>
            w * (Math.Log10(hz) - Math.Log10(20)) / (Math.Log10(20000) - Math.Log10(20));
        double YForDb(double db) => h * (1 - (db - DbMin) / (DbMax - DbMin));

        // Horizontal dB gridlines.
        foreach (var db in new[] { -12.0, -6, 0, 6, 12 })
        {
            double y = YForDb(db);
            canvas.Children.Add(new Line
            {
                X1 = 0, X2 = w, Y1 = y, Y2 = y,
                Stroke = db == 0 ? ZeroBrush : GridBrush,
                StrokeThickness = db == 0 ? 1.2 : 1,
            });
            canvas.Children.Add(Label($"{(db > 0 ? "+" : "")}{db:0}", 2, y - 14, 10));
        }

        // Vertical frequency gridlines.
        foreach (var (hz, text) in new[] { (100.0, "100"), (1000.0, "1k"), (10000.0, "10k") })
        {
            double x = XForHz(hz);
            canvas.Children.Add(new Line
            {
                X1 = x, X2 = x, Y1 = 0, Y2 = h, Stroke = GridBrush, StrokeThickness = 1,
            });
            canvas.Children.Add(Label(text, x + 3, h - 16, 10));
        }

        // The curve.
        var pts = vm.BuildCurve();
        var points = new PointCollection(pts.Count);
        foreach (var (hz, dbRaw) in pts)
            points.Add(new Point(XForHz(hz), YForDb(Math.Clamp(dbRaw, DbMin, DbMax))));

        var stroke = new LinearGradientBrush(AccentTop, AccentBottom, 0);

        // Soft fill under the curve down to the 0 dB line.
        var fill = new PointCollection(points) { new Point(w, YForDb(0)), new Point(0, YForDb(0)) };
        canvas.Children.Add(new Polygon
        {
            Points = fill,
            Fill = new LinearGradientBrush(
                Color.FromArgb(0x33, 0x5B, 0x8C, 0xFF),
                Color.FromArgb(0x08, 0x5B, 0x8C, 0xFF), 90),
        });

        canvas.Children.Add(new Polyline
        {
            Points = points,
            Stroke = stroke,
            StrokeThickness = 2.5,
            StrokeLineJoin = PenLineJoin.Round,
        });
    }

    private static System.Windows.Controls.TextBlock Label(string text, double x, double y, double size) => new()
    {
        Text = text,
        FontSize = size,
        Foreground = LabelBrush,
        Margin = new Thickness(x, y, 0, 0),
    };

    private static Brush Frozen(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }

    // ---- 3D spatial pad ----------------------------------------------------------
    private const double PadInset = 26;

    private void DrawSpatialPad()
    {
        var c = SpatialPad;
        double w = c.ActualWidth, h = c.ActualHeight;
        if (w < 8 || h < 8 || DataContext is not MainViewModel vm) return;

        c.Children.Clear();
        double x0 = PadInset, x1 = w - PadInset, y0 = PadInset, y1 = h - PadInset;
        double cx = (x0 + x1) / 2;

        double fx = Math.Clamp(vm.SpatialWidth / 200.0, 0, 1);
        double fy = Math.Clamp(vm.Crossfeed / 100.0, 0, 1);
        double px = x0 + fx * (x1 - x0);
        double py = y1 - fy * (y1 - y0);   // more crossfeed = higher up

        // "Natural width" reference line down the middle.
        c.Children.Add(new Line
        {
            X1 = cx, X2 = cx, Y1 = y0, Y2 = y1,
            Stroke = GridBrush, StrokeThickness = 1,
            StrokeDashArray = new DoubleCollection { 3, 3 },
        });

        // Stage triangle: puck out to the two virtual speakers.
        var beam = Frozen(0x55, 0x5B, 0x8C, 0xFF);
        c.Children.Add(new Line { X1 = px, Y1 = py, X2 = x0, Y2 = y0, Stroke = beam, StrokeThickness = 1.4 });
        c.Children.Add(new Line { X1 = px, Y1 = py, X2 = x1, Y2 = y0, Stroke = beam, StrokeThickness = 1.4 });

        AddMarker(c, x0, y0, "L", below: true);
        AddMarker(c, x1, y0, "R", below: true);
        AddMarker(c, cx, y1, "You", below: false);

        // Puck: soft glow + gradient core.
        AddDisc(c, px, py, 22, Frozen(0x33, 0x5B, 0x8C, 0xFF));
        var core = new Ellipse
        {
            Width = 18, Height = 18,
            Fill = new LinearGradientBrush(AccentTop, AccentBottom, 90),
            Stroke = Brushes.White, StrokeThickness = 2,
        };
        Canvas.SetLeft(core, px - 9);
        Canvas.SetTop(core, py - 9);
        c.Children.Add(core);

        c.Opacity = vm.SpatialEnabled ? 1 : 0.4;
    }

    private static void AddMarker(Canvas c, double x, double y, string text, bool below)
    {
        var dot = new Ellipse { Width = 8, Height = 8, Fill = LabelBrush };
        Canvas.SetLeft(dot, x - 4);
        Canvas.SetTop(dot, y - 4);
        c.Children.Add(dot);

        var tb = new TextBlock
        {
            Text = text, FontSize = 10.5, Foreground = LabelBrush,
            Width = 52, TextAlignment = TextAlignment.Center,
        };
        Canvas.SetLeft(tb, x - 26);
        Canvas.SetTop(tb, below ? y + 6 : y - 20);
        c.Children.Add(tb);
    }

    private static void AddDisc(Canvas c, double x, double y, double d, Brush fill)
    {
        var e = new Ellipse { Width = d, Height = d, Fill = fill };
        Canvas.SetLeft(e, x - d / 2);
        Canvas.SetTop(e, y - d / 2);
        c.Children.Add(e);
    }

    private void SpatialPad_MouseDown(object sender, MouseButtonEventArgs e)
    {
        SpatialPad.CaptureMouse();
        UpdateSpatialFrom(e.GetPosition(SpatialPad));
    }

    private void SpatialPad_MouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && SpatialPad.IsMouseCaptured)
            UpdateSpatialFrom(e.GetPosition(SpatialPad));
    }

    private void SpatialPad_MouseUp(object sender, MouseButtonEventArgs e) =>
        SpatialPad.ReleaseMouseCapture();

    private void UpdateSpatialFrom(Point p)
    {
        if (DataContext is not MainViewModel vm) return;
        double w = SpatialPad.ActualWidth, h = SpatialPad.ActualHeight;
        double span = w - 2 * PadInset, vspan = h - 2 * PadInset;
        if (span < 1 || vspan < 1) return;

        double fx = Math.Clamp((p.X - PadInset) / span, 0, 1);
        double fy = Math.Clamp((p.Y - PadInset) / vspan, 0, 1);
        vm.SpatialWidth = fx * 200;
        vm.Crossfeed = (1 - fy) * 100;   // top of pad = most crossfeed
    }

    // ---- Window chrome buttons ---------------------------------------------------
    private void OnStateChanged(object? sender, EventArgs e)
    {
        RootGrid.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        MaxRestoreButton.Content = WindowState == WindowState.Maximized ? "" : "";
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);

    private void MaxRestore_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
        else SystemCommands.MaximizeWindow(this);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void GamerLog_TextChanged(object sender, TextChangedEventArgs e) => GamerLogBox.ScrollToEnd();

    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwcpRound = 2;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}

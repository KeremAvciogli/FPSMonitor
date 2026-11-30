using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace FPSMonitor;

/// <summary>Settings window: position (mini screen + presets + drag), metrics, Standard/Advanced mode.</summary>
public partial class MainWindow : Window
{
    readonly Settings s;
    readonly App app;

    public MainWindow(Settings settings, App app, bool autostart)
    {
        InitializeComponent();
        s = settings;
        this.app = app;
        DataContext = s;
        (s.Advanced ? AdvancedRadio : StandardRadio).IsChecked = true;
        AutostartBox.IsChecked = autostart;
        loaded = true;
        // Any checkbox bound to Settings: persist after the binding has written the value.
        AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(SaveLater));
        AddHandler(ToggleButton.UncheckedEvent, new RoutedEventHandler(SaveLater));
        Screen.SizeChanged += (_, _) => PlacePreview();
        FooterText.Text = $"Sürüm {typeof(App).Assembly.GetName().Version!.ToString(3)}. " +
                          "Pencereyi kapatınca FPSMonitor tepside çalışmaya devam eder. " +
                          "Tamamen kapatmak için saatin yanındaki simgeye sağ tıkla ve Çıkış'ı seç.";
    }

    bool loaded; // ignore Checked events raised while the constructor sets initial state

    void SaveLater(object sender, RoutedEventArgs e) => Dispatcher.InvokeAsync(() => s.Save());

    /// <summary>Called every tick by App while the window is open.</summary>
    public void Update(List<(string Label, string Value)> lines, string status, string? warning, bool offerPawnIo)
    {
        OverlayWindow.Fill(PreviewText, lines);
        PlacePreview();
        StatusText.Text = status;
        WarningText.Text = warning;
        WarningPanel.Visibility = warning == null ? Visibility.Collapsed : Visibility.Visible;
        PawnIoButton.Visibility = offerPawnIo ? Visibility.Visible : Visibility.Collapsed;
        SensorCount.Text = s.AdvancedSensors.Count == 0 ? "Henüz sensör seçilmedi" : $"{s.AdvancedSensors.Count} sensör seçili";
    }

    void Autostart_Changed(object sender, RoutedEventArgs e)
    {
        if (!loaded) return;
        try { Autostart.Set(AutostartBox.IsChecked == true); }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "FPSMonitor", MessageBoxButton.OK, MessageBoxImage.Warning);
            loaded = false;
            AutostartBox.IsChecked = Autostart.Enabled;
            loaded = true;
        }
    }

    void Size_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (loaded) s.Save();
    }

    void PawnIo_Click(object sender, RoutedEventArgs e)
    {
        PawnIoButton.IsEnabled = false;
        PawnIoButton.Content = "Kuruluyor…";
        app.InstallPawnIo(ok =>
        {
            PawnIoButton.IsEnabled = true;
            PawnIoButton.Content = "PawnIO'yu kur";
            if (!ok) MessageBox.Show(this, "PawnIO kurulamadı. Kurulum sayfası tarayıcıda açılıyor.", "FPSMonitor",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        });
    }

    void PlacePreview()
    {
        Preview.UpdateLayout();
        Canvas.SetLeft(Preview, s.X * Math.Max(0, Screen.Width - Preview.ActualWidth));
        Canvas.SetTop(Preview, s.Y * Math.Max(0, Screen.Height - Preview.ActualHeight));
    }

    void Screen_Click(object sender, MouseButtonEventArgs e)
    {
        // The click point becomes the centre of the overlay.
        var p = e.GetPosition(Screen);
        double freeW = Screen.Width - Preview.ActualWidth, freeH = Screen.Height - Preview.ActualHeight;
        SetPosition(freeW <= 0 ? 0 : (p.X - Preview.ActualWidth / 2) / freeW,
                    freeH <= 0 ? 0 : (p.Y - Preview.ActualHeight / 2) / freeH);
    }

    void Preset_Click(object sender, RoutedEventArgs e)
    {
        var xy = ((string)((Button)sender).Tag).Split(',');
        SetPosition(double.Parse(xy[0], CultureInfo.InvariantCulture), double.Parse(xy[1], CultureInfo.InvariantCulture));
    }

    void SetPosition(double x, double y)
    {
        s.X = Math.Clamp(x, 0, 1);
        s.Y = Math.Clamp(y, 0, 1);
        s.Save();
        PlacePreview();
    }

    void Drag_Changed(object sender, RoutedEventArgs e) => app.SetDragging(DragToggle.IsChecked == true);

    void Mode_Changed(object sender, RoutedEventArgs e)
    {
        s.Advanced = AdvancedRadio.IsChecked == true;
        AdvancedPanel.Visibility = s.Advanced ? Visibility.Visible : Visibility.Collapsed;
    }

    void Sensors_Click(object sender, RoutedEventArgs e) => app.OpenSensors();
    void Toggle_Click(object sender, RoutedEventArgs e) => app.Toggle();

    void Log_Click(object sender, RoutedEventArgs e)
    {
        if (File.Exists(Log.Path))
            Process.Start("explorer.exe", $"/select,\"{Log.Path}\"");
        else
            MessageBox.Show(this, "Henüz hiç hata kaydedilmedi.", "FPSMonitor", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Closing the window keeps the app running in the tray; leave drag mode so the overlay is click-through again.
        if (!app.Quitting) { e.Cancel = true; DragToggle.IsChecked = false; Hide(); }
        base.OnClosing(e);
    }
}

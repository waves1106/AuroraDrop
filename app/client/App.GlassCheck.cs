// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using NekoDrop.Aurora;

namespace NekoDrop;

public sealed partial class App
{
    // Use production views and the normal WPF dispatcher with synthetic state.
    // No production startup, service, tray, clipboard, account or store requests.
    static int GlassCheck(string path, string language, string mode)
    {
        if (!Path.IsPathFullyQualified(path) || Directory.Exists(path) ||
            language is not ("en" or "zh") || mode is not ("dark" or "light")) return 2;
        Directory.CreateDirectory(path);
        EvidenceOnly = true;
        Settings.ReadOnly = true;
        ModuleSettings.Folder = Path.Combine(path, "modules");
        L.Use(language);
        try
        {
            var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Settings.Appearance = mode;
            app.Settings.Language = language;
            app.Settings.DeviceView = "radar";
            app._theme = Theme.Build(forceDark: mode == "dark");
            app.Resources.MergedDictionaries.Add(app._theme);
            app.EnsureStyles();
            using var controller = new AuroraController(new() { Sound = false }, new(), new(), preview: true)
            {
                IsolatedEvidence = true, PreviewBounds = new System.Drawing.Rectangle(-32000, -32000, 960, 540)
            };
            app.AuroraUi = controller;
            controller.Options.Symphony.ArrivalSound = false;
            app.CheckWindows(path);
            return 0;
        }
        catch (Exception e)
        {
            File.WriteAllText(Path.Combine(path, "error.log"), e.ToString());
            return 1;
        }
    }

    void CheckWindows(string dir)
    {
        void Check(bool ok, string text)
        {
            if (!ok) throw new InvalidOperationException(text);
            File.AppendAllText(Path.Combine(dir, "checks.log"), text + "\n");
        }

        void Show(Window window)
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = window.Top = -20000;
            window.ShowActivated = window.ShowInTaskbar = false;
            window.Show();
        }

        RenderTargetBitmap CaptureWindow(Window view, double scale, int delay)
        {
            view.UpdateLayout();
            Pump(TimeSpan.FromMilliseconds(delay));
            view.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth * scale),
                (int)Math.Ceiling(view.ActualHeight * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            bitmap.Render(view);
            bitmap.Freeze();
            return bitmap;
        }

        void Snap(Window view, string name, double scale = 1, int delay = 420) =>
            SaveCapture(CaptureWindow(view, scale, delay), name);

        void SaveCapture(RenderTargetBitmap bitmap, string name)
        {
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream = File.Open(Path.Combine(dir, name + ".png"), FileMode.CreateNew);
            png.Save(stream);
        }

        var sample = Path.Combine(dir, "settings.json");
        File.WriteAllText(sample, System.Text.Json.JsonSerializer.Serialize(new Settings
        {
            Appearance = Settings.Appearance, ReduceMotion = true, SolidControls = true, Accent = "indigo"
        }));
        var roundTrip = Settings.LoadFrom(sample);
        Check(roundTrip.Appearance == Settings.Appearance && roundTrip.ReduceMotion && roundTrip.SolidControls &&
            roundTrip.Accent == "indigo", "Settings round trip");
        Model.Air = "ready";
        Model.Mode = "concurrent";
        Model.RadioOn = true;
        Model.Ssid = "Studio 5G";
        var phone = new Device { Id = "phone", Name = "iPhone 16 Pro", Model = "iPhone17,1" };
        var mac = new Device { Id = "mac", Name = "MacBook Air", Model = "Mac14,2" };
        var pad = new Device { Id = "pad", Name = "iPad mini", Model = "iPad14,1" };
        Model.Devices.Add(phone);
        Model.Devices.Add(mac);
        Model.Devices.Add(pad);
        Model.History.Add(new() { Peer = phone.Name, Name = "IMG_4082.HEIC", Paths = [@"C:\Fixtures\IMG_4082.HEIC"], Bytes = 3742000, LivePhoto = true });
        Model.History.Add(new() { Peer = mac.Name, Name = "Moodboard.pdf", Paths = [@"C:\Fixtures\Moodboard.pdf"], Bytes = 215000, When = DateTime.Now.AddMinutes(-8) });
        Model.History.Add(new() { Peer = pad.Name, Name = "Studio.mov", Status = "failed", When = DateTime.Now.AddHours(-2) });
        Model.History.Add(new() { Peer = pad.Name, Name = "IMG_2103.JPG", Direction = "sent", Bytes = 1405000 });
        var main = new MainWindow();
        Show(main);
        Snap(main, "nearby", delay: 730);
        Check(main.Radar.IsVisible && main.Selection.ActualHeight > 0, "Nearby selected");
        Check(main.Dock.TranslatePoint(new Point(), main).X < main.Workspace.TranslatePoint(new Point(), main).X &&
            main.Latest.Items.Count == 2 && main.NearbyCount.Text == "3", "Left navigation and recent transfers");
        var recentRow = main.Latest.ItemContainerGenerator.ContainerFromIndex(0);
        static Button? FindButton(DependencyObject root)
        {
            if (root is Button button) return button;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
                if (FindButton(VisualTreeHelper.GetChild(root, i)) is { } found) return found;
            return null;
        }
        FindButton(recentRow)?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(main.HistoryNav.IsChecked == true && main.RecentReceivedTab.IsChecked == true, "Recent transfer opens the correct history");
        main.NearbyNav.IsChecked = true;
        main.DropTarget.Visibility = Visibility.Visible;
        Snap(main, "drop");
        main.DropTarget.Visibility = Visibility.Collapsed;
        Snap(main, "nearby-150", 1.5);
        var originalMode = Settings.Appearance;
        Settings.Appearance = Theme.Dark ? "light" : "dark";
        bool oldDark = Theme.Dark;
        ApplyTheme();
        Snap(main, "switched");
        Check(Theme.Dark != oldDark, "Live theme switch");
        Settings.Appearance = originalMode;
        ApplyTheme();
        Check(Theme.Dark == oldDark, "Live theme restored");
        var request = new Request { Id = "r", Sender = phone.Name, Model = phone.Model, What = L.F("what.photos", 3) };
        Model.Requests.Add(request);
        phone.Ask = request;
        Snap(main, "request");
        request.Receiving = true;
        request.Progress = .64;
        request.Status = L.F("req.receivingPct", .64) + " · 38.6 MB/s";
        mac.Busy = true;
        mac.State = "sending";
        mac.Progress = .42;
        mac.Status = L.F("send.sending", .42) + " · 48.5 MB/s";
        var payload = new DataObject(DataFormats.FileDrop, new[] { @"C:\Fixtures\Studio.mov" });
        Check(DropData.CanDrop(payload) && DropData.ExtractForSend(payload).SequenceEqual(ClipboardData.ExtractClipboardData(payload))
            && DropData.ExtractForSend(payload).Length == 1, "File drop and clipboard payloads");
        foreach (var file in DropData.ExtractForSend(payload)) Model.Files.Add(file);
        Model.Files.Add(@"C:\Fixtures\Cover.heic");
        Snap(main, "sending");
        if (L.Code == "zh" && !Theme.Dark)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var times = new List<long>();
            var shots = new List<RenderTargetBitmap>();
            while (clock.ElapsedMilliseconds < 3600 && shots.Count < 150)
            {
                var t = clock.ElapsedMilliseconds;
                (t is >= 600 and < 1600 ? main.TransfersNav : t is >= 1600 and < 2600 ? main.HistoryNav : main.NearbyNav).IsChecked = true;
                shots.Add(CaptureWindow(main, 1, 16));
                times.Add(clock.ElapsedMilliseconds);
            }
            for (int i = 0; i < shots.Count; i++) SaveCapture(shots[i], $"frame-{i:00}");
            shots.Clear();
            File.WriteAllText(Path.Combine(dir, "times.json"), System.Text.Json.JsonSerializer.Serialize(times));
        }
        main.TransfersNav.IsChecked = true;
        Snap(main, "transfers");
        Check(main.Outbound.Items.Count == 1 && main.Transfers.IsVisible, "Outbound progress visible");
        Check(main.Radar.HandleTransferCancelClick(mac) && mac.ConfirmCancel, "Cancel requires confirmation");
        main.HistoryNav.IsChecked = true;
        Snap(main, "history");
        Check(!mac.ConfirmCancel, "Cancel disarmed when leaving transfers");
        Check(main.ReceivedList.Items.Count == 3, "Received history");
        main.RecentSentTab.IsChecked = true;
        Check(main.ReceivedList.Items.Count == 1, "Sent history");
        var fullHistory = new HistoryWindow();
        Show(fullHistory);
        Snap(fullHistory, "history-full");
        fullHistory.Close();
        main.NearbyNav.IsChecked = true;
        main.Width = 500;
        main.Height = 460;
        Snap(main, "compact");
        Check(main.Compact && main.Radar.ListLayer.IsVisible && main.Radar.ListChoice.IsChecked == true && Settings.DeviceView == "radar", "Compact list fallback");
        Model.Air = "service_stopped";
        Snap(main, "compact-offline");
        Model.Air = "ready";
        main.Width = 912;
        main.Height = 704;
        main.UpdateLayout();
        Snap(main, "resized");
        Check(main.Radar.RadarLayer.IsVisible && main.Radar.RadarChoice.IsChecked == true, "Radar restored after resize");
        phone.Ask = null;
        Model.Requests.Clear();
        Model.Files.Clear();
        Model.Devices.Clear();
        Snap(main, "empty");
        Check(main.NoTransfers.Visibility == Visibility.Visible, "Cleared active rows on reset");
        Model.Air = "standby";
        Snap(main, "standby");
        Model.Air = "no_adapter";
        Snap(main, "no-adapter");
        Model.Air = "ready";
        Model.Devices.Add(phone);
        Model.Devices.Add(pad);
        for (var i = 0; i < 6; i++) Model.Devices.Add(new() { Id = $"d{i}", Name = $"Tablet {i}", Model = pad.Model });
        Snap(main, "eight");
        Check(main.Radar.RadarLayer.IsVisible, "Eight devices on the radar");
        Model.Devices.Add(new() { Id = "d6", Name = "Tablet 6", Model = pad.Model });
        Snap(main, "crowded");
        Check(main.Radar.ListLayer.IsVisible, "Nine devices use scrollable list");
        while (Model.Devices.Count > 2) Model.Devices.RemoveAt(2);
        pad.MarkStale();
        Snap(main, "stale");
        pad.ClearStale();
        main.Radar.GridChoice.IsChecked = true;
        Snap(main, "grid");
        main.Radar.RadarChoice.IsChecked = true;
        Settings.ReduceMotion = Settings.SolidControls = true;
        main.RefreshThemeVisuals();
        Snap(main, "reduced");
        Check(Motion.Reduced && GlassLens.Opaque && !main.Radar.Animate, "Reduced motion and opacity");
        Settings.ReduceMotion = Settings.SolidControls = false;
        main.Close();
        if (L.Code == "zh" && !Theme.Dark)
        {
            var controller = AuroraUi!;
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var frames = new List<long>();
            void CaptureFor(int milliseconds)
            {
                var until = stopwatch.ElapsedMilliseconds + milliseconds;
                do
                {
                    Pump(TimeSpan.FromMilliseconds(37));
                    var index = frames.Count;
                    frames.Add(stopwatch.ElapsedMilliseconds);
                    controller.Capture(Path.Combine(dir, $"native-{index:000}"));
                } while (stopwatch.ElapsedMilliseconds < until);
            }
            controller.ShowSend();
            CaptureFor(1500);
            controller.Hide();
            controller.Feed(new() { ["event"]="asked", ["id"]="clip", ["sender"]="Quick Share", ["pin"]="0123",
                ["files"]=new System.Text.Json.Nodes.JsonArray("Light.jpg") });
            CaptureFor(1300);
            Check(controller.ShowIncoming("clip") && controller.Ui == UiPhase.ReceiveRequest &&
                !controller.Adapter.Tasks["clip"].Answered, "Open correct request without answering");
            controller.Answer(true);
            for (int i = 1; i <= 10; i++)
            {
                controller.Feed(new() { ["event"]="incoming", ["id"]="clip", ["done"]=i * 1000000, ["total"]=10000000 });
                CaptureFor(155);
            }
            controller.Feed(new() { ["event"]="stored", ["id"]="clip", ["folder"]=dir,
                ["names"]=new System.Text.Json.Nodes.JsonArray("nearby.png") });
            CaptureFor(2350);
            File.WriteAllText(Path.Combine(dir, "gpu-times.json"), System.Text.Json.JsonSerializer.Serialize(frames));
            Check(controller.RuntimeAvailable && controller.FrameCount > 0 &&
                controller.Ui == UiPhase.ReceiveCompleted, "GPU sequence reached receive completion");
            controller.Hide();
        }

        var settings = new SettingsWindow();
        Show(settings);
        foreach (var tab in new[] { "general", "network", "appleid", "mta", "plugins", "store", "appearance", "ui", "hardware", "updates" })
        {
            settings.Navigate(tab);
            Snap(settings, "settings-" + tab);
            if (tab == "ui")
            {
                var pane = settings.PageUI.Children.OfType<AuroraSettingsPane>().Single();
                var segments = (StackPanel)((Border)pane.Children[0]).Child;
                ((RadioButton)segments.Children[1]).IsChecked = true;
                Snap(settings, "settings-motion");
                ((RadioButton)segments.Children[2]).IsChecked = true;
                Snap(settings, "settings-engine");
            }
            Check(settings.PageStack.Children.OfType<FrameworkElement>().Count(x => x.IsVisible) == 1 &&
                settings.Scroller.VerticalOffset == 0, "Single visible page at top: " + tab);
        }
        Check(settings.CategoryDock.TranslatePoint(new Point(), settings).X < settings.SettingsBody.TranslatePoint(new Point(), settings).X, "Settings navigation on left");
        settings.CheckNowButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(settings.UpdateBox.IsVisible && settings.OpenReleasesButton.IsVisible, "Manual update guidance without fetching");
        Snap(settings, "settings-manual");
        settings.Navigate("appearance");
        settings.Width = 620;
        settings.Height = 460;
        Snap(settings, "settings-compact");
        Snap(settings, "settings-200", 2);
        settings.Navigate("network");
        Snap(settings, "settings-compact-network");
        settings.Navigate("plugins");
        Snap(settings, "settings-compact-plugins");
        settings.Close();
        Check(!Current.Windows.OfType<MainWindow>().Any() && !Current.Windows.OfType<SettingsWindow>().Any(),
            "Main and settings windows closed");
    }
}

// SPDX-License-Identifier: GPL-2.0-only
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace NekoDrop;

public sealed partial class App : Application
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--update-selftest"]) return UpdateSourceSelfTest.Run();
        if (args is ["--glass-check", var folder, var locale, var appearance]) return GlassCheck(folder, locale, appearance);
        if (args is ["--phase03-visual", var path, var language]) return VisualRun(path,language);
        if (args is ["--phase03-fixtures", var output]) return PhaseFixtures.Run(output);
        if (args.Contains("--audio-lifecycle-test")) return Aurora.AudioLifecycleValidation.Run(args);
        if (args.Contains("--resource-lifecycle-test")) return Aurora.ResourceLifecycleValidation.Run(args);
        if (args.Contains("--harmony-stability-test")) return Aurora.HarmonyStabilityValidation.Run(args);
        if (args.Contains("--harmony-interaction-test")) return Aurora.HarmonyValidation.Run(args);
        if (args.Contains("--symphony-selftest")) return Aurora.SymphonyValidation.Tests(args);
        if (args.Contains("--symphony-golden")) return Aurora.SymphonyValidation.Golden(args);
        if (args.Contains("--symphony-evidence")) return Aurora.SymphonyValidation.Evidence(args);
        if (args.Contains("--aurora-ui-settings-preview")) return Aurora.AuroraSettingsPreview.Run(args);
        if (args.Contains("--aurora-audio-selftest")) return Aurora.AuroraAudioTest.Run();
        if (args.Contains("--aurora-preview")) return Aurora.AuroraPreview.Run(args);
        if (args.Contains("--aurora-selftest")) return Aurora.AuroraSelfTest.Run();
        if (SelfTests.TryRun(args) is { } exitCode) return exitCode;
        // Started by the plugin store to replace this copy: wait for it to quit first.
        int after = Array.IndexOf(args, "--after");
        if (after >= 0 && after + 1 < args.Length)
        {
            if (int.TryParse(args[after + 1], out var pid))
                try { using var old = Process.GetProcessById(pid); old.WaitForExit(20000); } catch (ArgumentException) { }
            args = args.Where((_, i) => i != after && i != after + 1).ToArray();
        }
        // Chosen in the Share sheet: send what was shared, like Explorer's verb.
        if (args.Length == 0 && Shell.SharedFiles() is { Length: > 0 } shared) args = ["--send", .. shared];
        var pipeName = "nekodrop-ui-" + WindowsIdentity.GetCurrent().User?.Value;
        using var single = new Mutex(true, @"Local\nekodrop-ui", out var first);
        if (!first && !args.Contains("--snapshot") && !args.Contains("--panel-selftest"))
        {
            // Hand the arguments (files to send, a notification's answer) to the running copy.
            // Explorer or the notification gave this short-lived process the right to
            // come to the front; pass it on, or the running copy's window opens behind
            // Explorer and the click looks like it did nothing (#45).
            AllowSetForegroundWindow(-1 /* ASFW_ANY */);
            Exception? why = null;
            // A copy that is just starting (signed in a moment ago, or busy) gets a
            // few tries instead of losing the files or the answer silently.
            for (var attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.Out);
                    client.Connect(4000);
                    using var w = new StreamWriter(client, new UTF8Encoding(false));
                    w.WriteLine(string.Join("\u001f", args));
                    return 0;
                }
                catch (Exception e) { why = e; Thread.Sleep(500); }
            }
            EngineLog($"ui: could not hand {DescribeArgs(args)} to the running nekodrop: {why?.GetType().Name}: {why?.Message}");
            return 0;
        }
        var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app._pipeName = pipeName;
        app._startArgs = args;
        return app.Run();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(int processId);

    /// <summary>What the arguments ask for, for the log (no file names: they go into reports).</summary>
    static string DescribeArgs(string[] args) =>
        args.Length > 0 && args[0].StartsWith("nekodrop:", StringComparison.OrdinalIgnoreCase)
            ? args[0].Split('?')[0]
            : args.Contains("--send") ? $"--send ({args.SkipWhile(a => a != "--send").Count() - 1} items)" : string.Join(" ", args);

    string _pipeName = "";
    string[] _startArgs = [];
    public static App Instance => (App)Current;
    public AppModel Model { get; } = new();
    public Settings Settings { get; } = EvidenceOnly ? new Settings { DeviceName="AuroraDrop", CustomSaveFolder=@"C:\Fixtures\Receive" } : Settings.Load();
    public ServiceLink Service { get; } = new();
    QuickModeSelection? _quickModes;
    internal QuickModeSelection QuickModes => _quickModes ??= new(Service.SetModeAsync, Service.RequestStatus);
    public Engine Engine { get; } = new();
    /// <summary>
    /// Every protocol other than AirDrop, routed by ID: MTA, LocalSend, Quick Share
    /// and Huawei Share when enabled, plus installed third-party modules.
    /// </summary>
    public ProtocolHost Protocols { get; } = new(ProtocolCatalog.Create());
    /// <summary>Third-party modules from the plugin store (Plugins.cs): loaded once, routed by the host.</summary>
    public PluginHost Plugins { get; } = new();
    readonly Wake _wake = new();
    MainWindow? _window;
    HistoryWindow? _history;
    readonly Dictionary<string, Request> _requests = [];
    readonly Dictionary<string, string> _askSender = [];
    readonly Dictionary<string, string> _askIcon = [];
    readonly Dictionary<string, List<string>> _recentBatches = [];
    readonly Dictionary<string, (string DeviceId, string DeviceName, List<string> Files)> _sendInfo = [];
    readonly Dictionary<string, (string FromName, List<string> TempPaths)> _relayOrigin = [];
    /// <summary>Incoming requests from a relay end, and the other end their files go to.</summary>
    readonly Dictionary<string, RelayEnd> _relayTo = [];
    /// <summary>Active AirDrop send/receive IDs; while non-empty, MTA BLE active scanning yields to AWDL.</summary>
    readonly HashSet<string> _airDropActive = new(StringComparer.Ordinal);

    bool IsAirDropRequestId(string id) => Protocols.IsAirDropRequest(id);
    bool IsAirDropPeer(string id) => Protocols.IsAirDropPeer(id);

    public Aurora.AuroraController? AuroraUi { get; private set; }
    public string DiscoveryStatus { get; private set; }="接收发现尚未检查；本机广播状态不能证明 iPhone 已发现电脑";
    public void RefreshDiscovery(bool reset=false){if(Engine.Running){Engine.DiscoveryHealth(reset);DiscoveryStatus=reset?"已请求重新初始化发现 socket；文件传输继续":"正在检查接收广播…";}else DiscoveryStatus="AirDrop 协议引擎未运行，请检查服务、接收可见性和 AWDL 接口";}
    internal bool IsQuitting => _quitting;
    protected override void OnStartup(StartupEventArgs e)
    {
        if (EvidenceOnly) return;
        base.OnStartup(e);
        L.Use(Settings.Language);
        var snap = Array.IndexOf(_startArgs, "--snapshot");
        if (snap >= 0 && snap + 1 < _startArgs.Length) { Settings.ReadOnly = true; Snapshot(_startArgs[snap + 1]); return; }
        if (_startArgs.Contains("--panel-selftest")) { ApplyTheme(); Shutdown(PanelLifecycleSelfTest.Run(this)); return; }
        DispatcherUnhandledException += (_, args) =>
        {
            EngineLog($"ui: unhandled dispatcher exception: {args.Exception}");
            args.Handled = true;
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            EngineLog($"ui: unobserved task exception: {args.Exception.Flatten()}");
            args.SetObserved();
        };
        foreach (var rec in TransferHistory.Load()) Model.History.Add(rec);
        Shell.SetIdentity();
        Shell.Log = EngineLog;
        SmoothScroll.Register();
        try { Shell.Register(Settings.StartWithWindows); } catch (Exception) { }
        ApplyTheme();
        AuroraUi = new(Aurora.AuroraOptions.Load(), Model.Files, Model.Devices, Answer, SendTo, CancelAuroraTask, openSend: ShowSendWindow);
        AuroraUi.FaultLogged+=EngineLog;
        AuroraUi.Resonance.StatusChanged+=()=>{if(AuroraUi.Resonance.LastError.Length>0)EngineLog("Aurora Resonance: "+AuroraUi.Resonance.LastError);};
        AuroraUi.PresentationChanged += () =>
        {
            foreach (var request in _requests.Values)
            {
                if (AuroraUi.RuntimeAvailable && AuroraUi.Options.Enabled && AuroraUi.Options.ReceiveAnimation) DetachAsk(request); else AttachAsk(request);
            }
        };
        CreateTray();
        ApplyHotkey();
        AuroraUi.RegisterKeys(Settings.HotkeyKeys);
        ApplyDragFloat();
        Service.State += o => Dispatcher.BeginInvoke(() => OnServiceState(o));
        Service.Connected += up => Dispatcher.BeginInvoke(() =>
        {
            if (up) return;
            Model.Status = L.T("status.noService");
            Model.ModeChanging = false;
            Model.ModeNotice = "";
            _quickModes?.Disconnected();
            Model.Air = "service_stopped";
            Model.RadioOn = false;
            RefreshTrayStatus();
        });
        Model.Allow = Settings.Discoverable;
        Model.MtaOn = Settings.MtaOn;
        Model.RelayOn = Settings.RelayOn;
        Service.Connected += up => { if (up) Dispatcher.BeginInvoke(ReportPanelVisibility); };
        Service.Start();
        Engine.Event += (source, o) => Dispatcher.BeginInvoke(() =>
        {
            if (_quitting) return;
            if (Engine.IsCurrent(source) && !_restartEngine) OnEngine(o);
            else if (Engine.IsRetiring(source) && ((string?)o["event"] is "stored" or "lost" ||
                     (string?)o["event"] == "send" && (string?)o["state"] is "done" or "sent" or "failed" or "declined" or "cancelled"))
                OnEngine(o);
        });
        Engine.Event += (_, o) => { if (!ProgressTooSoon(o)) EngineLog($"event {(string?)o["event"]} {(string?)o["state"]}"); };
        Engine.Log += EngineLog;
        Protocols.Event += (name, o) => Dispatcher.BeginInvoke(() => OnEngine(o));
        Protocols.Event += (name, o) =>
        {
            var ev = (string?)o["event"];
            // Huawei Share logs everything; the others skip the chatty ones.
            if (name != HuaweiShareEngine.Protocol && (ev == "incoming" || (ev == "send" && (string?)o["state"] == "sending"))) return;
            EngineLog($"event {(string?)o["event"]} {(string?)o["state"]}");
        };
        Protocols.Log += EngineLog;
        Protocols.Created += (name, engine) =>
        {
            if (engine is not MtaEngine mta) return;
            mta.IncomingHandshake += () => Dispatcher.BeginInvoke(() =>
            {
                /* An Android phone starts a transfer: if it may be a relay end, wake the other end's protocol early. */
                foreach (var protocol in WorkingRelayRules.Where(r => r.From.Protocol == RelayEnd.Mta).Select(r => r.To.Protocol).Distinct())
                    LookOn(protocol);
            });
        };
        Plugins.Log += EngineLog;
        Plugins.Call += (engine, name, args, seq) => Dispatcher.BeginInvoke(() => OnPluginCall(engine, name, args, seq));
        Plugins.Load();
        foreach (var module in Plugins.Engines) module.Ended += e => Dispatcher.BeginInvoke(() => CloseModuleDialog(e));
        foreach (var module in Plugins.Engines) Protocols.Add(module.Spec());
        System.Net.NetworkInformation.NetworkChange.NetworkAddressChanged += OnQuickShareNetworkChanged;
        Model.LocalSendOn = Settings.LocalSendOn;
        EngineLog(Protocols.DescribeReadiness());
        Protocols.Apply(Settings);
        if (Settings.Discoverable) StartEngine();
        _wake.AirDropNearby += () => Dispatcher.BeginInvoke(() =>
        {
            // effectiveMode (0.1.36+): a card that runs on demand although Concurrent is
            // chosen (RTL8852CE) was never woken by a nearby iPhone (#32).
            var mode = (string?)Service.Last?["effectiveMode"] ?? (string?)Service.Last?["mode"];
            if (mode == "ondemand") Service.Wake(fromBle: true);
        });
        _wake.Start();
        var watchdog = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        watchdog.Tick += (_, _) => EngineWatchdog();
        watchdog.Start();
        // Peers kept from an earlier browse age out on their own clock (SweepStale).
        var staleSweep = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        staleSweep.Tick += (_, _) => { if (Model.Devices.Any(d => d.Stale)) SweepStale(); };
        staleSweep.Start();
        // Updates: a look a minute after start, then every 6 hours.
        var updates = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        updates.Tick += (_, _) => { updates.Interval = TimeSpan.FromHours(6); _ = CheckForUpdate(false); };
        updates.Start();
        AttachDefaultDeviceSync();
        FollowClashTun();
        _ = Task.Run(ListenForArgs);
        HandleArgs(_startArgs, fromStart: true);
    }

    /// <summary>Starts NekoDropService (Windows asks for administrator rights).</summary>
    public static void StartService()
    {
        try
        {
            Process.Start(new ProcessStartInfo("sc.exe", "start NekoDropService")
                { UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden });
        }
        catch (Exception) { /* the user said no */ }
    }

    /// <summary>After the language setting changes: menus, Explorer verb and open windows follow.</summary>
    public void ApplyLanguage()
    {
        L.Use(Settings.Language);
        ApplyTheme();
        RefreshTrayStatus();

        try { Shell.Register(Settings.StartWithWindows); } catch (Exception) { }
        if (_dragFloat is not null) { var df = _dragFloat; _dragFloat = null; df.Close(); }
        if (_window is not null) { var w = _window; var shown = w.IsVisible; _window = null; w.Close(); if (shown) ShowWindow(); }
    }

    /// <summary>Who can send to this PC, from the AirDrop mark: "off", "contacts" or "everyone".</summary>
    public void SetReceive(string mode)
    {
        if (mode == "off") { SetDiscoverable(false); return; }
        var changed = Settings.Receive != mode;
        Settings.Receive = mode;
        Settings.Save();
        if (!Model.Allow) SetDiscoverable(true); // starts the engine, which reads the mode
        else if (changed) RestartEngine();
        _window?.ShowMark();
        _settings?.ShowReceive();
    }

    public void SetDiscoverable(bool on)
    {
        Model.Allow = on;
        Settings.Discoverable = on;
        Settings.Save();
        Protocols.Apply(Settings);
        if (on) { StartEngine(); Service.Wake(); }
        else { _airDropActive.Clear(); SyncMtaRadioYield(); _ = UpdateEngine(); }
    }

    public void ApplyMta()
    {
        Model.MtaOn = Settings.MtaOn;
        Model.RelayOn = Settings.RelayOn;
        Model.LocalSendOn = Settings.LocalSendOn;
        Model.QuickShareOn = Settings.QuickShareOn;
        Model.HuaweiShareOn = Settings.HuaweiShareOn;
        // Loads what was switched on, unloads what was switched off; a new engine
        // starts looking if a panel is open.
        Protocols.Apply(Settings);
        Model.OtherProtocolOn = Protocols.LiveNames.Any(name =>
            name is not (RelayEnd.Mta or LocalSendEngine.ProtocolName or QuickShareEngine.Protocol
                or HuaweiShareEngine.Protocol));
        if (HasLookingPanel) Protocols.Look(true);
    }

    bool _clashLooking;

    /// <summary>
    /// At start and when addresses change: turns Clash TUN switching on once a Clash TUN
    /// adapter is up, and starts the watcher again after an update stopped it.
    /// </summary>
    async void FollowClashTun()
    {
        if (_clashLooking || _quitting || !Modules.Managed) return;
        if (Settings.ClashLink == ClashTun.Auto && !Modules.Listed(Modules.Clash))
        {
            _clashLooking = true; // once per run
            if (!ClashTun.Start()) EngineLog("clash: could not start TUN switching");
            return;
        }
        if (!ClashTun.MayTurnOn(Settings)) return;
        _clashLooking = true;
        var on = false;
        try
        {
            await Task.Delay(2000); // address changes come in bursts while the adapter comes up
            if (!await Task.Run(ClashTun.Present) || _quitting || !ClashTun.MayTurnOn(Settings)) return;
            if (!ClashTun.Start()) { EngineLog("clash: TUN adapter found, but TUN switching could not start"); return; }
            on = true;
            Settings.ClashLink = ClashTun.Auto;
            Modules.ClashAuto = true;
            try { Settings.Save(); }
            catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException) { EngineLog($"clash: could not save the setting: {e.Message}"); }
            EngineLog("clash: TUN adapter found, TUN switching turned on");
            _settings?.ClashTurnedOn();
            Shell.DoneToast("clash", L.T("clash.autoTitle"), L.T("clash.autoBody"), null);
        }
        finally { _clashLooking = on; } // on: nothing left to look for in this run
    }

    void OnQuickShareNetworkChanged(object? sender, EventArgs e)
    {
        Protocols.Get<QuickShareEngine>()?.RefreshNetwork();
        Dispatcher.BeginInvoke(() =>
        {
            FollowClashTun();
            Protocols.Get(HuaweiShareEngine.Protocol)?.Apply(Settings);
            RefreshModulesLater();
        });
    }

    System.Windows.Threading.DispatcherTimer? _moduleNetworkTimer;

    /// <summary>
    /// Third-party modules get the PC's address when they start: start the ones that
    /// waited for a network, and restart the ones whose address changed. Address
    /// changes come in bursts, and On-Demand mode takes Wi-Fi away for a transfer and
    /// gives it back: wait until it is quiet and no transfer runs. A module whose
    /// address is the same by then is left alone.
    /// </summary>
    void RefreshModulesLater()
    {
        if (_quitting || Plugins.Engines.Count == 0) return;
        if (_moduleNetworkTimer is null)
        {
            _moduleNetworkTimer = new() { Interval = TimeSpan.FromSeconds(2) };
            _moduleNetworkTimer.Tick += (_, _) =>
            {
                if (!_quitting && HasActiveTransfer()) return; // check again in 2 s
                _moduleNetworkTimer.Stop();
                if (_quitting) return;
                foreach (var module in Plugins.Engines) Protocols.Get(module.Protocol)?.Apply(Settings);
            };
        }
        _moduleNetworkTimer.Stop();
        _moduleNetworkTimer.Start();
    }

    public void SetRelay(bool on)
    {
        Settings.RelayOn = on;
        Settings.Save();
        Model.RelayOn = Settings.RelayOn;
        if (on && WorkingRelayRules.Count == 0) EngineLog("relay: on, but no rule can work yet");
    }

    public void SetAutoAccept(string mode)
    {
        Settings.AutoAcceptMode = mode is "everyone" or "contacts" ? mode : "off";
        Settings.Ask = Settings.AutoAcceptMode != "everyone";
        Settings.Save();
        Engine.Apply(Settings);
    }

    /// <summary>Quits so a new copy (already started with --after) takes over.
    /// The radio stays with nekodrop: the new copy connects again at once.</summary>
    public void QuitForRestart() => Quit(handBack: false);

    void Quit() => Quit(handBack: true);

    async void Quit(bool handBack)
    {
        if (_quitting) return;
        _quitting = true;
        // Keep the user's discoverable/mode preference. The service's pause is
        // persisted until the next ordinary client connection sends client-open.
        var handback = handBack ? Service.QuitAsync() : Task.FromResult(true);
        try
        {
            AuroraUi?.Dispose();
            _hotkey?.Dispose();
            _dragWatcher?.Dispose();
            _dragFloat?.Close();
            _wake.Dispose();
            System.Net.NetworkInformation.NetworkChange.NetworkAddressChanged -= OnQuickShareNetworkChanged;
            Protocols.Dispose();
            await UpdateEngine();
        }
        finally
        {
            if (!await handback) EngineLog("ui: the service did not acknowledge the Quit hand-back request");
            Service.Dispose();
            if (_tray is not null) _tray.Visible = false;
            Shutdown();
        }
    }

    async Task ListenForArgs()
    {
        while (true)
        {
            try
            {
                // Only this user, by the user's SID: CurrentUserOnly grants the token's
                // owner, which is the Administrators group when this copy runs elevated,
                // and then Explorer's right-click and the notification buttons (run
                // unelevated) could not reach it (#45).
                var security = new PipeSecurity();
                security.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User!,
                                                          PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance,
                                                          System.Security.AccessControl.AccessControlType.Allow));
                using var server = NamedPipeServerStreamAcl.Create(_pipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                                                                   PipeOptions.Asynchronous, 0, 0, security);
                await server.WaitForConnectionAsync();
                using var r = new StreamReader(server, Encoding.UTF8);
                var line = await r.ReadLineAsync() ?? "";
                var args = line.Length == 0 ? [] : line.Split('\u001f');
                EngineLog("ui: got " + DescribeArgs(args));
                await Dispatcher.BeginInvoke(() => HandleArgs(args, fromStart: false));
            }
            catch (Exception e) { EngineLog($"ui: argument pipe: {e.GetType().Name}: {e.Message}"); await Task.Delay(500); }
        }
    }

    /// <summary>--send FILE…, --background, or a nekodrop: URI from a notification.</summary>
    void HandleArgs(string[] args, bool fromStart)
    {
        int open = Array.IndexOf(args, "--settings");
        if (open >= 0 && open + 1 < args.Length) { ShowSettings(args[open + 1]); return; }
        // A double-clicked .nekoplugin (Shell registers the file type).
        int plugin = Array.IndexOf(args, "--install-plugin");
        if (plugin >= 0 && plugin + 1 < args.Length && File.Exists(args[plugin + 1]))
        {
            ShowSettings("plugins");
            _ = _settings?.InstallPluginFile(args[plugin + 1]);
            return;
        }
        if (args.Length > 0 && args[0].StartsWith("nekodrop:", StringComparison.OrdinalIgnoreCase))
        {
            HandleUri(new Uri(args[0]));
            return;
        }
        var files = args.SkipWhile(a => a != "--send").Skip(1)
            .Select(a => a.Trim())
            .Where(a => File.Exists(a) || Directory.Exists(a) || SendRules.IsSendableUrl(a))
            .ToList();
        if (files.Count > 0)
        {
            // A new right-click send replaces what was queued, except that Explorer
            // starts one process per selected item for classic verbs: those arrive
            // within moments of each other and add up.
            if (DateTime.UtcNow - _lastSend > TimeSpan.FromSeconds(2)) Model.Files.Clear();
            _lastSend = DateTime.UtcNow;
            foreach (var f in files) if (!Model.Files.Contains(f)) Model.Files.Add(f);
            if (Settings.FinderLook) ShowFinder(); else ShowSendWindow();
            ScheduleSendWindowDefaultAutoSend();
        }
        else if (args.Contains("--send")) { if (Settings.FinderLook) ShowFinder(); else ShowSendWindow(); }
        else if (!(fromStart && args.Contains("--background"))) ShowWindow();
    }

    void HandleUri(Uri uri)
    {
        var q = System.Web.HttpUtility.ParseQueryString(uri.Query);
        switch (uri.AbsolutePath.ToLowerInvariant())
        {
            case "answer":
                var id = q["id"] ?? "";
                var accept = q["accept"] == "1";
                if (accept && q["always"] == "1" && !Protocols.IsUntrustedRequest(id) && _requests.TryGetValue(id, out var req))
                {
                    var key = $"{req.Sender}|{req.Model}";
                    if (!Settings.AlwaysAccept.Contains(key))
                    {
                        Settings.AlwaysAccept.Add(key);
                        Settings.Save();
                    }
                }
                Answer(id, accept);
                break;
            case "update":
                _ = InstallUpdate();
                break;
            case "folder":
            {
                var path = q["path"];
                if (!string.IsNullOrEmpty(path) && Directory.Exists(path) && IsAllowedFolderPath(path))
                    Process.Start("explorer.exe", $"\"{path}\"");
                else if (!string.IsNullOrEmpty(path))
                    EngineLog("ui: refused folder activation outside save folder/history");
                break;
            }
            case "copy":
            {
                var recId = q["id"];
                var batchId = q["batch"];
                var filePath = q["path"];
                bool ok;
                string label, error;
                if (!string.IsNullOrEmpty(batchId) && _recentBatches.TryGetValue(batchId, out var batchPaths))
                {
                    ok = MediaHelper.CopyToClipboard(batchPaths, null, out label, out error, preferText: true);
                }
                else if (!string.IsNullOrEmpty(recId) && Model.History.FirstOrDefault(r => r.Id == recId) is { } rec)
                {
                    ok = MediaHelper.CopyToClipboard(rec.Paths, rec.Url, out label, out error, preferText: rec.IsReceived);
                }
                else if (!string.IsNullOrEmpty(filePath) && MediaHelper.IsInsideFolder(filePath, Settings.SaveFolder))
                {
                    ok = MediaHelper.CopyToClipboard([filePath], null, out label, out error);
                }
                else
                {
                    EngineLog("ui: refused copy activation outside history/save folder");
                    break;
                }
                if (ok) Shell.CopiedToast(L.T("clip.copiedTitle"), L.F("clip.copied", label));
                else Shell.CopiedToast(L.T("clip.failedTitle"), error);
                break;
            }
            case "openurl":
            {
                var recId = q["id"];
                if (!string.IsNullOrEmpty(recId) && Model.History.FirstOrDefault(r => r.Id == recId) is { IsLink: true } rec)
                    MediaHelper.OpenUrl(rec.Url);
                break;
            }
            case "history":
                ShowHistory();
                break;
            default:
                ShowWindow();
                break;
        }
    }

    bool IsAllowedFolderPath(string path)
    {
        if (MediaHelper.IsInsideFolder(path, Settings.SaveFolder)) return true;
        foreach (var rec in Model.History)
            foreach (var p in rec.Paths)
                if (Path.GetDirectoryName(p) is { Length: > 0 } dir && MediaHelper.IsInsideFolder(path, dir))
                    return true;
        return false;
    }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        try { if (_tray is not null) { _tray.Visible = false; _tray.Dispose(); _tray = null; } } catch (Exception) { }
        base.OnSessionEnding(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { if (_tray is not null) { _tray.Visible = false; _tray.Dispose(); _tray = null; } } catch (Exception) { }
        base.OnExit(e);
    }
}

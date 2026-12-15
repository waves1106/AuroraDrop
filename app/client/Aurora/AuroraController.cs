// SPDX-License-Identifier: GPL-2.0-only
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Forms=System.Windows.Forms;
using Microsoft.Win32;
namespace NekoDrop.Aurora;

public sealed class AuroraController : IDisposable
{
    public AuroraOptions Options { get; }
    public AuroraCoreAdapter Adapter { get; }=new();
    public AuroraResonance Resonance { get; }
    public UiPhase Ui { get; private set; }=UiPhase.Hidden;
    readonly Action<string,bool>? _answer;
    readonly Action<Device>? _send;
    readonly Action? _openSend;
    readonly Action<string>? _cancel;
    readonly ObservableCollection<string> _files;
    readonly ObservableCollection<Device> _devices;
    readonly System.Windows.Threading.Dispatcher _dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
    internal bool IsolatedEvidence { get; init; }
    internal int SurfaceCreates { get; private set; }
    internal int SurfaceReuses { get; private set; }
    readonly bool _preview;
    readonly List<AuroraRender> _surfaces=[];
    readonly List<AuroraRender> _idleSurfaces=[];
    bool _teardown;
    internal int RetainedSurfaces=>_idleSurfaces.Count;
    readonly List<Hotkey> _keys=[];
    Window? _panel;
    StackPanel? _body;
    AuroraNative.MouseObserver? _mouse;
    AuroraTask? _current;
    long _click;
    int _clickX,_clickY;
    bool _orb,_forceShow;
    Border? _glass;
    TextBlock? _titleText,_summaryText,_detailText;
    ProgressBar? _progress;
    string? _renderedTask,_selectedDevice;
    TaskPhase? _renderedPhase;
    int _generation;
    bool _panelOrb,_dismissing,_picking,_disposed;
    readonly System.Windows.Threading.DispatcherTimer _health=new(){Interval=TimeSpan.FromSeconds(2)};
    readonly Queue<long> _faults=new();
    readonly Dictionary<AuroraRender,(long Frames,long ChangedAt)> _surfaceHealth=new();
    public bool RuntimeAvailable { get; private set; }=true;
    public string RuntimeStatus { get; private set; }="视觉引擎就绪";
    internal void InjectRenderFailure(int code){foreach(var r in _surfaces)r.InjectFailure(code);}
    public event Action<string>? FaultLogged;
    void LogFault(Exception e,string context) {
        var text=$"{DateTimeOffset.Now:O} {context}; ui={Ui}; picking={_picking}; surfaces={_surfaces.Count}; enabled={Options.Enabled}\n{e}";
        System.Diagnostics.Trace.WriteLine(text);FaultLogged?.Invoke(text);
        if(IsolatedEvidence)return;
        try {var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AuroraDrop","Logs");Directory.CreateDirectory(dir);File.AppendAllText(Path.Combine(dir,"visual-"+DateTime.Now.ToString("yyyyMMdd")+".log"),text+Environment.NewLine);}catch(Exception loggingError){System.Diagnostics.Trace.WriteLine(loggingError);}
    }
    void RenderFault(Exception e) {
        if(_disposed)return;LogFault(e,"render fault");
        var task=_current;var orb=_orb;var now=Environment.TickCount64;
        while(_faults.Count>0&&now-_faults.Peek()>300000)_faults.Dequeue();
        _faults.Enqueue(now);RuntimeAvailable=false;RuntimeStatus="视觉引擎故障，已切换经典界面";
        ReleasePresentation();PresentationChanged?.Invoke();
        if(_faults.Count>3)return;
        var ticket=_generation;
        var retry=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(Math.Pow(2,_faults.Count-1))};
        retry.Tick+=(_,_)=>{retry.Stop();if(_disposed||ticket!=_generation||!Options.Enabled)return;
            RuntimeAvailable=true;try{if(task is not null){task.Hidden=false;Changed(task);}else if(orb)ShowSend(false);RuntimeStatus="视觉引擎已恢复";PresentationChanged?.Invoke();}catch(Exception fault){RenderFault(fault);}};retry.Start();
    }
    public void ResetVisualEngine(){ReleasePresentation();_faults.Clear();RuntimeAvailable=true;RuntimeStatus="视觉引擎已手动重置";PresentationChanged?.Invoke();}
    void CheckHealth(){
        if(_disposed||!Options.Enabled||_picking||_dismissing||_panel?.IsVisible!=true||_surfaces.Count==0||_surfaces.All(s=>s.AwaitingActivation||s.Fade<=0)){_surfaceHealth.Clear();return;}
        try{foreach(var surface in _surfaces){if(surface.AwaitingActivation||surface.Fade<=0)continue;var now=Environment.TickCount64;var frames=surface.Frames;if(!_surfaceHealth.TryGetValue(surface,out var previous)||frames!=previous.Frames)_surfaceHealth[surface]=(frames,now);else if(now-previous.ChangedAt>15000)throw new TimeoutException("No presented frames for 15 seconds while visible at "+surface.Bounds);if(now-surface.LastSettingsUpdateAt>15000)throw new TimeoutException("Renderer settings timer stopped at "+surface.Bounds);}}
        catch(Exception e){RenderFault(e);}
    }
    // The GPU orb has its own bright palette. The receiving surface follows
    // the application independently of the system colour scheme.
    bool DarkPanel => !_panelOrb && Theme.Dark;
    SolidColorBrush Ink => new(DarkPanel ? Color.FromRgb(244,244,245) : Color.FromRgb(29,30,34));
    static SolidColorBrush Muted => new(Color.FromRgb(98,108,130));

    public long FrameCount => _surfaces.Sum(w => w.Frames);
    public double[] FrameTimes => _surfaces.SelectMany(w => w.FrameTimes).ToArray();
    public void Capture(string directory)
    {
        Directory.CreateDirectory(directory);
        var i=0;
        foreach(var surface in _surfaces)surface.Capture(Path.Combine(directory,$"aurora-{i++}.png"));
        foreach(var w in _panel is null ? Array.Empty<Window>() : new[]{_panel})
        {
            var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(w.ActualWidth),(int)Math.Ceiling(w.ActualHeight),96,96,PixelFormats.Pbgra32);
            bitmap.Render(w);
            var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
            using var output=File.Create(Path.Combine(directory,$"aurora-{i++}.png"));png.Save(output);
        }
    }
    public System.Drawing.Rectangle? PreviewBounds { get; set; }
    public System.Drawing.Rectangle[] SurfaceBounds=>_surfaces.Select(r=>r.Bounds).ToArray();
    public AuroraRender.NativeMetrics[] RenderMetrics => _surfaces.Select(s=>s.Metrics).ToArray();
    public void Raise(){foreach(var r in _surfaces)r.Raise();if(_panel is not null)AuroraNative.Raise(_panel);}
    public string ShortcutError { get; private set; }="";
    public event Action? PresentationChanged;
    public void ApplyPresentation()
    {
        Resonance.ApplyOptions();
        if(!Options.Enabled || (_current is {} active && (active.Receive?!Options.ReceiveAnimation:!Options.SendAnimation)) || (_orb&&!Options.SendAnimation))Hide();
        PresentationChanged?.Invoke();
        if(Options.Enabled&&Options.ReceiveAnimation&&_panel?.IsVisible!=true && Adapter.Tasks.Values.FirstOrDefault(t=>t.Receive&&t.Phase==TaskPhase.IncomingRequest&&!t.Answered) is {} pending){pending.Hidden=false;Changed(pending);}
    }
    public void StartSend(string id,string peer,IEnumerable<string> files)
    {
        if (_disposed) return;
        if (!_dispatcher.CheckAccess()) { var snapshot=files.ToArray(); _dispatcher.BeginInvoke(()=>StartSend(id,peer,snapshot)); return; }
        try { Adapter.StartSend(id,peer,files); }
        catch(Exception e) { RenderFault(e); }
    }
    public AuroraController(AuroraOptions options,ObservableCollection<string> files,ObservableCollection<Device> devices,Action<string,bool>? answer=null,Action<Device>? send=null,Action<string>? cancel=null,bool preview=false,Action? openSend=null)
    {
        _openSend=openSend;Options=options;_files=files;_devices=devices;_answer=answer;_send=send;_cancel=cancel;_preview=preview;Resonance=new(options);
        _health.Tick+=(_,_)=>CheckHealth();_health.Start();
        Adapter.Changed+=Changed;
        Adapter.Completed+=OnCompleted;
        _devices.CollectionChanged+=DevicesChanged;
        SystemEvents.DisplaySettingsChanged+=DisplayChanged;
        SystemEvents.SessionSwitch+=SessionChanged;
        SystemEvents.PowerModeChanged+=PowerChanged;
    }
    void OnCompleted(AuroraTask t) { if (!_disposed) Resonance.Completion(t.Id,timeline=>{t.CompletionFeedback=timeline;if(!_disposed&&_current?.Id==t.Id&&!t.Hidden){if(_surfaces.Any(r=>r.AwaitingActivation))Activate(timeline,false);foreach(var r in _surfaces){r.SuppressBurst=!Options.Symphony.CompletionBurst;r.Symphony=timeline;}}},t.CompletedAt); }
    public bool RegisterKeys(string classic)
    {
        ShortcutError="";
        if(!Options.Enabled){foreach(var key in _keys)key.Dispose();_keys.Clear();return true;}
        (string key,Action action)[] bindings=[(Options.SendKey,()=>{if(_openSend is not null)_openSend();else ShowSend();}),(Options.AcceptKey,()=>Answer(true)),(Options.RejectKey,()=>Answer(false)),(Options.HideKey,HideAnimated),(Options.RestoreKey,Restore)];
        var parsed=new HashSet<(uint,System.Windows.Input.Key)>();
        if(Hotkey.TryParse(classic,out var cm,out var ck))parsed.Add((cm,ck));
        var proposed=new List<(Hotkey Registration,Action Action)>();var acquired=new List<Hotkey>();
        foreach(var (combo,action) in bindings){
            if(string.IsNullOrWhiteSpace(combo))continue;
            if(!Hotkey.TryParse(combo,out var mods,out var key)||!parsed.Add((mods,key))){ShortcutError="快捷键无效或重复："+combo;break;}
            var registration=_keys.FirstOrDefault(k=>k.IsRegistered&&Hotkey.TryParse(k.Combo,out var m,out var main)&&m==mods&&main==key);
            if(registration is null){registration=Hotkey.Register(combo,action);if(registration is null){ShortcutError="Windows 无法注册快捷键："+combo;break;}acquired.Add(registration);}
            proposed.Add((registration,action));
        }
        if(ShortcutError.Length>0){foreach(var k in acquired)k.Dispose();return false;}
        foreach(var old in _keys)if(!proposed.Any(p=>p.Registration==old))old.Dispose();
        _keys.Clear();foreach(var p in proposed){p.Registration.Rebind(p.Action);_keys.Add(p.Registration);}return true;
    }

    void DevicesChanged(object? sender,System.Collections.Specialized.NotifyCollectionChangedEventArgs e){if(Ui==UiPhase.SendReady)ShowSend();}
    void DisplayChanged(object? s,EventArgs e)=>Application.Current.Dispatcher.BeginInvoke(()=>{if(_disposed||_picking)return;var t=_current;var orb=_orb;Hide();if(t is not null){t.Hidden=false;Changed(t);}else if(orb)ShowSend(false);});
    void SessionChanged(object sender,SessionSwitchEventArgs e){if(e.Reason==SessionSwitchReason.SessionLock)Application.Current.Dispatcher.BeginInvoke(()=>{if(!_disposed)Hide();});}
    void PowerChanged(object sender,PowerModeChangedEventArgs e){if(e.Mode==PowerModes.Suspend)Application.Current.Dispatcher.BeginInvoke(()=>{if(!_disposed)Hide();});}
    public void Feed(System.Text.Json.Nodes.JsonObject o,bool auto=false)
    {
        if (_disposed) return;
        if (!_dispatcher.CheckAccess()) { var copy=o.DeepClone().AsObject(); _dispatcher.BeginInvoke(()=>Feed(copy,auto)); return; }
        try { Adapter.Feed(o,auto); }
        catch(Exception e){ RenderFault(e); }
    }
    void Changed(AuroraTask t)
    {
        if(_disposed || !RuntimeAvailable || !Options.Enabled || (t.Receive?!Options.ReceiveAnimation:!Options.SendAnimation))return;
        if(t.Hidden && t.Phase==TaskPhase.Completed && Options.NotifyHiddenCompletion)t.Hidden=false;
        if(t.Hidden)return;
        if(_picking)return;
        if(!_forceShow&&Options.FullScreenPolicy=="Hide"&&AuroraNative.FullScreenApp(ActiveBounds())){t.Hidden=true;return;}
        if(_current is { Terminal:false, Hidden:false } current && current.Id!=t.Id)return;
        Revive();_current=t;_orb=!t.Receive;
        if(t.Receive&&t.Phase==TaskPhase.Rejected){Dismiss(ShowNext);return;}
        var arrival=t.Receive&&t.RequestSeen&&(t.Phase is TaskPhase.IncomingRequest or TaskPhase.Preparing)&&!t.EntryPresented;
        EnsureWindows(!t.Receive,arrival);
        if(_renderedTask!=t.Id&&t.Phase!=TaskPhase.Completed)foreach(var r in _surfaces){r.Symphony=null;r.SuppressBurst=false;}
        if(arrival){
            t.EntryPresented=true;
            Resonance.Arrival("receive:"+t.Id,false,timeline=>{if(_current?.Id==t.Id&&!t.Hidden)Activate(timeline,false);});
        }
        Ui=t.Receive ? t.Phase switch {TaskPhase.IncomingRequest=>UiPhase.ReceiveRequest,TaskPhase.Completed=>UiPhase.ReceiveCompleted,_=>UiPhase.ReceiveProgress}
                     : t.Phase switch {TaskPhase.AwaitingAcceptance=>UiPhase.SendWaiting,TaskPhase.Completed=>UiPhase.SendCompleted,_=>UiPhase.SendExpanding};
        foreach(var r in _surfaces){r.Orb=!t.Receive;r.Expanding=!t.Receive&&(t.Phase==TaskPhase.Transferring||(t.Terminal&&r.Expanding));r.Hollow=!t.Receive;r.Completed=t.Phase==TaskPhase.Completed;r.Transferring=t.Phase==TaskPhase.Transferring;r.Fade=t.Terminal ? .65 : 1;}
        if(t.Phase==TaskPhase.Completed&&Options.Symphony.CompletionBurst&&t.CompletionFeedback is {} feedback&&feedback.Position<feedback.End)foreach(var r in _surfaces)r.Symphony=feedback;
        if(_renderedTask!=t.Id || _renderedPhase!=t.Phase)
        {
            _renderedTask=t.Id;_renderedPhase=t.Phase;
            _body!.Children.Clear();
            var heading = t.Receive ? (L.Code == "en" ? "Incoming" : "接收") : (L.Code == "en" ? "Sending" : "发送");
            var preview = _preview ? (L.Code == "en" ? "   ·   Preview" : "   ·   模拟环境") : "";
            Text($"AuroraDrop   /   {heading}{preview}", 12, .84, true);
            _titleText=Text(t.Peer.Length>0?t.Peer:(L.Code=="en"?"Unknown device":"设备信息未提供"),21,1,true);
            _summaryText=Text(t.Summary,13,.86);
            _detailText=Text(DisplayDetail(t),13,.88);
            if(t.Phase==TaskPhase.IncomingRequest)
            {
                var row=ActionRow();AddButton(row,(L.Code=="en"?"Decline":"拒绝"),()=>Answer(false),false);AddButton(row,(L.Code=="en"?"Accept":"接受"),()=>Answer(true),true);
            }
            else if(t.Terminal)Button((L.Code=="en"?"Done":"完成"),()=>Dismiss(ShowNext),true);
            else
            {
                _progress=new ProgressBar{Height=5,Margin=new Thickness(0,8,0,8),IsIndeterminate=t.Total<=0,Maximum=1,Foreground=new SolidColorBrush(DarkPanel ? Color.FromRgb(128,205,255) : Color.FromRgb(41,89,194)),Background=new SolidColorBrush(Color.FromArgb(35,114,126,180)),BorderThickness=new Thickness(0)};
                _body.Children.Add(_progress);
                var row=ActionRow();AddButton(row,(L.Code=="en"?"Hide":"后台传输"),HideAnimated,false);
                AddButton(row,(L.Code=="en"?"Cancel":"取消任务"),()=>{if(_panel is not null&&MessageBox.Show(_panel,(L.Code=="en"?"Cancel this transfer? Hiding the window keeps it running.":"确定取消此文件传输？隐藏界面会继续传输。"),"AuroraDrop",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes)_cancel?.Invoke(t.Id);},false);
            }
            var others=Adapter.Tasks.Values.Count(x=>!x.Terminal&&x.Id!=t.Id);
            if(others>0)Button(L.Code=="en"?$"{others} more":$"其他 {others} 项任务",()=>{t.Hidden=true;Hide();ShowNext();});
            if (t.Receive)
            {
                _body.Measure(new Size(392, double.PositiveInfinity));
                var baseline = t.Phase == TaskPhase.IncomingRequest ? 252 : t.Terminal ? 236 : 280;
                AnimateHeight(Math.Max(baseline, _body.DesiredSize.Height + 40));
            }
            _body.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.3,1,TimeSpan.FromSeconds(.28)));
        }
        if(_summaryText is not null)_summaryText.Text=t.Summary;
        if(_detailText is not null)_detailText.Text=DisplayDetail(t);
        if(_progress is not null){_progress.IsIndeterminate=t.Total<=0;_progress.Value=t.Total>0?Math.Clamp(t.Done/t.Total,0,1):0;}
    }
    void AnimateHeight(double target)
    {
        if(_panel is null)return;
        _panel.BeginAnimation(FrameworkElement.HeightProperty,new DoubleAnimation(_panel.ActualHeight,target,TimeSpan.FromSeconds(.4)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
    }
    void Revive()
    {
        if(!_dismissing)return;_generation++;_dismissing=false;
        if(_panel is not null){_panel.BeginAnimation(UIElement.OpacityProperty,null);_panel.Opacity=1;_panel.RenderTransform=null;}
        foreach(var r in _surfaces)r.Fade=1;
    }
    string DisplayDetail(AuroraTask t) =>
        IsolatedEvidence && t.Phase == TaskPhase.Completed && t.Folder.Length > 0
            ? t.Detail.Replace(t.Folder, System.IO.Path.GetFileName(t.Folder)) : t.Detail;

    public bool DismissCompleted(){if(_current?.Terminal!=true)return false;Dismiss(ShowNext);return true;}
    public long InteractiveWindowHandle=>_panel is null?0:new System.Windows.Interop.WindowInteropHelper(_panel).Handle.ToInt64();
    public uint InteractiveWindowDpi=>_panel is null?0:AuroraNative.Dpi(_panel);
    public System.Drawing.Rectangle InteractiveBounds=>_panel is null?System.Drawing.Rectangle.Empty:AuroraNative.Bounds(_panel);
    void Dismiss(Action? after=null)
    {
        if(_dismissing)return;
        if(_panel is null){Hide();after?.Invoke();return;}
        var departure=Math.Clamp(Options.IntelligenceGlow.DissolveSeconds,.15,2);
        if(_current is {} t)t.Hidden=true;
        _dismissing=true;Ui=UiPhase.Dismissing;var generation=_generation;
        _panel.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(_panel.Opacity,0,TimeSpan.FromSeconds(departure)));
        var motion=new TranslateTransform();_panel.RenderTransform=motion;
        motion.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(0,-14,TimeSpan.FromSeconds(departure)));
        foreach(var r in _surfaces)r.Fade=0;
        var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(departure+.05)};
        timer.Tick+=(_,_)=>{timer.Stop();if(generation==_generation){Hide();after?.Invoke();}};timer.Start();
    }
    void ShowNext(){var next=Adapter.Tasks.Values.FirstOrDefault(x=>!x.Terminal&&!x.Hidden);if(next is not null)Changed(next);}
    public void Answer(bool accept)
    {
        if(_disposed || _current is not {} t || !Adapter.Answer(t.Id,accept))return;
        _answer?.Invoke(t.Id,accept);
    }
    System.Drawing.Rectangle ActiveBounds()
    {
        if(_preview&&PreviewBounds is {} previewBounds)return previewBounds;
        var screen=Options.Monitor=="Primary" ? Forms.Screen.PrimaryScreen! : Forms.Screen.FromPoint(Forms.Cursor.Position);
        return screen.Bounds;
    }
    void Activate(SymphonyTimeline timeline,bool burst){
        if(_panel is null||_dismissing)return;
        foreach(var surface in _surfaces){surface.ActivateAt(timeline.Anchor);if(burst&&Options.Symphony.SendEntranceBurst)surface.Symphony=timeline;}
        _panel.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromSeconds(.4)));
        if(_glass is not null){var transform=new TranslateTransform(0,_panelOrb?10:-22);_glass.RenderTransform=transform;transform.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(_panelOrb?10:-22,0,TimeSpan.FromSeconds(.5)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});}
    }
    void EnsureWindows(bool orb,bool holdActivation=false)
    {
        _generation++;
        var bounds=ActiveBounds();
        if(_surfaces.Count==0){
            var screens=(Options.Monitor=="All"?Forms.Screen.AllScreens.Select(x=>x.Bounds):new[]{bounds}).ToArray();
            var connectedBounds=Forms.Screen.AllScreens.Select(screen=>screen.Bounds).Append(bounds).ToArray();
            foreach(var obsolete in _idleSurfaces.Where(r=>!connectedBounds.Contains(r.Bounds)).ToArray()){obsolete.Dispose();_idleSurfaces.Remove(obsolete);}
            foreach(var b in screens){
                var surface=_idleSurfaces.FirstOrDefault(r=>r.Bounds==b);
                if(surface is not null){_idleSurfaces.Remove(surface);SurfaceReuses++;}else {surface=new AuroraRender(Options);SurfaceCreates++;}
                surface.Orb=orb;surface.Expanding=false;surface.Hollow=false;surface.Completed=false;surface.Transferring=false;surface.SuppressBurst=false;surface.Fade=holdActivation?0:1;surface.AwaitingActivation=holdActivation;
                surface.Failed+=RenderFault;_surfaces.Add(surface);surface.Show(b);
            }
        }
        if(_panel is not null){
            var previousOrb = _panelOrb;
            if (previousOrb != orb) StylePanel(orb);
            _panel.BeginAnimation(UIElement.OpacityProperty,null);_panel.RenderTransform=null;_panel.Opacity=holdActivation?0:1;_panel.Show();
            if(!orb && previousOrb){_panel.Width=430;_panel.BeginAnimation(FrameworkElement.HeightProperty,null);_panel.Height=252;}
            PositionPanel(orb,bounds);if(!IsolatedEvidence)_mouse??=new AuroraNative.MouseObserver(ClickAround);return;
        }
        _body=new StackPanel{Margin=new Thickness(23),VerticalAlignment=VerticalAlignment.Center};
        _glass=new Border{CornerRadius=new CornerRadius(16),Child=_body,Margin=new Thickness(18)};
        _panel=new Window{Title="AuroraDrop",Width=430,Height=252,Opacity=holdActivation?0:1,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false,ShowActivated=false,Topmost=true,ResizeMode=ResizeMode.NoResize,Content=_glass,Foreground=Ink,FontFamily=new FontFamily("Segoe UI Variable Text"),UseLayoutRounding=true};
        StylePanel(orb);_panel.Show();
        PositionPanel(orb,bounds);
        if(!holdActivation)_panel.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromSeconds(.4)));
        var transform=new TranslateTransform(0,orb?10:-22);_glass.RenderTransform=transform;
        transform.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(orb?10:-22,0,TimeSpan.FromSeconds(.5)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
        if(!IsolatedEvidence)_mouse=new AuroraNative.MouseObserver(ClickAround);
    }
    void StylePanel(bool orb)
    {
        if(_glass is null||_panel is null)return;_panelOrb=orb;
        var alpha = GlassLens.Opaque ? (byte)255 : (byte)248;
        var surface = new LinearGradientBrush(
            DarkPanel ? Color.FromArgb(alpha, 40, 41, 44) : Color.FromArgb(alpha, 252, 254, 255),
            DarkPanel ? Color.FromArgb(alpha, 29, 30, 32) : Color.FromArgb(alpha, 246, 246, 247), 60);
        _glass.Background = orb ? null : surface;
        _glass.BorderBrush = orb ? null : new LinearGradientBrush(
            Color.FromArgb(85, 181, 185, 195), Color.FromArgb(45, 105, 110, 120), 32);
        _glass.BorderThickness=new Thickness(orb?0:.8);
        _glass.Effect=orb?null:new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=26,ShadowDepth=6,Opacity=.16,Color=Color.FromRgb(33,42,65)};
    }
    void PositionPanel(bool orb,System.Drawing.Rectangle bounds)
    {
        if(_panel is null)return;
        AuroraNative.PositionPanel(_panel,bounds,orb);
    }
    void ClickAround(int x,int y)
    {
        if(_panel is null||_picking)return;
        var rect=AuroraNative.Bounds(_panel);
        if(rect.Contains(x,y))return;
        var now=Environment.TickCount64;
        if(_current?.Terminal==true && Options.ClickDismiss){Dismiss(ShowNext);return;}
        if(Options.DoubleClickHide && now-_click<=AuroraNative.GetDoubleClickTime() && Math.Abs(x-_clickX)<5 && Math.Abs(y-_clickY)<5)HideAnimated();
        _click=now;_clickX=x;_clickY=y;
    }
    TextBlock Text(string text,double size,double opacity=1,bool semibold=false)
    {
        var block=new TextBlock{Text=text,FontSize=size,Foreground=Ink,Opacity=opacity,Margin=new Thickness(0,0,0,8),TextWrapping=TextWrapping.Wrap,MaxHeight=64,TextTrimming=TextTrimming.CharacterEllipsis,FontWeight=semibold?FontWeights.SemiBold:FontWeights.Normal};
        _body!.Children.Add(block);return block;
    }
    StackPanel ActionRow()
    {
        var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,8,0,0)};_body!.Children.Add(row);return row;
    }
    Button MakeButton(string text,Action action,bool primary=false)
    {
        var b=new Button{Content=text,MinHeight=34,Margin=new Thickness(4,3,0,0),Padding=new Thickness(19,7,19,7),Foreground=primary?Brushes.White:Ink,Background=new SolidColorBrush(primary?Color.FromRgb(45,85,189):DarkPanel?Color.FromRgb(60,61,65):Color.FromRgb(231,232,235)),BorderThickness=new Thickness(0),Cursor=System.Windows.Input.Cursors.Hand,FontSize=12,FontWeight=FontWeights.Medium};
        System.Windows.Automation.AutomationProperties.SetName(b, text);
        b.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Background='{TemplateBinding Background}' CornerRadius='7' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border></ControlTemplate>");
        b.MouseEnter+=(_,_)=>b.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(1,.80,TimeSpan.FromSeconds(.12)));
        b.MouseLeave+=(_,_)=>b.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.80,1,TimeSpan.FromSeconds(.12)));
        b.Click+=(_,_)=>action();return b;
    }
    void AddButton(Panel parent,string text,Action action,bool primary=false)=>parent.Children.Add(MakeButton(text,action,primary));
    void Button(string text,Action action,bool primary=false)=>AddButton(_body!,text,action,primary);
    public void ShowSend(bool signalEntrance=true)
    {
        if(_picking||!RuntimeAvailable||_disposed)return;
        try { ShowSendCore(signalEntrance); } catch(Exception e){RenderFault(e);}
    }
    void ShowSendCore(bool signalEntrance)
    {
        if(_current is {Terminal:false,Hidden:false}){Raise();return;}
        var entering=_current is {Terminal:true}||!_orb||_panel?.IsVisible!=true;
        Revive();
        if(entering){Hide();_current=null;_orb=true;EnsureWindows(true,signalEntrance);}
        _renderedTask=null;_renderedPhase=null;
        Ui=_files.Count==0?UiPhase.SendOrb:UiPhase.SendReady;
        if(entering&&signalEntrance)Resonance.Arrival("send:"+Guid.NewGuid().ToString("N"),true,timeline=>{if(_orb&&_panel is not null&&_current is null)Activate(timeline,true);});
        foreach(var r in _surfaces){r.Orb=true;r.Expanding=false;r.Hollow=_files.Count>0;r.Fade=1;}
        if(_panel!.Content is Grid previous){previous.Children.Remove(_glass!);_panel.Content=_glass;}_panel.Background=Brushes.Transparent;
        _body!.Children.Clear();
        var dpi=VisualTreeHelper.GetDpi(_panel!);var diameter=Options.Spectral.OrbRadius*2/dpi.DpiScaleX;
        _panel!.BeginAnimation(FrameworkElement.HeightProperty,null);
        _panel.Width=_files.Count==0?Math.Max(300,diameter+30):Math.Max(370,diameter*1.65-16);
        _panel.Height=_panel.Width;
        PositionPanel(true,ActiveBounds());
        if(_files.Count==0)
        {
            var circle=new System.Windows.Shapes.Ellipse{Width=diameter*(1+Options.Spectral.OrbDeformation*2),Height=diameter*(1+Options.Spectral.OrbDeformation*2),Fill=new SolidColorBrush(Color.FromArgb(1,0,0,0)),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            var layer=new Grid();_panel.Content=null;layer.Children.Add(circle);layer.Children.Add(_glass!);_panel.Content=layer;_panel.Background=null;
            layer.MouseLeftButtonUp+=(_,e)=>{if(_picking||Ui!=UiPhase.SendOrb)return;DependencyObject? node=e.OriginalSource as DependencyObject;while(node is not null&&node!=layer){if(node is Button)return;node=VisualTreeHelper.GetParent(node);}e.Handled=true;Pick();};
            var hit=MakeButton("↗",Pick);hit.FontSize=42;hit.Height=100;hit.Background=Brushes.Transparent;
            _body.Children.Add(hit);
            var title=Text((L.Code=="en"?"Tap to share":"轻触，开始投送"),17,.95,true);title.TextAlignment=TextAlignment.Center;
            var hint=Text(_preview?(L.Code=="en"?"Preview · Native file picker":"模拟环境 · 原生文件选择器"):"AuroraDrop",10,.65);hint.TextAlignment=TextAlignment.Center;
            var row=ActionRow();row.HorizontalAlignment=HorizontalAlignment.Center;AddButton(row,(L.Code=="en"?"Hide":"收起"),HideAnimated);return;
        }
        Text(_preview?(L.Code=="en"?"Preview  /  Send":"模拟环境  /  待发送"):(L.Code=="en"?"AURORADROP  /  SEND":"AURORADROP  /  待发送"),10,.65);
        Text(L.Code=="en"?$"{_files.Count} files":$"{_files.Count} 个文件",22,1,true);
        var fileRows=new StackPanel();
        foreach(var path in _files)
        {
            var row=new DockPanel{Margin=new Thickness(0,0,0,3)};
            var remove=MakeButton("×",()=>{_files.Remove(path);ShowSend();});remove.MinHeight=22;remove.Padding=new Thickness(7,0,7,0);DockPanel.SetDock(remove,Dock.Right);row.Children.Add(remove);
            row.Children.Add(new TextBlock{Text=Path.GetFileName(path),FontSize=11,Foreground=Ink,TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center});fileRows.Children.Add(row);
        }
        _body.Children.Add(new ScrollViewer{Content=fileRows,MaxHeight=66,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        Text(AuroraTask.Size(_files.Sum(f=>{try{return(double)new FileInfo(f).Length;}catch(Exception){return 0;}})),10,.65);
        if(_devices.Count==1)_selectedDevice=_devices[0].Id;
        if(!_devices.Any(d=>d.Id==_selectedDevice))_selectedDevice=null;
        Text(_devices.Count==0?(L.Code=="en"?"Waiting for nearby devices…":"正在等待附近设备…"):(L.Code=="en"?"Send to":"投送至"),11,.7);
        var targets=new StackPanel();
        foreach(var device in _devices)
        {
            var d=device;var choice=MakeButton((_selectedDevice==d.Id?"●  ":"○  ")+d.Name,()=>{_selectedDevice=d.Id;ShowSend();});choice.HorizontalContentAlignment=HorizontalAlignment.Left;choice.FontSize=11;choice.Padding=new Thickness(12,4,12,4);choice.MinHeight=28;targets.Children.Add(choice);
        }
        _body.Children.Add(new ScrollViewer{Content=targets,MaxHeight=64,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        var actions=ActionRow();AddButton(actions,(L.Code=="en"?"Add":"添加"),Pick);AddButton(actions,(L.Code=="en"?"Close":"关闭"),HideAnimated);
        var send=MakeButton((L.Code=="en"?"Send":"发送"),()=>{if(_devices.FirstOrDefault(d=>d.Id==_selectedDevice) is {Busy:false} d)_send?.Invoke(d);},true);
        send.IsEnabled=_selectedDevice is not null;actions.Children.Add(send);
    }
    void Pick()
    {
        if(_picking||_panel is null||_disposed)return;
        _panel.Dispatcher.VerifyAccess();
        if(System.Threading.Thread.CurrentThread.GetApartmentState()!=System.Threading.ApartmentState.STA)throw new InvalidOperationException("File picker requires STA");
        _picking=true;Ui=UiPhase.SendFileSelection;var owner=_panel;
        try {
            owner.Activate();AuroraNative.Raise(owner);
            var dialog=new OpenFileDialog {Multiselect=true,Title=(L.Code=="en"?"AuroraDrop · Choose files":"AuroraDrop · 选择待发送文件"),CheckFileExists=true};
            if(dialog.ShowDialog(owner)==true)foreach(var f in dialog.FileNames)if(!_files.Contains(f))_files.Add(f);
        }catch(Exception e){LogFault(e,"native picker");}
        finally{_picking=false;_click=0;if(!_disposed&&_panel==owner){
            var waiting=Adapter.Tasks.Values.FirstOrDefault(x=>x.Phase==TaskPhase.IncomingRequest&&!x.Hidden);
            if(waiting is null)ShowSend(false);else Changed(waiting);
            Raise();}}

    }
    public void HideAnimated(){if(!_picking)Dismiss();}
    public void Hide()
    {
        if(_current is {} t)t.Hidden=true;
        _mouse?.Dispose();_mouse=null;
        foreach(var w in _surfaces){w.Failed-=RenderFault;try{if(_teardown||_disposed)w.Dispose();else{w.Pause();_idleSurfaces.Add(w);}}catch(Exception e){LogFault(e,"release surface");}}_surfaces.Clear();_surfaceHealth.Clear();
        if(_teardown||_disposed){_panel?.Close();_panel=null;_body=null;_glass=null;}else{_panel?.Hide();_body?.Children.Clear();}_titleText=null;_summaryText=null;_detailText=null;_progress=null;_renderedTask=null;_renderedPhase=null;_generation++;_dismissing=false;Ui=UiPhase.Hidden;
    }
    void ReleasePresentation(){
        _teardown=true;try{Hide();foreach(var surface in _idleSurfaces)surface.Dispose();_idleSurfaces.Clear();}finally{_teardown=false;}
    }
    public void Restore()
    {
        var t=Adapter.Tasks.Values.LastOrDefault(x=>!x.Terminal)??Adapter.Tasks.Values.LastOrDefault();
        if(t is null){ShowSend(false);return;}
        RestoreTask(t);
    }

    internal bool ShowIncoming(string id)
    {
        if (_disposed || _picking || !RuntimeAvailable || !Options.Enabled || !Options.ReceiveAnimation ||
            !Adapter.Tasks.TryGetValue(id, out var task) || !task.Receive || task.Terminal) return false;
        RestoreTask(task);
        return true;
    }

    void RestoreTask(AuroraTask task)
    {
        task.Hidden = false;
        _current = null;
        _forceShow = true;
        try { Changed(task); }
        finally { _forceShow = false; }
    }
    public void Dispose()
    {
        if (_disposed) return;
        _disposed=true;_health.Stop();Adapter.Changed-=Changed;Adapter.Completed-=OnCompleted;ReleasePresentation();foreach(var k in _keys)k.Dispose();_keys.Clear();Resonance.Dispose();
        _devices.CollectionChanged-=DevicesChanged;SystemEvents.DisplaySettingsChanged-=DisplayChanged;SystemEvents.SessionSwitch-=SessionChanged;SystemEvents.PowerModeChanged-=PowerChanged;
    }
}

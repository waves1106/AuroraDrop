// SPDX-License-Identifier: GPL-2.0-only
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Runtime.InteropServices;
namespace NekoDrop.Aurora;

/// <summary>Explicit development entry before production mutex, Shell, IPC and radio initialization.</summary>
public static class SymphonyValidation
{
    [DllImport("user32.dll")] static extern void keybd_event(byte vk,byte scan,uint flags,UIntPtr extra);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint dx,uint dy,uint data,UIntPtr extra);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point point);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr handle,int command);
    static void InjectRecorderChord(){foreach(var k in new byte[]{0x11,0x12,0x10,0x86})keybd_event(k,0,0,UIntPtr.Zero);foreach(var k in new byte[]{0x86,0x10,0x12,0x11})keybd_event(k,0,2,UIntPtr.Zero);}
    static string Arg(string[] args,string key,string fallback=""){var i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:fallback;}
    public static int Tests(string[] args)
    {
        var output=Arg(args,"--output",Path.Combine(AppContext.BaseDirectory,"symphony-tests-"+DateTime.UtcNow.Ticks));Directory.CreateDirectory(output);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var checks=new List<string>();var failures=new List<string>();
        void Test(string name,Action body){try{body();checks.Add(name);}catch(Exception e){failures.Add(name+": "+e.Message);}}
        Test("receive activation is once across refresh, accept and progress",()=>{var a=new AuroraCoreAdapter();var n=0;a.Activated+=_=>n++;var ask=new JsonObject{["event"]="asked",["id"]="r"};a.Feed(ask);a.Feed(ask);a.Answer("r",true);a.Feed(ask);a.Feed(new(){["event"]="incoming",["id"]="r",["done"]=10,["total"]=10});if(n!=1||a.Tasks["r"].Phase!=TaskPhase.Transferring)throw new Exception("activation or phase");});
        Test("real send final state only, dedupe repeated sent",()=>{var a=new AuroraCoreAdapter();var n=0;a.Completed+=_=>n++;a.StartSend("s","fixture",[]);a.Feed(new(){["event"]="send",["id"]="s",["state"]="sending",["done"]=100,["total"]=100});if(n!=0)throw new Exception("byte count is not success");var sent=new JsonObject{["event"]="send",["id"]="s",["state"]="sent"};a.Feed(sent);a.Feed(sent);if(n!=1)throw new Exception("send completion dedupe");});
        Test("receive storage verification and failure exclusion",()=>{var a=new AuroraCoreAdapter();var n=0;a.Completed+=_=>n++;foreach(var state in new[]{"failed","declined","cancelled"}){a.StartSend(state,"fixture",[]);a.Feed(new(){["event"]="send",["id"]=state,["state"]=state});}a.Feed(new(){["event"]="asked",["id"]="missing"});a.Feed(new(){["event"]="stored",["id"]="missing",["folder"]=output,["names"]=new JsonArray("absent.txt")});if(n!=0)throw new Exception("false success");});
        Test("entrance has exactly one wave, default one second",()=>{var o=new AuroraOptions();var p=SymphonyTimeline.Create(o,true);if(p.Waves.Count!=1||p.Waves[0].Duration!=1||p.Kind!="Entrance")throw new Exception("entrance plan");});
        Test("completion has three independent measured pulses",()=>{var o=new AuroraOptions();var p=SymphonyTimeline.Create(o,false,new(){Duration=8.04,Sha256="9E926DE501F2C5CDABD38754B7A87BFF0973731E85641B739F8A877840E927FE"});if(p.Waves.Count!=3||p.Waves[1].Strength!=1||p.Waves[0].Strength!=.7||p.Waves[2].Strength!=.65)throw new Exception("default pulses");});
        Test("custom plans support 1-5 waves with bounded invalid values",()=>{var o=new AuroraOptions();o.Symphony.Count=99;o.Symphony.SyncMode="Custom";o.Symphony.CompletionSpeed=double.NaN;o.Symphony.Waves=[new(){Start=-1,Duration=double.NaN,Strength=99}];var p=SymphonyTimeline.Create(o,false);if(p.Waves.Count!=5||p.End>60||p.Waves.Any(w=>w.Start<0||!double.IsFinite(w.Duration)))throw new Exception("invalid custom plan");});
        Test("automatic sync handles short and long audio",()=>{foreach(var duration in new[]{.2,1.2,60.0}){var o=new AuroraOptions();o.Symphony.SyncMode="Auto";var p=SymphonyTimeline.Create(o,false,new(){Duration=duration,Rms=Enumerable.Range(0,(int)(duration*100)).Select(i=>Math.Abs(Math.Sin(i*.1))).ToArray()});if(p.Waves.Count!=3||p.End>60)throw new Exception("automatic plan");}});
        Test("all visual parameter ranges persist and clamp",()=>{var o=new AuroraOptions();foreach(var d in VisualParameters.All){d.Set(o,d.Min);if(d.Get(o)!=d.Min)throw new Exception(d.Path);d.Set(o,d.Max);if(d.Get(o)!=d.Max)throw new Exception(d.Path);d.Set(o,double.NaN);}VisualParameters.Validate(o);var path=Path.Combine(output,"roundtrip.json");o.Save(path);var r=AuroraOptions.Load(path);foreach(var d in VisualParameters.All)if(d.Get(o)!=d.Get(r))throw new Exception(d.Path);});
        Test("legacy UI config migration preserves values and adds defaults",()=>{var path=Path.Combine(output,"legacy.json");File.WriteAllText(path,"{\"Brightness\":0.72,\"Sound\":false,\"SendKey\":\"Ctrl+Alt+F9\"}");var o=AuroraOptions.Load(path);if(o.Brightness!=.72||o.Sound||!o.Symphony.SendEntranceBurst||o.SendKey!="Ctrl+Alt+F9")throw new Exception("migration");});
        Test("generated built-in paths migrate without changing mute, volume or enabled preference",()=>{var file=Path.Combine(output,"legacy-audio.json");var o=new AuroraOptions{Enabled=false,Sound=false,Volume=.23,SoundPath=Path.Combine(AppContext.BaseDirectory,"Sounds","Completion.wav")};o.Symphony.ArrivalPath=Path.Combine(AppContext.BaseDirectory,"Sounds","Arrival.wav");o.Save(file);var loaded=AuroraOptions.Load(file);if(loaded.Enabled||loaded.Sound||loaded.Volume!=.23||loaded.SoundPath!=AuroraOptions.DefaultSound||loaded.Symphony.ArrivalPath!=AuroraOptions.DefaultArrival)throw new Exception("audio default migration altered preferences");});
        Test("custom sound paths are retained across default migration",()=>{var file=Path.Combine(output,"custom-audio.json");var o=new AuroraOptions{SoundPath=Path.Combine(output,"user-chosen.mp3")};o.Symphony.ArrivalPath=Path.Combine(output,"user-arrival.mp3");o.Save(file);var loaded=AuroraOptions.Load(file);if(loaded.SoundPath!=o.SoundPath||loaded.Symphony.ArrivalPath!=o.Symphony.ArrivalPath)throw new Exception("custom path replaced");});
        Test("visual JSON import/export excludes communication fields",()=>{var o=new AuroraOptions();var path=Path.Combine(output,"visual.json");VisualParameters.Export(path,o);var r=VisualParameters.Import(path);if(r.IntelligenceGlow.Width!=64||File.ReadAllText(path).Contains("AppleId"))throw new Exception("scope");});
        Test("shortcut parser rejects reserved/invalid and canonicalizes modifiers",()=>{foreach(var s in new[]{"Win+L","Alt+Tab","Ctrl+Alt+Delete","A","Ctrl+LeftCtrl","Ctrl+99999"})if(Hotkey.TryParse(s,out _,out _))throw new Exception(s);if(Hotkey.FromKeys(ModifierKeys.Control|ModifierKeys.Windows,Key.F23)!="Ctrl+Win+F23")throw new Exception("capture");});
        Test("all five hotkeys switch transactionally and retain on external conflict",()=>{
            var o=new AuroraOptions{SendKey="Ctrl+Alt+Shift+F15",AcceptKey="Ctrl+Alt+Shift+F16",RejectKey="Ctrl+Alt+Shift+F17",HideKey="Ctrl+Alt+Shift+F18",RestoreKey="Ctrl+Alt+Shift+F19"};using var c=new AuroraController(o,[],[],preview:true);
            if(!c.RegisterKeys(Hotkey.Default))throw new Exception(c.ShortcutError);using var blocker=Hotkey.Register("Ctrl+Alt+Shift+F20",()=>{});if(blocker is null)throw new Exception("fixture occupied");o.SendKey="Ctrl+Alt+Shift+F20";if(c.RegisterKeys(Hotkey.Default))throw new Exception("conflict accepted");if(Hotkey.Register("Ctrl+Alt+Shift+F15",()=>{}) is {} leaked){leaked.Dispose();throw new Exception("old registration lost");}
        });
        Test("recorder cancellation, clear and modifier chords are draft only",()=>{var r=new ShortcutRecorder{Value="Ctrl+F11"};var n=0;r.Captured+=_=>n++;r.BeginRecording();r.Capture(Key.Escape,ModifierKeys.None);if(r.Value!="Ctrl+F11"||n!=0)throw new Exception("escape");r.BeginRecording();r.Capture(Key.Back,ModifierKeys.Control);if(r.Value!="Ctrl+Back")throw new Exception("modified backspace");r.BeginRecording();r.Capture(Key.Back,ModifierKeys.None);if(r.Value!="")throw new Exception("clear");r.BeginRecording();r.Capture(Key.F12,ModifierKeys.Alt,true);if(!r.IsRecording)throw new Exception("repeat");r.CancelRecording();});
        Test("native decoder analyzes generated PCM without personal audio",()=>{var fixture=Path.Combine(output,"decoder-fixture.wav");WriteTone(fixture,1.2);foreach(var path in new[]{fixture}){var task=AudioEnvelope.Analyze(path);while(!task.IsCompleted){var frame=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(()=>frame.Continue=false,DispatcherPriority.Background);Dispatcher.PushFrame(frame);}var data=task.Result;if(data is null||data.Rms.Length<10||data.Duration<1||data.Rms.Max()<.01)throw new Exception("decoder: "+path);File.WriteAllText(Path.Combine(output,Path.GetFileName(path)+".analysis.json"),JsonSerializer.Serialize(data));}});
        Test("completed history stays bounded without evicting the newest or active task",()=>{var adapter=new AuroraCoreAdapter();adapter.StartSend("active","fixture",[]);var completed=0;adapter.Completed+=_=>completed++;for(var i=0;i<600;i++){var id="bounded-"+i;adapter.StartSend(id,"fixture",[]);adapter.Feed(new(){["event"]="send",["id"]=id,["state"]="sent"});if(!adapter.Tasks.ContainsKey(id))throw new Exception("new terminal evicted");}if(completed!=600||adapter.Tasks.Count!=257||adapter.Tasks["active"].Terminal||!adapter.Tasks.ContainsKey("bounded-599"))throw new Exception("history bound or active task corrupted");});
        Test("receive and send share the same terminal success event",()=>{var a=new AuroraCoreAdapter();var n=0;a.Completed+=_=>n++;var path=Path.Combine(output,"stored.txt");File.WriteAllText(path,"fixture");a.Feed(new(){["event"]="asked",["id"]="verified"});var stored=new JsonObject{["event"]="stored",["id"]="verified",["folder"]=output,["names"]=new JsonArray("stored.txt")};a.Feed(stored);if(n!=0||!a.Answer("verified",true))throw new Exception("Missing authorization gate");a.Feed(stored);a.Feed(stored);a.StartSend("verified-send","fixture",[]);a.Feed(new(){["event"]="send",["id"]="verified-send",["state"]="sent"});if(n!=2)throw new Exception("bidirectional success mapping");});
        Test("silent completion remains independent and deduplicated",()=>{var o=new AuroraOptions{Sound=false};using var sound=new AuroraResonance(o);var n=0;sound.Completion("silent",_=>n++);sound.Completion("silent",_=>n++);if(n!=1||sound.Status!="Idle")throw new Exception("silent visual clock");});
        Test("missing audio degrades to visual feedback without throwing",()=>{var o=new AuroraOptions{SoundPath=Path.Combine(output,"no-audio.mp3")};using var sound=new AuroraResonance(o);var n=0;sound.Completion("missing",_=>n++);if(!File.Exists(AuroraOptions.ResolveSound(o.SoundPath))||sound.Status=="Failed")throw new Exception("missing resource fallback");});
        Test("custom synchronization is independent from audio duration",()=>{var o=new AuroraOptions();o.Symphony.SyncMode="Custom";o.Symphony.Count=1;o.Symphony.Tail=3;o.Symphony.Waves=[new(){Start=10,Duration=1,Strength=1}];var p=SymphonyTimeline.Create(o,false,new(){Duration=2});if(p.End!=14||p.Waves[0].Start!=10)throw new Exception("manual timing cut by audio");});
        Test("very short audio uses a bounded compact automatic timeline",()=>{var o=new AuroraOptions();o.Symphony.SyncMode="Auto";var p=SymphonyTimeline.Create(o,false,new(){Duration=.01,Rms=[.1]});if(p.End>1||p.Waves.Count!=3)throw new Exception("short clip fallback");});
        Test("future and corrupt configurations fail safely without overwriting",()=>{var future=Path.Combine(output,"future.json");File.WriteAllText(future,"{\"SchemaVersion\":99}");try{VisualParameters.Import(future);throw new Exception("future accepted");}catch(InvalidDataException){}var broken=Path.Combine(output,"broken.json");File.WriteAllText(broken,"{bad-json");if(AuroraOptions.Load(broken).Brightness!=.85||File.ReadAllText(broken)!="{bad-json")throw new Exception("corrupt recovery");});
        Test("all 32 actual WPF sliders remain draft-only and persist both endpoints",()=>{
            IEnumerable<DependencyObject> Walk(DependencyObject node){yield return node;foreach(var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())foreach(var descendant in Walk(child))yield return descendant;}
            var index=0;foreach(var descriptor in VisualParameters.All)foreach(var endpoint in new[]{descriptor.Min,descriptor.Max}){
                var options=new AuroraOptions();using var controller=new AuroraController(options,[],[],preview:true);var pane=new AuroraSettingsPane(controller);
                var slider=Walk(pane).OfType<Slider>().Single(s=>System.Windows.Automation.AutomationProperties.GetAutomationId(s)==descriptor.Path);
                var original=descriptor.Get(options);slider.Value=endpoint;
                if(descriptor.Get(options)!=original||descriptor.Get(pane.Draft)!=endpoint)throw new Exception("draft binding: "+descriptor.Path);
                if(!pane.Commit(Hotkey.Default,out var error,persist:false,register:false)||descriptor.Get(options)!=endpoint)throw new Exception("save binding: "+descriptor.Path+error);
                var path=Path.Combine(output,"ui-endpoint-"+(index++)+".json");options.Save(path);if(descriptor.Get(AuroraOptions.Load(path))!=endpoint)throw new Exception("restart binding: "+descriptor.Path);
            }
        });
        File.WriteAllText(Path.Combine(output,"results.json"),JsonSerializer.Serialize(new{checks,failures,scope="Isolated simulated events/native decoding/owned test hotkeys only; no real transfers or production services",productionStateChanged=false},new JsonSerializerOptions{WriteIndented=true}));app.Shutdown();return failures.Count==0?0:1;
    }

    public static int Evidence(string[] args)
    {
        var scene=Arg(args,"--scene","send");var output=Arg(args,"--output");if(string.IsNullOrWhiteSpace(output)||Directory.Exists(output))throw new IOException("A new explicit evidence directory is required");Directory.CreateDirectory(output);
        var duration=double.TryParse(Arg(args,"--duration","14"),out var length)?Math.Clamp(length,14,120):14;
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};app.Resources.MergedDictionaries.Add(Theme.Build(forceDark:args.Contains("--dark")));app.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("/nekodrop;component/Styles.xaml",UriKind.Relative)});
        var options=new AuroraOptions();options.Symphony.Validate();
        if(scene=="silent"){options.Sound=false;options.Symphony.ArrivalSound=false;}
        if(scene=="no-burst")options.Symphony.CompletionBurst=false;
        if(scene=="custom"){var audio=Path.Combine(output,"isolated-auto-sync-test.wav");WriteTone(audio,.8);options.SoundPath=audio;options.Symphony.SyncMode="Auto";}
        var files=new ObservableCollection<string>();var devices=new ObservableCollection<Device>();using var c=new AuroraController(options,files,devices,preview:true);
        var taskId="isolated-"+scene;var fixture=Path.Combine(output,"fixture.txt");File.WriteAllText(fixture,"Explicit simulated fixture, not a real transfer.");
        var events=new List<object>();var metrics=new List<object>();var errors=new List<string>();Window? host=null;SpectralFixture? fixtureWindow=null;ShortcutRecorder? keyboard=null;var priorCursor=System.Windows.Forms.Cursor.Position;
        fixtureWindow=new SpectralFixture();fixtureWindow.SetKind("Dark");var primary=System.Windows.Forms.Screen.PrimaryScreen!.Bounds;fixtureWindow.ShowOnScreen(primary);c.PreviewBounds=primary;
        if(scene=="settings"||scene=="keyboard"){
            var pane=new AuroraSettingsPane(c);var scroller=new ScrollViewer{Content=pane,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            host=new Window{Title="Aurora Symphony · isolated formal UI controls",Width=560,Height=720,WindowStartupLocation=WindowStartupLocation.CenterScreen,ShowActivated=true,Topmost=true,Content=scroller};host.SetResourceReference(Control.ForegroundProperty,"Text");host.SetResourceReference(Control.BackgroundProperty,"MicaSolid");host.SetResourceReference(Control.FontFamilyProperty,"UiFont");
            host.Resources["CardPad"]=new Style(typeof(Border),(Style)app.FindResource("WinCard")){Setters={new Setter(Border.PaddingProperty,new Thickness(14)),new Setter(FrameworkElement.MarginProperty,new Thickness(0,0,0,10))}};
            host.Show();
            ShowWindow(new System.Windows.Interop.WindowInteropHelper(host).Handle,1);
            if(scene=="keyboard"){
                keyboard=new ShortcutRecorder{Value="Ctrl+F10",Margin=new Thickness(18),HorizontalAlignment=HorizontalAlignment.Left};keyboard.SetResourceReference(FrameworkElement.StyleProperty,"WinButton");
                ((AuroraSettingsPane)scroller.Content).Children.Insert(0,new StackPanel{Children={new TextBlock{Text="隔离的原生 WPF 组合键录制验证"},keyboard}});
                keyboard.Captured+=value=>events.Add(new{key="native-key-captured",value,wall=SymphonyTimeline.Now});
            }
        }
        File.WriteAllText(Path.Combine(output,"ready.txt"),scene);
        var watch=System.Diagnostics.Stopwatch.StartNew();var timer=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(16)};var fired=new HashSet<string>();
        void At(string key,double when,Action action){if(watch.Elapsed.TotalSeconds>=when&&fired.Add(key)){events.Add(new{key,wall=SymphonyTimeline.Now,elapsed=watch.Elapsed.TotalSeconds});action();}}
        app.DispatcherUnhandledException+=(_,e)=>{errors.Add(e.Exception.ToString());e.Handled=true;c.Hide();timer.Stop();app.Shutdown(1);};
        timer.Tick+=(_,_)=>{
            if(scene is "settings" or "keyboard"){
                At("settings-first",.4,()=>CaptureHost(host!,Path.Combine(output,"settings-basic.png")));
                if(scene=="settings"){
                    var viewer=(ScrollViewer)host!.Content;var pane=(AuroraSettingsPane)viewer.Content;
                    At("expand",1,()=>{foreach(var border in pane.Children.OfType<Border>())if(border.Child is Expander e)e.IsExpanded=true;});
                    for(var i=0;i<12;i++){var page=i;At("page-"+i,1.5+i*.45,()=>{viewer.ScrollToVerticalOffset(page*560);host.UpdateLayout();CaptureHost(host,Path.Combine(output,$"settings-{page:00}.png"));});}
                }
                if(scene=="keyboard"){
                    At("record",1,()=>{host!.Topmost=true;host.Activate();keyboard!.Focus();});
                    At("click-recorder",1.15,()=>{var point=keyboard!.PointToScreen(new Point(keyboard.ActualWidth/2,keyboard.ActualHeight/2));var target=new System.Drawing.Point((int)point.X,(int)point.Y);var owned=new System.Windows.Interop.WindowInteropHelper(host!).Handle;if(WindowFromPoint(target)!=owned){errors.Add("Owned recorder is obscured; no click injected");return;}SetCursorPos(target.X,target.Y);mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);});
                    At("physical-key-events",1.4,()=>{var owned=new System.Windows.Interop.WindowInteropHelper(host!).Handle;events.Add(new{key="focus-proof",owned=owned.ToInt64(),foreground=GetForegroundWindow().ToInt64(),recording=keyboard!.IsRecording});if(GetForegroundWindow()==owned&&keyboard.IsRecording)InjectRecorderChord();else errors.Add("Owned recorder did not receive foreground focus; no keys injected");});
                    At("restore-cursor",1.8,()=>SetCursorPos(priorCursor.X,priorCursor.Y));
                    At("recorded-frame",2,()=>CaptureHost(host!,Path.Combine(output,"keyboard-recorded.png")));
                    At("capture-assert",3,()=>{if(keyboard!.Value!="Ctrl+Alt+Shift+F23")errors.Add("Injected virtual-key chord did not pass through the focused WPF recorder");});
                }
                if(watch.Elapsed.TotalSeconds>8){timer.Stop();host!.Close();app.Shutdown();}return;
            }
            At("activation",.5,()=>{if(scene=="send")c.ShowSend();else c.Feed(new(){["event"]="asked",["id"]=taskId,["sender"]="模拟 iPhone · 非真实传输",["files"]=new JsonArray("fixture.txt")});});
            if(scene=="batch")At("parallel-send",4.5,()=>c.StartSend(taskId+"-send","模拟 iPhone",[fixture]));
            if(scene=="send"){
                At("repeat-1",.65,()=>c.ShowSend());At("repeat-2",.85,()=>c.ShowSend());
                At("select",2.8,()=>{files.Add(fixture);devices.Add(new(){Id="isolated-device",Name="模拟设备"});c.ShowSend();});
                At("start-send",3.5,()=>c.StartSend(taskId,"模拟 iPhone",files));
                At("progress",4.1,()=>c.Feed(new(){["event"]="send",["id"]=taskId,["state"]="sending",["done"]=50,["total"]=100}));
            }
            if(scene=="hidden")At("hide",2,()=>c.Hide());
            At("completed",5,()=>{if(scene=="send")c.Feed(new(){["event"]="send",["id"]=taskId,["state"]="sent"});else c.Feed(new(){["event"]="stored",["id"]=taskId,["folder"]=output,["names"]=new JsonArray("fixture.txt")});});
            if(scene=="batch")At("simultaneous-completion",5,()=>c.Feed(new(){["event"]="send",["id"]=taskId+"-send",["state"]="sent"}));
            if(scene=="early-close")At("dismiss",6,()=>c.DismissCompleted());
            if(!args.Contains("--no-readback"))foreach(var(t,label) in new[]{(1.1,"entrance"),(2.0,"stable"),(5.5,"completion-1"),(7.1,"completion-2"),(8.8,"completion-3"),(12.9,"tail")})At(label,t,()=>{if(c.SurfaceBounds.Length>0)c.Capture(Path.Combine(output,label));});
            if(metrics.Count==0||watch.Elapsed.TotalSeconds>((dynamic)metrics[^1]).elapsed+.2){using var process=System.Diagnostics.Process.GetCurrentProcess();metrics.Add(new{elapsed=watch.Elapsed.TotalSeconds,ui=c.Ui.ToString(),live=AuroraRender.spectral_live(),cpu=process.TotalProcessorTime.TotalMilliseconds,privateBytes=process.PrivateMemorySize64,handles=process.HandleCount,audio=c.Resonance.Status,position=c.Resonance.Position.TotalSeconds,render=c.RenderMetrics});}
            if(duration>14)At("idle-after-feedback",14,()=>{c.Hide();fixtureWindow?.Close();timer.Interval=TimeSpan.FromSeconds(1);});
            if(watch.Elapsed.TotalSeconds>duration){timer.Stop();c.Hide();fixtureWindow?.Close();app.Shutdown();}
        };
        timer.Start();app.Run();
        File.WriteAllText(Path.Combine(output,"evidence.json"),JsonSerializer.Serialize(new{scene,events,metrics,timing=c.Resonance.TimingLog,errors,scope="Actual native rendering and audio of explicitly simulated events; no radio/IPC/Shell initialized",remainingSurfaces=AuroraRender.spectral_live()},new JsonSerializerOptions{WriteIndented=true,IncludeFields=true}));return errors.Count==0?0:1;
    }
    public static int Golden(string[] args){
        var output=Arg(args,"--output");var old=Arg(args,"--baseline-shader");if(string.IsNullOrWhiteSpace(output)||Directory.Exists(output)||!File.Exists(old))throw new IOException("New output and existing baseline shader required");Directory.CreateDirectory(output);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var cases=new List<object>();
        foreach(var direction in new[]{"LeftToRight","RightToLeft","TopToBottom","BottomToTop"})foreach(var mode in new[]{"receive","orb","expanding"})foreach(var age in new[]{.25,1.2}){
            var key=direction+"-"+mode+"-"+age.ToString(System.Globalization.CultureInfo.InvariantCulture);var o=new AuroraOptions{Direction=direction};
            foreach(var baseline in new[]{true,false}){using var surface=new AuroraRender(o){Orb=mode!="receive",Expanding=mode=="expanding"};surface.Show(new(20,20,640,360),baseline?old:null);surface.FreezeForValidation(age);System.Threading.Thread.Sleep(80);surface.Capture(Path.Combine(output,key+(baseline?"-old.png":"-new.png")));}
            cases.Add(new{key,age,direction,mode});
        }
        File.WriteAllText(Path.Combine(output,"cases.json"),JsonSerializer.Serialize(cases,new JsonSerializerOptions{WriteIndented=true}));app.Shutdown();return 0;
    }
    static void CaptureHost(Window host,string path){var dpi=VisualTreeHelper.GetDpi(host);var image=new RenderTargetBitmap((int)(host.ActualWidth*dpi.DpiScaleX),(int)(host.ActualHeight*dpi.DpiScaleY),dpi.PixelsPerInchX,dpi.PixelsPerInchY,PixelFormats.Pbgra32);image.Render(host);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));using var file=new FileStream(path,FileMode.CreateNew);png.Save(file);}
    static void WriteTone(string path,double seconds){const int rate=16000;var count=(int)(rate*seconds);using var output=new BinaryWriter(new FileStream(path,FileMode.CreateNew));output.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));output.Write(36+count*2);output.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));output.Write(16);output.Write((short)1);output.Write((short)1);output.Write(rate);output.Write(rate*2);output.Write((short)2);output.Write((short)16);output.Write(System.Text.Encoding.ASCII.GetBytes("data"));output.Write(count*2);for(var i=0;i<count;i++){var fade=Math.Min(1,Math.Min(i/80.0,(count-i)/120.0));output.Write((short)(Math.Sin(2*Math.PI*660*i/rate)*fade*.2*short.MaxValue));}}
}

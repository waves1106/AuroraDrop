// SPDX-License-Identifier: GPL-2.0-only
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
namespace NekoDrop.Aurora;

public static class AuroraPreview
{
    [DllImport("user32.dll")] static extern uint GetGuiResources(IntPtr process,uint flags);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr extra);
    [StructLayout(LayoutKind.Sequential)] struct PhysicalPoint {public int X,Y;}
    [DllImport("user32.dll")] static extern bool GetPhysicalCursorPos(out PhysicalPoint point);
    [DllImport("user32.dll")] static extern bool SetPhysicalCursorPos(int x,int y);
    public static int Run(string[] args)
    {
        if(args.Contains("--renderer-benchmark"))return SpectralBenchmark.Run(args);
        string Arg(string key,string fallback=""){var index=Array.IndexOf(args,key);return index>=0&&index+1<args.Length?args[index+1]:fallback;}
        var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
        var options=new AuroraOptions{Brightness=.85,Glow=1};
        options.IntelligenceGlow=IntelligenceGlowOptions.Create(Arg("--preset","Standard"));
        options.IntelligenceGlow.Mode=Arg("--glow-mode","AuroraRefined");
        if(options.IntelligenceGlow.Mode=="ReferencePort"){options.IntelligenceGlow=IntelligenceGlowOptions.Create("ReferencePort");options.Brightness=1;options.Opacity=1;options.Spectral.Saturation=1;}
        options.Direction=Arg("--direction",options.Direction);
        options.SoundPath=Arg("--sound",options.SoundPath);
        var profile=Arg("--visual-config");if(File.Exists(profile))JsonSerializer.Deserialize<SpectralProfile>(File.ReadAllText(profile))?.Apply(options);
        var outputRoot=Arg("--evidence",Path.Combine(AppContext.BaseDirectory,"evidence"));
        var output=Path.Combine(outputRoot,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..6]);Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(output,"visual-profile.json"),JsonSerializer.Serialize(SpectralProfile.From(options),new JsonSerializerOptions{WriteIndented=true}));
        var files=new ObservableCollection<string>();var devices=new ObservableCollection<Device>();
        var sequence=0;string id="";AuroraController? controller=null;
        void Send(Device d){id="preview-send-"+(++sequence);controller!.StartSend(id,d.Name,files);}
        void Cancel(string key){if(controller!.Adapter.Tasks.TryGetValue(key,out var task))controller.Feed(task.Receive?new JsonObject{["event"]="lost",["id"]=key,["reason"]="cancelled"}:new JsonObject{["event"]="send",["id"]=key,["state"]="cancelled"});}
        using var owned=new AuroraController(options,files,devices,send:Send,cancel:Cancel,preview:true);controller=owned;
        var demo=Path.Combine(output,"视觉预览.txt");
        void FixtureFile(){if(!File.Exists(demo))File.WriteAllText(demo,"Aurora Spectral laboratory fixture. Not a real transfer.");}
        void Request(){id="preview-receive-"+(++sequence);controller.Feed(new JsonObject{["event"]="asked",["id"]=id,["sender"]="模拟 iPhone · 非真实设备",["files"]=new JsonArray("光谱视觉预览.txt")});}
        void Scene(string scene)
        {
            switch(scene)
            {
                case "receive":Request();break;
                case "accept":controller.Answer(true);break;
                case "reject":controller.Answer(false);break;
                case "progress":if(!controller.Adapter.Tasks.TryGetValue(id,out var task)||!task.Receive||task.Terminal)Request();controller.Feed(new JsonObject{["event"]="incoming",["id"]=id,["done"]=38000000,["total"]=100000000});break;
                case "completed":FixtureFile();controller.Feed(new JsonObject{["event"]="stored",["id"]=id,["folder"]=output,["names"]=new JsonArray(Path.GetFileName(demo))});break;
                case "failed":controller.Feed(new JsonObject{["event"]="lost",["id"]=id,["reason"]="模拟网络错误 · 非真实任务"});break;
                case "cancelled":Cancel(id);break;
                case "orb":files.Clear();controller.ShowSend();break;
                case "ready":FixtureFile();if(!files.Contains(demo))files.Add(demo);if(devices.Count==0)devices.Add(new Device{Id="preview-phone",Name="模拟 iPhone · 仅预览"});controller.ShowSend();break;
                case "devices":devices.Clear();devices.Add(new Device{Id="preview-phone",Name="模拟 iPhone · 仅预览"});devices.Add(new Device{Id="preview-mac",Name="模拟 Mac · 仅预览"});Scene("ready");break;
                case "waiting":if(files.Count==0)Scene("ready");Send(devices[0]);break;
                case "expanding":if(!controller.Adapter.Tasks.TryGetValue(id,out var sending)||sending.Receive||sending.Terminal)Scene("waiting");controller.Feed(new JsonObject{["event"]="send",["id"]=id,["state"]="sending",["done"]=12500000,["total"]=100000000});break;
                case "sent":controller.Feed(new JsonObject{["event"]="send",["id"]=id,["state"]="sent"});break;
            }
        }
        var window=new SpectralLabWindow(controller,Scene);
        void ShowScene(string scene){Scene(scene);window.EnsureLayerOrder();}
        var automated=args.Contains("--auto-preview");var sceneName=Arg("--scene","receive");
        var seconds=double.TryParse(Arg("--duration",sceneName=="send"?"34":"20"),out var duration)?Math.Clamp(duration,12,3600):20;
        var samples=new List<object>();var errors=new List<string>();var captureMetrics=new List<object>();
        app.DispatcherUnhandledException+=(_,e)=>{errors.Add(e.Exception.ToString());controller.Hide();e.Handled=true;if(automated)window.Close();};
        window.Loaded+=(_,_)=>{
            window.SetBackground(Arg("--background","Desktop"),int.TryParse(Arg("--monitor-index"),out var monitorIndex)?monitorIndex:null);
            if(args.Contains("--hide-lab"))window.Hide();
            File.WriteAllText(Path.Combine(output,"preview-ready.txt"),"Isolated visual laboratory; no radio initialized.");
            File.WriteAllText(Path.Combine(output,"monitors.json"),JsonSerializer.Serialize(Forms.Screen.AllScreens.Select((s,i)=>new{index=i,s.DeviceName,s.Bounds,s.Primary})));
            if(!automated)return;
            var watch=Stopwatch.StartNew();var process=Process.GetCurrentProcess();var lastCpu=process.TotalProcessorTime.TotalMilliseconds;var lastWall=0.0;var tick=0;var clickBefore=0;bool? inputPassed=null;
            var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};var finalHideStarted=false;
            void Capture(string label){try{controller.Capture(Path.Combine(output,label));captureMetrics.Add(new{label,seconds=watch.Elapsed.TotalSeconds,render=controller.RenderMetrics});}catch(Exception e){errors.Add(e.ToString());}}
            timer.Tick+=(_,_)=>{
                tick++;process.Refresh();var now=watch.Elapsed.TotalSeconds;var cpu=process.TotalProcessorTime.TotalMilliseconds;
                samples.Add(new{seconds=now,cpuPercentAllCores=(cpu-lastCpu)/Math.Max(.001,now-lastWall)/10/Environment.ProcessorCount,workingSet=process.WorkingSet64,privateBytes=process.PrivateMemorySize64,handles=process.HandleCount,gdi=GetGuiResources(process.Handle,0),user=GetGuiResources(process.Handle,1),ui=controller.Ui.ToString(),interactiveHwnd=controller.InteractiveWindowHandle,interactiveDpi=controller.InteractiveWindowDpi,interactiveBounds=controller.InteractiveBounds,liveSurfaces=AuroraRender.spectral_live(),globalPresentCalls=AuroraRender.spectral_frames(),render=controller.RenderMetrics});lastCpu=cpu;lastWall=now;
                if(tick==3){ShowScene(sceneName=="send"?"orb":sceneName);File.WriteAllText(Path.Combine(output,"scene-started.txt"),sceneName);File.WriteAllText(Path.Combine(output,"surface-bounds.json"),JsonSerializer.Serialize(controller.SurfaceBounds));}
                if(sceneName=="directions" && tick is 3 or 9 or 15 or 21) {
                    controller.Hide();options.Direction=new[]{"LeftToRight","RightToLeft","TopToBottom","BottomToTop"}[(tick-3)/6];ShowScene("receive");
                }
                if(sceneName=="presets" && tick is 3 or 11 or 19) {
                    controller.Hide();options.IntelligenceGlow=IntelligenceGlowOptions.Create(new[]{"Standard","Subtle","Dramatic"}[(tick-3)/8]);ShowScene("receive");
                }
                if(sceneName=="directions" && tick is 7 or 13 or 19 or 25)controller.HideAnimated();
                if(sceneName=="presets" && tick is 8 or 16 or 24)controller.HideAnimated();
                if(sceneName is "directions" or "presets" && tick is 5 or 12 or 22)Capture(sceneName+"-"+tick);
                if(tick==3)File.WriteAllText(Path.Combine(output,"surface-bounds.json"),JsonSerializer.Serialize(controller.SurfaceBounds));
                if(sceneName=="send")
                {
                    if(tick==8)ShowScene("ready");if(tick==13)ShowScene("waiting");if(tick==18)ShowScene("expanding");if(tick==27)ShowScene("sent");
                    if(tick is 5 or 10 or 15 or 22 or 28)Capture("send-stage-"+tick);
                }
                else
                {
                    if(tick==6)Capture(sceneName+"-stage-6");
                    if(args.Contains("--receive-sequence"))
                    {
                        if(tick==8)ShowScene("accept");if(tick==9)ShowScene("progress");if(tick==15)ShowScene("completed");
                        if(tick==11)Capture("receive-progress");if(tick==17)Capture("receive-completed");
                    }
                }
                if(args.Contains("--test-input")&&tick==7&&window.Fixture is {} fixture)
                {
                    File.WriteAllText(Path.Combine(output,"fixture-geometry.json"),JsonSerializer.Serialize(new{desired=fixture.Bounds,actual=AuroraNative.Bounds(fixture),fixture.ActualWidth,fixture.ActualHeight,dpi=AuroraNative.Dpi(fixture),testPoint=fixture.TestPoint}));
                    clickBefore=fixture.Clicks;GetPhysicalCursorPos(out var old);var point=fixture.TestPoint;SetPhysicalCursorPos((int)point.X,(int)point.Y);mouse_event(2,0,0,0,UIntPtr.Zero);mouse_event(4,0,0,0,UIntPtr.Zero);
                    var restore=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};restore.Tick+=(_,_)=>{restore.Stop();SetPhysicalCursorPos(old.X,old.Y);};restore.Start();
                }
                if(args.Contains("--test-input")&&tick==8)inputPassed=window.Fixture?.Clicks==clickBefore+1;
                if(now>=seconds-4&&!finalHideStarted&&controller.Ui!=UiPhase.Hidden){finalHideStarted=true;Capture("before-hide");if(!args.Contains("--receive-sequence")||!controller.DismissCompleted())controller.HideAnimated();}
                if(now>=seconds){timer.Stop();WriteReport(inputPassed);window.Close();}
            };
            void WriteReport(bool? input)
            {
                File.WriteAllText(Path.Combine(output,"metrics.json"),JsonSerializer.Serialize(new{engine="Aurora Spectral Engine / D3D11 + DirectComposition",scene=sceneName,direction=options.Direction,background=Arg("--background","Desktop"),requestedDuration=seconds,physicalPresentationNote="DXGI frame statistics are authoritative only when StatisticsValid=1; Present-call cadence alone is not a physical display FPS measurement.",inputPassThrough=input,samples,captures=captureMetrics,errors},new JsonSerializerOptions{WriteIndented=true,IncludeFields=true}));
            }
            window.Closed+=(_,_)=>{timer.Stop();if(!File.Exists(Path.Combine(output,"metrics.json")))WriteReport(inputPassed);};timer.Start();
        };
        var exit=app.Run(window);
        return errors.Count>0?1:exit;
    }
}

// SPDX-License-Identifier: GPL-2.0-only
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
namespace NekoDrop.Aurora;

/// <summary>Explicit developer renderer benchmark: no tasks, mouse observer, radio or background fixture.</summary>
public static class SpectralBenchmark
{
    [DllImport("user32.dll")] static extern uint GetGuiResources(IntPtr process,uint flags);
    public static int Run(string[] args)
    {
        string Arg(string key,string fallback=""){var i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:fallback;}
        var duration=double.TryParse(Arg("--duration","600"),out var seconds)?Math.Clamp(seconds,20,3600):600;
        var output=Path.Combine(Arg("--evidence",Path.Combine(AppContext.BaseDirectory,"evidence")),"renderer-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N")[..6]);Directory.CreateDirectory(output);
        var options=new AuroraOptions{Brightness=.85,Glow=1};options.IntelligenceGlow=IntelligenceGlowOptions.Create(Arg("--preset","Standard"));options.IntelligenceGlow.Mode=Arg("--glow-mode","AuroraRefined");
        if(options.IntelligenceGlow.Mode=="ReferencePort"){options.IntelligenceGlow=IntelligenceGlowOptions.Create("ReferencePort");options.Brightness=1;options.Opacity=1;options.Spectral.Saturation=1;}
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};using var renderer=new AuroraRender(options);using var process=Process.GetCurrentProcess();
        var watch=Stopwatch.StartNew();var previousCpu=process.TotalProcessorTime.TotalMilliseconds;var previousWall=0.0;var running=false;var started=false;var exit=0;
        var samples=new List<object>();var errors=new List<string>();var sessionEvents=new List<object>();
        void SessionChanged(object sender,SessionSwitchEventArgs e)=>app.Dispatcher.BeginInvoke(()=>sessionEvents.Add(new{seconds=watch.Elapsed.TotalSeconds,reason=e.Reason.ToString()}));
        SystemEvents.SessionSwitch+=SessionChanged;
        File.WriteAllText(Path.Combine(output,"visual-profile.json"),JsonSerializer.Serialize(SpectralProfile.From(options),new JsonSerializerOptions{WriteIndented=true}));
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        timer.Tick+=(_,_)=>{
            try{
                var now=watch.Elapsed.TotalSeconds;
                if(now>=3&&!started){renderer.Show(System.Windows.Forms.Screen.PrimaryScreen!.Bounds);started=true;running=true;}
                if(now>=duration-4&&running){renderer.Stop();running=false;}
                process.Refresh();var cpu=process.TotalProcessorTime.TotalMilliseconds;
                samples.Add(new{seconds=now,cpuPercentAllCores=(cpu-previousCpu)/Math.Max(.001,now-previousWall)/10/Environment.ProcessorCount,workingSet=process.WorkingSet64,privateBytes=process.PrivateMemorySize64,handles=process.HandleCount,gdi=GetGuiResources(process.Handle,0),user=GetGuiResources(process.Handle,1),ui=running?"RendererBenchmark":"Hidden",liveSurfaces=AuroraRender.spectral_live(),globalPresentCalls=AuroraRender.spectral_frames(),render=running?new[]{renderer.Metrics}:Array.Empty<AuroraRender.NativeMetrics>()});previousCpu=cpu;previousWall=now;
                if(now>=duration){timer.Stop();app.Shutdown();}
            }catch(Exception e){errors.Add(e.ToString());exit=1;timer.Stop();renderer.Stop();app.Shutdown(1);}
        };
        timer.Start();
        try{app.Run();}
        finally{
            timer.Stop();renderer.Stop();SystemEvents.SessionSwitch-=SessionChanged;
            File.WriteAllText(Path.Combine(output,"metrics.json"),JsonSerializer.Serialize(new{engine="Aurora Intelligence Glow / explicit native renderer benchmark",scene="renderer-benchmark",background="Actual desktop; no fixture or interactive window",requestedDuration=duration,samples,sessionEvents,errors,note="No simulated transfers, screen recording or input observation. Physical presentation claims require valid DXGI statistics and no session lock."},new JsonSerializerOptions{WriteIndented=true,IncludeFields=true}));
        }
        return exit;
    }
}

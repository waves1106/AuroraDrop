// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
namespace NekoDrop.Aurora;
internal static class AudioLifecycleValidation
{
    static void Pump(int ms){var f=new DispatcherFrame();var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};t.Tick+=(_,_)=>{t.Stop();f.Continue=false;};t.Start();Dispatcher.PushFrame(f);}
    public static int Run(string[] args){
        var output=args[Array.IndexOf(args,"--output")+1];Directory.CreateDirectory(output);var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var rows=new List<object>();var failed=0;
        foreach(var scenario in new[]{"arrival","completion","custom","missing-custom","muted","mute-during-play","corrupt"}){
            var options=new AuroraOptions{Volume=0};options.Symphony.ArrivalVolume=0;var visual=0;
            if(scenario=="custom"){var custom=Path.Combine(output,"自定义 音效"+Path.GetExtension(AuroraOptions.DefaultArrival));File.Copy(AuroraOptions.ResolveSound(AuroraOptions.DefaultArrival,true),custom);options.SoundPath=custom;}
            if(scenario=="missing-custom")options.SoundPath=Path.Combine(output,"absent.wav");
            if(scenario=="muted")options.Sound=false;
            if(scenario=="corrupt"){options.SoundPath=Path.Combine(output,"invalid.wav");File.WriteAllText(options.SoundPath,"invalid audio fixture");}
            using var sound=new AuroraResonance(options);var events=new List<object>();sound.StatusChanged+=()=>events.Add(new{sound.Status,sound.LastError});
            if(scenario=="arrival")sound.Arrival(scenario,true,_=>visual++);else sound.Completion(scenario,_=>visual++);
            var start=Environment.TickCount64;
            while(sound.Status is "Opening" or "Playing"){
                Pump(50);if(scenario=="mute-during-play"&&sound.Status=="Playing"){options.Sound=false;sound.ApplyOptions();}
                if(Environment.TickCount64-start>12000)break;
            }
            var pass=visual==1&&(scenario=="muted"?sound.Status=="Idle":scenario=="mute-during-play"?sound.Status=="Muted":scenario=="corrupt"?sound.Status=="Failed":sound.Status=="Completed");
            if(!pass)failed++;rows.Add(new{scenario,pass,visualCallbacks=visual,sound.Status,events,path=scenario=="arrival"?options.Symphony.ArrivalPath:options.SoundPath,resolved=AuroraOptions.ResolveSound(scenario=="arrival"?options.Symphony.ArrivalPath:options.SoundPath,scenario=="arrival"),scope="Actual MediaPlayer decode/playback at volume zero; no human audibility claim"});
        }
        File.WriteAllText(Path.Combine(output,"audio.json"),JsonSerializer.Serialize(rows,new JsonSerializerOptions{WriteIndented=true}));app.Shutdown();return failed==0?0:1;
    }
}

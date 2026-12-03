// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
namespace NekoDrop.Aurora;
public static class AuroraAudioTest
{
    public static int Run()
    {
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var options=new AuroraOptions();using var sound=new AuroraResonance(options);
        var events=new List<object>();var start=Environment.TickCount64;var advanced=false;var opened=false;var completed=false;
        sound.StatusChanged+=()=>{opened|=sound.Status=="Playing";completed|=sound.Status=="Completed";events.Add(new{sound.Status,sound.LastError,duration=sound.Duration?.TotalSeconds});};
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};timer.Tick+=(_,_)=>{advanced|=sound.Position.TotalSeconds>.2;if(completed||sound.LastError.Length>0||Environment.TickCount64-start>20000){timer.Stop();app.Shutdown();}};timer.Start();sound.Play(true);app.Run();
        var path=Path.Combine(AppContext.BaseDirectory,"audio-selftest-"+DateTime.UtcNow.Ticks+".json");File.WriteAllText(path,JsonSerializer.Serialize(new{source=options.SoundPath,options.Volume,opened,positionAdvanced=advanced,completed,events,scope="Actual MediaPlayer decode/playback; human audibility is not inferred from file existence."},new JsonSerializerOptions{WriteIndented=true}));return opened&&advanced&&completed?0:1;
    }
}

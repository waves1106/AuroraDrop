// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
namespace NekoDrop.Aurora;

internal static class ResourceLifecycleValidation
{
    static void Pump(int ms){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
    public static int Run(string[] args){
        string Arg(string key,string fallback){var i=Array.IndexOf(args,key);return i>=0&&i+1<args.Length?args[i+1]:fallback;}
        var scene=Arg("--scene","orb");var count=int.Parse(Arg("--cycles","500"));var output=Arg("--output","");Directory.CreateDirectory(output);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        var startup=new Window{Width=1,Height=1,Opacity=0,ShowInTaskbar=false};startup.Show();startup.Close();
        var options=new AuroraOptions{Sound=false};options.Symphony.ArrivalSound=false;
        using var controller=new AuroraController(options,new(),new(),preview:true){IsolatedEvidence=true,PreviewBounds=new System.Drawing.Rectangle(-32000,-32000,960,540)};
        using var monitor=new ResourceMonitor();var samples=new List<ResourceMonitor.Sample>();var errors=new List<string>();var actualCycles=0;var durationIndex=Array.IndexOf(args,"--duration-seconds");var durationSeconds=durationIndex>=0?int.Parse(args[durationIndex+1]):0;var pauseIndex=Array.IndexOf(args,"--pause-ms");var pause=pauseIndex>=0?int.Parse(args[pauseIndex+1]):0;var elapsed=System.Diagnostics.Stopwatch.StartNew();
        using var csv=new StreamWriter(Path.Combine(output,"resources.csv"),false,System.Text.Encoding.UTF8){AutoFlush=true};
        csv.WriteLine("utc,elapsed_seconds,scene,phase,cycle,handles,threads,user,gdi,working_set,private_bytes,gpu_dedicated,gpu_shared,retained_surfaces");
        void Sample(string phase,int i){var s=monitor.Take(scene,phase,i,controller.RetainedSurfaces);samples.Add(s);csv.WriteLine(FormattableString.Invariant($"{s.Utc:O},{s.Elapsed:F3},{scene},{phase},{i},{s.Handles},{s.Threads},{s.UserObjects},{s.GdiObjects},{s.WorkingSet},{s.PrivateBytes},{s.GpuDedicated},{s.GpuShared},{s.RetainedSurfaces}"));}
        var fixture=Path.Combine(output,"回归 文件.txt");File.WriteAllText(fixture,"Synthetic fixture; not a real transfer");
        Window? settingsHost=null;
        Sample("initial",0);
        try{
            for(var i=0;(durationSeconds>0?elapsed.Elapsed.TotalSeconds<durationSeconds:i<count);i++){
                if(scene=="orb"){controller.ShowSend(false);Pump(45);controller.Hide();Pump(45);}
                else if(scene=="events"){
                    var id="lifecycle-"+i;
                    if(i%2==0){controller.StartSend(id,"模拟设备",[fixture]);controller.Feed(new(){["event"]="send",["id"]=id,["state"]="sending",["done"]=1,["total"]=2});controller.Feed(new(){["event"]="send",["id"]=id,["state"]="sent"});}
                    else{controller.Feed(new(){["event"]="asked",["id"]=id,["files"]=new System.Text.Json.Nodes.JsonArray("回归 文件.txt")});controller.Answer(true);controller.Feed(new(){["event"]="incoming",["id"]=id,["done"]=1,["total"]=2});controller.Feed(new(){["event"]="stored",["id"]=id,["folder"]=output,["names"]=new System.Text.Json.Nodes.JsonArray("回归 文件.txt")});}
                    if(controller.Adapter.Tasks[id].Phase!=TaskPhase.Completed)throw new Exception("Lifecycle incomplete: "+id);controller.Hide();Pump(45);
                }
                else if(scene=="stress"){
                    var id="stress-"+i;
                    controller.StartSend(id,"Test",[fixture,fixture]);
                    for(int k=0;k<=100;k++) controller.Feed(new(){["event"]="send",["id"]=id,["state"]="sending",["done"]=k,["total"]=100});
                    controller.Feed(new(){["event"]="send",["id"]=id,["state"]=i%2==0?"cancelled":"done",["allFilesSent"]=false,["sentItems"]=new System.Text.Json.Nodes.JsonArray(0)});
                    controller.Feed(new(){["event"]="send",["id"]=id,["state"]="done"});
                    if(controller.Adapter.Tasks[id].Phase!=(i%2==0?TaskPhase.Cancelled:TaskPhase.Partial))throw new Exception("Late event rewrote "+id);
                    controller.Hide();Pump(30);
                }
                else if(scene=="settings"){settingsHost??=new Window{Width=700,Height=700,ShowInTaskbar=false};settingsHost.Content=new System.Windows.Controls.ScrollViewer{Content=new AuroraSettingsPane(controller)};settingsHost.Show();Pump(70);settingsHost.Hide();settingsHost.Content=null;Pump(30);}
                else if(scene=="audio"){
                    options.Sound=true;options.Symphony.ArrivalSound=true;options.Volume=options.Symphony.ArrivalVolume=0;
                    if(i%2==0)controller.Resonance.Arrival("audio-"+i,true);else controller.Resonance.Completion("audio-"+i);
                    var start=Environment.TickCount64;while(controller.Resonance.Status is "Opening" or "Playing"){Pump(50);if(Environment.TickCount64-start>10000)throw new TimeoutException("Audio timeout");}
                    if(controller.Resonance.Status!="Completed")throw new Exception(controller.Resonance.LastError);
                }
                else if(scene=="gpu-fault"){controller.ShowSend(false);Pump(150);controller.InjectRenderFailure(unchecked((int)0x887A0007));Pump(4500);if(!controller.RuntimeAvailable)throw new Exception("GPU reset did not recover");controller.Hide();}
                else if(scene=="idle")Pump(1000);
                else throw new ArgumentException("Unknown isolated resource scene "+scene);
                actualCycles=i+1;if(pause>0)Pump(pause);
                if(i%10==0||scene is "audio" or "gpu-fault")Sample(i<30?"warmup":"running",i+1);
                if(!controller.RuntimeAvailable)throw new Exception(controller.RuntimeStatus);
            }
        }catch(Exception e){errors.Add(e.ToString());}
        controller.Hide();Sample("end",actualCycles);Pump(10000);Sample("cooldown",actualCycles);
        var tasksRetained=controller.Adapter.Tasks.Count;settingsHost?.Close();controller.Dispose();Pump(1000);Sample("disposed",actualCycles);
        File.WriteAllText(Path.Combine(output,"result.json"),JsonSerializer.Serialize(new{scene,requestedCycles=count,actualCycles,durationSeconds,actualElapsedSeconds=elapsed.Elapsed.TotalSeconds,errors,controller.SurfaceCreates,controller.SurfaceReuses,monitor.GpuStatus,tasksRetained,samples,nativeLiveAfterDispose=AuroraRender.spectral_live(),scope="Isolated production UI/GPU, synthetic transfers, real elapsed time; no GC forced; audio test volume zero; no radio or iPhone"},new JsonSerializerOptions{WriteIndented=true}));
        app.Shutdown();return errors.Count==0?0:1;
    }
}

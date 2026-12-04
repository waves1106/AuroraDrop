// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;
namespace NekoDrop.Aurora;

public static class HarmonyStabilityValidation
{
    static void Pump(int ms){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
    public static int Run(string[] args){
        var output=args[Array.IndexOf(args,"--output")+1];Directory.CreateDirectory(output);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        var o=new AuroraOptions{Sound=false};o.Symphony.ArrivalSound=false;
        using var controller=new AuroraController(o,new(),new(),preview:true);
        var checks=new List<object>();var samples=new List<object>();var failures=new List<string>();
        void Check(string name,Action action){try{action();checks.Add(new{name,pass=true});}catch(Exception e){checks.Add(new{name,pass=false,error=e.ToString()});failures.Add(name);}}
        void Sample(int i){using var p=System.Diagnostics.Process.GetCurrentProcess();samples.Add(new{cycle=i,p.WorkingSet64,p.PrivateMemorySize64,p.HandleCount,live=AuroraRender.spectral_live()});}
        Check("100 actual GPU orb show/dispose cycles",()=>{for(var i=0;i<100;i++){controller.ShowSend(false);Pump(60);if(!controller.RuntimeAvailable||controller.FrameCount==0)throw new Exception("no rendered frames at "+i);controller.Hide();if(AuroraRender.spectral_live()!=0)throw new Exception("live surface after hide");if(i%10==0)Sample(i);}Sample(100);});
        Check("50 simulated transfer lifecycles",()=>{for(var i=0;i<50;i++){var id="lifecycle-"+i;controller.StartSend(id,"simulated peer",[]);controller.Feed(new(){["event"]="send",["id"]=id,["state"]="sending",["done"]=1,["total"]=2});controller.Feed(new(){["event"]="send",["id"]=id,["state"]="sent"});if(controller.Adapter.Tasks[id].Phase!=TaskPhase.Completed)throw new Exception(id);controller.Hide();}Sample(150);});
        Check("native DXGI_ERROR_DEVICE_RESET injection recreates GPU resources",()=>{controller.ShowSend(false);Pump(200);controller.InjectRenderFailure(unchecked((int)0x887A0007));Pump(1800);if(controller.RenderMetrics.All(m=>m.DeviceRestarts!=1)||!o.Enabled)throw new Exception("device reset recovery failed");});
        Check("render thread failure recovers without changing enabled preference",()=>{controller.InjectRenderFailure(unchecked((int)0x80004005));Pump(6500);if(!controller.RuntimeAvailable||!o.Enabled||controller.FrameCount==0)throw new Exception("controller recovery failed");controller.Hide();});
        Check("missing custom sound falls back to bundled resource",()=>{if(!File.Exists(AuroraOptions.ResolveSound(Path.Combine(output,"missing.wav"))))throw new Exception("missing bundled fallback");using var sound=new AuroraResonance(o);var calls=0;sound.Completion("silent",_=>calls++);if(calls!=1||sound.Status!="Idle")throw new Exception("muted visual callback failed");});
        controller.Hide();GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();Pump(1500);Sample(200);app.Shutdown();
        File.WriteAllText(Path.Combine(output,"stability.json"),JsonSerializer.Serialize(new{scope="short local GPU and synthetic lifecycle tests; no real transfers or long soak",checks,samples,failures},new JsonSerializerOptions{WriteIndented=true}));return failures.Count==0?0:1;
    }
}

// SPDX-License-Identifier: GPL-2.0-only
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using NekoDrop;
using NekoDrop.Aurora;
namespace NekoDrop.Diagnostics;

// Isolated production controller, native GPU windows and OS input. No protocol engine.
public static class PickerHarness
{
    [STAThread] public static int Main(string[] args){
        if(args.Length>0&&args[0]=="--driver"){
            var result=1;var thread=new Thread(()=>result=NativePickerDriver.Run(int.Parse(args[1]),int.Parse(args[2]),args[3]));
            thread.SetApartmentState(ApartmentState.MTA);thread.Start();thread.Join();return result;
        }
        return Run(args);
    }
    static int Retained(AuroraController c)=>(int)(typeof(AuroraController).GetProperty("RetainedSurfaces",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!.GetValue(c)!);
    sealed class AutomationToolException(string message):Exception(message);
    delegate bool EnumProc(IntPtr h,IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc callback,IntPtr p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder text,int size);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr extra);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point point);
    static void Click(double x,double y){if(!SetCursorPos((int)x,(int)y))throw new InvalidOperationException("OS refused cursor movement; interactive desktop unavailable");Pump(100);mouse_event(2,0,0,0,UIntPtr.Zero);Pump(80);mouse_event(4,0,0,0,UIntPtr.Zero);}
    static List<IntPtr> Dialogs(){var result=new List<IntPtr>();EnumWindows((h,_)=>{GetWindowThreadProcessId(h,out var pid);var name=new System.Text.StringBuilder(128);GetClassName(h,name,128);if(pid==Environment.ProcessId&&name.ToString()=="#32770")result.Add(h);return true;},IntPtr.Zero);return result;}
    static void Pump(int ms){var frame=new DispatcherFrame();var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};timer.Start();Dispatcher.PushFrame(frame);}
    public static int Run(string[] args){
        var output=Path.GetFullPath(args[Array.IndexOf(args,"--output")+1]);if(Directory.Exists(output))throw new InvalidOperationException("Use a fresh output directory");Directory.CreateDirectory(output);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var files=new ObservableCollection<string>();
        var startup=new Window{Width=1,Height=1,ShowInTaskbar=false,Opacity=0};startup.Show();startup.Close();
        var o=new AuroraOptions{Sound=false};o.Symphony.ArrivalSound=false;
        var fixtureDirectory=Path.Combine(output,"中文 文件夹");Directory.CreateDirectory(fixtureDirectory);
        var firstFile=Path.Combine(fixtureDirectory,"单个 文件.txt");var secondFile=Path.Combine(fixtureDirectory,"多选 文件 二.txt");File.WriteAllText(firstFile,"fixture one");File.WriteAllText(secondFile,"fixture two");
        var selections=args.Contains("--select-files");var cyclesIndex=Array.IndexOf(args,"--cycles");var cycles=cyclesIndex>=0?int.Parse(args[cyclesIndex+1]):30;
        var si=new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false,CreateNoWindow=true};
        foreach(var a in new[]{"--driver",Environment.ProcessId.ToString(),cycles.ToString(),output})si.ArgumentList.Add(a);
        using var driver=System.Diagnostics.Process.Start(si)??throw new Exception("UIA driver launch failed");
        var driverResponses=new List<JsonElement>();var classifications=new List<string>();
        var fakeSends=0;var targets=new ObservableCollection<Device>{new(){Id="fixture-target",Name="模拟目标（无网络）"}};
        using var controller=new AuroraController(o,files,targets,send:_=>fakeSends++,preview:true);
        using var monitor=new ResourceMonitor();var resources=new List<ResourceMonitor.Sample>();

        var results=new List<object>();var errors=new List<string>();var observedPanels=new HashSet<Window>();
        var samples=new List<object>();
        void Sample(){using var p=System.Diagnostics.Process.GetCurrentProcess();samples.Add(new{time=DateTimeOffset.Now,p.WorkingSet64,p.PrivateMemorySize64,p.HandleCount,frames=controller.FrameCount,live=AuroraRender.spectral_live()});}
        try {
            for(var cycle=0;cycle<cycles;cycle++){
                files.Clear();controller.ShowSend(false);controller.Raise();Pump(550);
                var rect=controller.InteractiveBounds;
                var observed=Application.Current.Windows.OfType<Window>().First(w=>new System.Windows.Interop.WindowInteropHelper(w).Handle.ToInt64()==controller.InteractiveWindowHandle);
                if(observedPanels.Add(observed)){
                    observed.PreviewMouseDown+=(_,e)=>File.AppendAllText(Path.Combine(output,"mouse.txt"),$"down {e.OriginalSource} at {e.GetPosition(observed)}\n");
                    observed.PreviewMouseUp+=(_,e)=>File.AppendAllText(Path.Combine(output,"mouse.txt"),$"up {e.OriginalSource} at {e.GetPosition(observed)}\n");
                }
                // Arrow, label and plain orb body at distinct physical screen positions.
                var point=cycle%3;var x=rect.Left+rect.Width*(point==2?.78:.5);var y=rect.Top+rect.Height*(point==0?.35:point==1?.53:.45);
                var closed=false;var dialogCount=0;var visible=false;var selection=selections?cycle%4:0;var expected=selection==2?new[]{firstFile,secondFile}:selection is 1 or 3?new[]{firstFile}:Array.Empty<string>();
                var cancel=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};var deadline=System.Diagnostics.Stopwatch.StartNew();
                var response=Path.Combine(output,$"response-{cycle:D3}.json");
                cancel.Tick+=(_,_)=>{
                    var dialogs=Dialogs();if(dialogs.Count>0&&dialogCount==0){dialogCount=dialogs.Count;visible=dialogs.Count==1&&GetForegroundWindow()==dialogs[0];}
                    if(deadline.Elapsed.TotalSeconds>15){NativePickerDriver.CloseOwned(Environment.ProcessId);}
                };
                var request=Path.Combine(output,$"request-{cycle:D3}.json");
                File.WriteAllText(request+".tmp",JsonSerializer.Serialize(new NativePickerDriver.Request(cycle,expected)));File.Move(request+".tmp",request);
                controller.Capture(Path.Combine(output,"cycle-"+cycle));
                File.AppendAllText(Path.Combine(output,"hit-test.txt"),$"cycle={cycle} rect={rect} point={x},{y} windowAtPoint={WindowFromPoint(new((int)x,(int)y))} panel={controller.InteractiveWindowHandle}\n");
                cancel.Start();Click(x,y);Pump(400);cancel.Stop();
                var responseDeadline=System.Diagnostics.Stopwatch.StartNew();while(!File.Exists(response)&&responseDeadline.Elapsed.TotalSeconds<2)Pump(50);
                if(!File.Exists(response))throw new AutomationToolException("UIA driver timed out; native dialogs closed by watchdog");
                using(var doc=JsonDocument.Parse(File.ReadAllText(response))){var r=doc.RootElement.Clone();driverResponses.Add(r);if(!r.GetProperty("pass").GetBoolean())throw new AutomationToolException(r.ToString());dialogCount=r.GetProperty("nativeDialogs").GetInt32();visible=r.GetProperty("foreground").GetBoolean();closed=true;}

                if(!closed||dialogCount!=1||!visible||controller.Ui!=(expected.Length==0?UiPhase.SendOrb:UiPhase.SendReady))throw new Exception($"cycle {cycle}: point={point}, dialogs={dialogCount}, foreground={visible}, ui={controller.Ui}");
                if(!files.OrderBy(x=>x).SequenceEqual(expected.OrderBy(x=>x)))throw new Exception("Selected file list differs from native selection");
                resources.Add(monitor.Take("picker","running",cycle+1,Retained(controller)));
                var panel=Application.Current.Windows.OfType<Window>().First(w=>new System.Windows.Interop.WindowInteropHelper(w).Handle.ToInt64()==controller.InteractiveWindowHandle);
                IEnumerable<DependencyObject> Walk(DependencyObject node){yield return node;for(var i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(node);i++)foreach(var child in Walk(System.Windows.Media.VisualTreeHelper.GetChild(node,i)))yield return child;}
                panel.UpdateLayout();
                var buttons=Walk((DependencyObject)panel.Content).OfType<Button>().ToArray();
                var hide=buttons.FirstOrDefault(b=>b.Content?.ToString()==(expected.Length==0?"收起":"关闭"));
                if(hide is null){controller.Capture(Path.Combine(output,"missing-button-"+cycle));throw new AutomationToolException("Collapse locator failed; available buttons: "+string.Join(" | ",buttons.Select(b=>b.Content?.ToString())));}
                var pos=hide.PointToScreen(new Point(hide.ActualWidth/2,hide.ActualHeight/2));Click(pos.X,pos.Y);Pump((int)(Math.Clamp(o.IntelligenceGlow.DissolveSeconds,.15,2)*1000)+600);
                if(controller.Ui!=UiPhase.Hidden)throw new Exception("mouse collapse failed");
                results.Add(new{cycle=cycle+1,target=point==0?"arrow":point==1?"text":"orb body",nativeDialogs=dialogCount,foreground=visible,cancelled=expected.Length==0,selected=expected,verifiedFileList=true,collapsed=true});Sample();
            }
        }catch(Exception e){classifications.Add(e is AutomationToolException?"AutomationToolFailure":"ProductOrEnvironmentAssertionFailure");errors.Add(e.ToString());}
        File.WriteAllText(Path.Combine(output,"stop-driver"),"complete");
        if(!driver.WaitForExit(2000)){driver.Kill();driver.WaitForExit();}
        controller.Hide();Pump(10000);resources.Add(monitor.Take("picker","cooldown",cycles,Retained(controller)));controller.Dispose();
        File.WriteAllText(Path.Combine(output,"interaction.json"),JsonSerializer.Serialize(new{scope="Isolated production controller + real Windows mouse input + actual common dialogs; no real transfer",pickerCycles=results,errors,classifications,driverResponses,productionAssembly=typeof(AuroraController).Assembly.Location,samples,resources,monitor.GpuStatus,fakeSends,liveAfterDispose=AuroraRender.spectral_live()},new JsonSerializerOptions{WriteIndented=true}));
        app.Shutdown();return errors.Count==0?0:1;
    }
}

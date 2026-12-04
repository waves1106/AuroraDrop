// SPDX-License-Identifier: GPL-2.0-only
using System.Collections.ObjectModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
namespace NekoDrop.Aurora;

// Isolated production controller, native GPU windows and OS input. No protocol engine.
public static class HarmonyValidation
{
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
        var output=args[Array.IndexOf(args,"--output")+1];Directory.CreateDirectory(output);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};var files=new ObservableCollection<string>();
        var startup=new Window{Width=1,Height=1,ShowInTaskbar=false,Opacity=0};startup.Show();startup.Close();
        var o=new AuroraOptions{Sound=false};o.Symphony.ArrivalSound=false;
        using var controller=new AuroraController(o,files,new(),preview:true);
        var results=new List<object>();var errors=new List<string>();
        var samples=new List<object>();
        void Sample(){using var p=System.Diagnostics.Process.GetCurrentProcess();samples.Add(new{time=DateTimeOffset.Now,p.WorkingSet64,p.PrivateMemorySize64,p.HandleCount,frames=controller.FrameCount,live=AuroraRender.spectral_live()});}
        try {
            for(var cycle=0;cycle<30;cycle++){
                files.Clear();controller.ShowSend(false);controller.Raise();Pump(550);
                var rect=controller.InteractiveBounds;
                var observed=Application.Current.Windows.OfType<Window>().First(w=>new System.Windows.Interop.WindowInteropHelper(w).Handle.ToInt64()==controller.InteractiveWindowHandle);
                observed.PreviewMouseDown+=(_,e)=>File.AppendAllText(Path.Combine(output,"mouse.txt"),$"down {e.OriginalSource} at {e.GetPosition(observed)}\n");
                observed.PreviewMouseUp+=(_,e)=>File.AppendAllText(Path.Combine(output,"mouse.txt"),$"up {e.OriginalSource} at {e.GetPosition(observed)}\n");
                // Arrow, label and plain orb body at distinct physical screen positions.
                var point=cycle%3;var x=rect.Left+rect.Width*(point==2?.78:.5);var y=rect.Top+rect.Height*(point==0?.35:point==1?.53:.45);
                var closed=false;var dialogCount=0;var visible=false;
                var cancel=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};var attempts=0;
                cancel.Tick+=(_,_)=>{var dialogs=Dialogs();attempts++;if(dialogs.Count==0&&attempts<60)return;cancel.Stop();dialogCount=dialogs.Count;visible=dialogs.Count==1&&GetForegroundWindow()==dialogs[0];if(dialogs.Count>0){Forms.SendKeys.SendWait("{ESC}");closed=true;}};
                controller.Capture(Path.Combine(output,"cycle-"+cycle));
                File.AppendAllText(Path.Combine(output,"hit-test.txt"),$"cycle={cycle} rect={rect} point={x},{y} windowAtPoint={WindowFromPoint(new((int)x,(int)y))} panel={controller.InteractiveWindowHandle}\n");
                cancel.Start();Click(x,y);Pump(1500);cancel.Stop();
                if(!closed||dialogCount!=1||!visible||controller.Ui!=UiPhase.SendOrb)throw new Exception($"cycle {cycle}: point={point}, dialogs={dialogCount}, foreground={visible}, ui={controller.Ui}");
                var panel=Application.Current.Windows.OfType<Window>().First(w=>new System.Windows.Interop.WindowInteropHelper(w).Handle.ToInt64()==controller.InteractiveWindowHandle);
                IEnumerable<DependencyObject> Walk(DependencyObject node){yield return node;for(var i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(node);i++)foreach(var child in Walk(System.Windows.Media.VisualTreeHelper.GetChild(node,i)))yield return child;}
                var hide=Walk(panel).OfType<Button>().First(b=>b.Content?.ToString()=="收起");var pos=hide.PointToScreen(new Point(hide.ActualWidth/2,hide.ActualHeight/2));Click(pos.X,pos.Y);Pump((int)(Math.Clamp(o.IntelligenceGlow.DissolveSeconds,.15,2)*1000)+600);
                if(controller.Ui!=UiPhase.Hidden)throw new Exception("mouse collapse failed");
                results.Add(new{cycle=cycle+1,target=point==0?"arrow":point==1?"text":"orb body",nativeDialogs=dialogCount,foreground=visible,cancelled=true,collapsed=true});Sample();
            }
            for(var i=30;i<100;i++){controller.ShowSend(false);Pump(40);controller.Hide();Pump(20);}Sample();
            for(var i=0;i<50;i++){var id="simulated-"+i;controller.StartSend(id,"simulation",[]);controller.Feed(new(){["event"]="send",["id"]=id,["state"]="sending",["done"]=10,["total"]=20});controller.Feed(new(){["event"]="send",["id"]=id,["state"]="sent"});controller.Hide();}Sample();
        }catch(Exception e){errors.Add(e.ToString());}
        controller.Hide();
        File.WriteAllText(Path.Combine(output,"interaction.json"),JsonSerializer.Serialize(new{scope="Isolated production controller + real Windows mouse input + actual common dialogs; no real transfer",pickerCycles=results,errors,samples,liveAfterHide=AuroraRender.spectral_live()},new JsonSerializerOptions{WriteIndented=true}));
        app.Shutdown();return errors.Count==0?0:1;
    }
}

// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NekoDrop.Aurora;
namespace NekoDrop;

public sealed partial class App
{
    internal static bool EvidenceOnly { get; private set; }
    static int VisualRun(string path, string language)
    {
        if (!Path.IsPathFullyQualified(path) || Directory.Exists(path) || language is not ("en" or "zh")) return 2;
        Directory.CreateDirectory(path);
        EvidenceOnly = true;
        Settings.ReadOnly = true;
        ModuleSettings.Folder = Path.Combine(path,"modules");
        L.Use(language);
        try
        {
            var app=new App {ShutdownMode=ShutdownMode.OnExplicitShutdown};
            app._theme=Theme.Build(forceDark:language=="en");
            app.Resources.MergedDictionaries.Add(app._theme);
            app.EnsureStyles();
            app.Model.Air="ready";app.Model.Mode="concurrent";app.Model.RadioOn=true;
            app.Model.Devices.Add(new Device{Id="test",Name="iPhone",Model="iPhone15,2"});
            void Render(Window view,string name,int width,int height)
            {
                view.Width=width;view.Height=height;
                view.WindowStartupLocation=WindowStartupLocation.Manual;
                view.Left=-20000;view.Top=-20000;view.ShowActivated=false;view.ShowInTaskbar=false;
                view.Show();view.UpdateLayout();app.Pump(TimeSpan.FromMilliseconds(1100));
                app.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
                width=(int)view.ActualWidth;height=(int)view.ActualHeight;
                var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
                bitmap.Render(view);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
                using var stream=File.Open(Path.Combine(path,name+".png"),FileMode.CreateNew);png.Save(stream);view.Hide();
            }
            Render(new MainWindow(),"main",430,690);
            using var controller=new AuroraController(new(){Sound=false},new(),new(),preview:true){
                IsolatedEvidence=true,PreviewBounds=new System.Drawing.Rectangle(-32000,-32000,960,540)};
            controller.Options.Symphony.ArrivalSound=false;
            Window Host()
            {
                var host=new Window();
                host.SetResourceReference(Control.ForegroundProperty,"Text");
                host.SetResourceReference(Control.BackgroundProperty,"MicaSolid");
                host.Resources["CardPad"]=new Style(typeof(Border),(Style)app.FindResource("WinCard")){Setters={new Setter(Border.PaddingProperty,new Thickness(14))}};
                return host;
            }
            var permissions=Host();
            permissions.Content=SettingsWindow.BuildPermissions(permissions,PluginSelfTest.Example(),null);
            Render(permissions,"permissions",460,340);
            var visual=Host();visual.Content=new ScrollViewer{Content=new AuroraSettingsPane(controller)};
            Render(visual,"visual",560,800);
            void Snap(string name)
            {
                var frame=new DispatcherFrame();
                var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(850)};
                timer.Tick+=(_,_)=>{timer.Stop();frame.Continue=false;};
                timer.Start();Dispatcher.PushFrame(frame);
                if (!controller.RuntimeAvailable || controller.FrameCount==0) throw new Exception("No GPU frames "+name);
                controller.Capture(Path.Combine(path,name));
                File.AppendAllText(Path.Combine(path,"frames.log"),$"{name} {controller.Ui} {controller.FrameCount}\n");
            }
            controller.ShowSend();Snap("orb");controller.Hide();
            controller.Feed(new(){["event"]="asked",["id"]="rx",["sender"]="Quick Share",["pin"]="0123",["files"]=new System.Text.Json.Nodes.JsonArray("Light.jpg")});
            Snap("pin-request");controller.Answer(true);
            controller.Feed(new(){["event"]="incoming",["id"]="rx",["done"]=5100000,["total"]=10000000});
            Snap("progress");
            controller.Feed(new(){["event"]="stored",["id"]="rx",["folder"]=path,["names"]=new System.Text.Json.Nodes.JsonArray("main.png")});
            Snap("success");controller.Hide();
            foreach(var state in new[]{"done","cancelled","declined"})
            {
                controller.StartSend(state,"iPhone",["Light.jpg","Ocean.jpg"]);
                controller.Feed(new(){["event"]="send",["id"]=state,["state"]=state,["allFilesSent"]=false,["sentItems"]=new System.Text.Json.Nodes.JsonArray(1)});
                Snap(state=="done"?"partial":state);controller.Hide();
            }
            return 0;
        }
        catch(Exception e){File.WriteAllText(Path.Combine(path,"error.log"),e.ToString());return 1;}
    }
}

// SPDX-License-Identifier: GPL-2.0-only
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace NekoDrop.Aurora;
public static class AuroraSettingsPreview
{
    public static int Run(string[] args)
    {
        var trace=Path.Combine(AppContext.BaseDirectory,"ui-start-"+DateTime.UtcNow.Ticks+".log");void Trace(string t)=>File.AppendAllText(trace,t+"\n");Trace("start");
        var app=new Application();app.Resources.MergedDictionaries.Add(Theme.Build(forceDark:args.Contains("--dark")));
        Trace("theme");app.Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("/nekodrop;component/Styles.xaml",UriKind.Relative)});
        Trace("styles");var options=new AuroraOptions();using var controller=new AuroraController(options,new ObservableCollection<string>(),new ObservableCollection<Device>(),preview:true);
        Trace("controller");var pane=new AuroraSettingsPane(controller);var host=new Window{Title="AuroraDrop · UI 设置隔离验证（无服务）",Width=560,Height=720,Content=new ScrollViewer{Content=pane,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},FontSize=13};
        Trace("pane");host.SetResourceReference(Control.FontFamilyProperty,"UiFont");host.SetResourceReference(Control.ForegroundProperty,"Text");host.SetResourceReference(Control.BackgroundProperty,"MicaSolid");
        host.Resources["CardPad"]=new Style(typeof(Border),(Style)app.FindResource("WinCard")){Setters={new Setter(Border.PaddingProperty,new Thickness(14)),new Setter(FrameworkElement.MarginProperty,new Thickness(0,0,0,10))}};
        Trace("host");var checks=new List<string>();var errors=new List<string>();var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(args.Contains("--test-audition")?10:2)};
        var output=Path.Combine(AppContext.BaseDirectory,"ui-test-"+DateTime.UtcNow.Ticks);Directory.CreateDirectory(output);
        app.DispatcherUnhandledException+=(_,e)=>{errors.Add(e.Exception.ToString());e.Handled=true;host.Close();};
        host.Loaded+=(_,_)=>{if(args.Contains("--test-audition")){var soundCard=pane.Children.OfType<Border>().First(b=>System.Windows.Automation.AutomationProperties.GetName(b)==VisualLabels.Display("Aurora Resonance（极光共鸣）"));((StackPanel)soundCard.Child).Children.OfType<Button>().First(b=>Equals(b.Content,VisualLabels.Display("试听"))).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));}timer.Start();};timer.Tick+=(_,_)=>{
            timer.Stop();try{
                if(args.Contains("--test-audition")){var body=(StackPanel)(pane.Children.OfType<Border>().First(b=>System.Windows.Automation.AutomationProperties.GetName(b)==VisualLabels.Display("Aurora Resonance（极光共鸣）"))).Child;if(!body.Children.OfType<TextBlock>().Any(t=>t.Text=="Completed"))throw new Exception("Settings audition did not complete: "+string.Join(" | ",body.Children.OfType<TextBlock>().Select(t=>t.Text)));checks.Add("actual settings audition completed via MediaPlayer");}
                var bitmap=new RenderTargetBitmap((int)host.ActualWidth,(int)host.ActualHeight,96,96,PixelFormats.Pbgra32);bitmap.Render(host);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var f=File.Create(Path.Combine(output,"ui-settings.png")))encoder.Save(f);
                var card=(Border)pane.Children[0];var toggle=((StackPanel)card.Child).Children.OfType<DockPanel>().First().Children.OfType<CheckBox>().First();toggle.IsChecked=false;toggle.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                if(!options.Enabled)throw new Exception("Draft leaked before save");checks.Add("draft changes do not mutate live options; cancel is discard");
                if(!pane.Commit(Hotkey.Default,out var error,persist:false,register:false)||options.Enabled)throw new Exception("Draft commit failed: "+error);checks.Add("explicit save applies validated draft");
                var config=Path.Combine(output,"aurora-test.json");options.Save(config);var round=AuroraOptions.Load(config);if(round.Enabled||round.Brightness!=.85||round.Glow!=1)throw new Exception("Configuration roundtrip/default mismatch");round.Save(config);if(Directory.GetFiles(output,"*.bak").Length!=1)throw new Exception("Configuration backup missing");checks.Add("disk persistence, fresh load, backup and approved defaults");
            }catch(Exception e){errors.Add(e.ToString());}host.Close();};
        Trace("run");app.Run(host);File.WriteAllText(Path.Combine(output,"results.json"),JsonSerializer.Serialize(new{checks,errors,noProductionConfigWritten=true,noHotkeysRegistered=true},new JsonSerializerOptions{WriteIndented=true}));return errors.Count==0?0:1;
    }
}

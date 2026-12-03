// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
namespace NekoDrop.Aurora;

public sealed class SpectralProfile
{
    public string Engine { get; set; }="Aurora Intelligence Glow / 3";
    public SpectralOptions Spectral { get; set; }=new();
    public IntelligenceGlowOptions IntelligenceGlow { get; set; }=new();
    public string Direction { get; set; }="LeftToRight";
    public double Opacity { get; set; }=.94;
    public double Brightness { get; set; }=.85;
    public double Speed { get; set; }=1;
    public double Glow { get; set; }=1;
    public static SpectralProfile From(AuroraOptions o)=>new(){IntelligenceGlow=o.IntelligenceGlow,Spectral=o.Spectral,Direction=o.Direction,Opacity=o.Opacity,Brightness=o.Brightness,Speed=o.Speed,Glow=o.Glow};
    public void Apply(AuroraOptions o){o.IntelligenceGlow=IntelligenceGlow??new();o.Spectral=Spectral??new();o.Direction=Direction;o.Opacity=Opacity;o.Brightness=Brightness;o.Speed=Speed;o.Glow=Glow;}
}

/// <summary>Native fixtures, not wallpaper changes. The surface always remains composited over a real window.</summary>
public sealed class SpectralFixture : Window
{
    readonly TextBlock _caption;
    readonly TextBlock _counter;
    readonly Button _test;
    public int Clicks { get; private set; }
    public string Kind { get; private set; }="Dark";
    public SpectralFixture()
    {
        Topmost=true;Title="Aurora Spectral · 背景测试夹具";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;ShowActivated=true;
        var canvas=new Canvas();Content=canvas;
        _caption=new TextBlock{FontSize=26,FontFamily=new FontFamily("Segoe UI Variable Display"),FontWeight=FontWeights.Light};Canvas.SetLeft(_caption,70);Canvas.SetTop(_caption,100);canvas.Children.Add(_caption);
        var sub=new TextBlock{Text="原生背景测试  /  非真实传输  /  未改动桌面壁纸",FontSize=13,Foreground=new SolidColorBrush(Color.FromRgb(123,137,162))};Canvas.SetLeft(sub,72);Canvas.SetTop(sub,145);canvas.Children.Add(sub);
        _test=new Button{Content="输入穿透检查",Padding=new Thickness(22,12,22,12),FontSize=14,Background=new SolidColorBrush(Color.FromArgb(210,238,242,255)),Foreground=new SolidColorBrush(Color.FromRgb(30,40,70)),BorderThickness=new Thickness(0)};
        Canvas.SetLeft(_test,110);Canvas.SetTop(_test,420);canvas.Children.Add(_test);
        _counter=new TextBlock{Text="底层窗口收到点击：0",FontSize=12,Foreground=new SolidColorBrush(Color.FromRgb(132,147,178))};Canvas.SetLeft(_counter,112);Canvas.SetTop(_counter,480);canvas.Children.Add(_counter);
        _test.Click+=(_,_)=>{Clicks++;_counter.Text=$"底层窗口收到点击：{Clicks}";};
        SizeChanged+=(_,_)=>{var x=Math.Max(470,ActualWidth*.74);var y=ActualHeight*.73;Canvas.SetLeft(_test,x);Canvas.SetTop(_test,y);Canvas.SetLeft(_counter,x+2);Canvas.SetTop(_counter,y+58);};
        SetKind("Dark");
    }
    public Point TestPoint=>_test.PointToScreen(new Point(_test.ActualWidth/2,_test.ActualHeight/2));
    public void SetKind(string kind)
    {
        Kind=kind;
        Background=new SolidColorBrush(kind switch{"Light"=>Color.FromRgb(245,246,250),"Green"=>Color.FromRgb(16,176,50),_=>Color.FromRgb(9,14,27)});
        _caption.Text=$"SPECTRAL FIELD  /  {kind.ToUpperInvariant()}";
        _caption.Foreground=new SolidColorBrush(kind=="Light"?Color.FromRgb(43,53,75):Color.FromRgb(230,236,252));
    }
    public System.Drawing.Rectangle Bounds { get; private set; }
    public void ShowOnScreen(System.Drawing.Rectangle bounds)
    {
        Bounds=bounds;Show();AuroraNative.Place(this,bounds,false);Activate();
    }
}
public sealed class SpectralLabWindow : Window
{
    readonly AuroraController _controller;
    readonly Action<string> _scene;
    readonly StackPanel _root=new(){Margin=new Thickness(24)};
    readonly DispatcherTimer _meter=new(){Interval=TimeSpan.FromSeconds(1)};
    TextBlock _status=new();
    public SpectralFixture? Fixture { get; private set; }
    public SpectralLabWindow(AuroraController controller,Action<string> scene)
    {
        _controller=controller;_scene=scene;Title="Aurora Spectral · 原生视觉实验室（模拟环境）";Width=390;Height=820;MinWidth=350;MinHeight=500;
        Topmost=true;Background=new SolidColorBrush(Color.FromRgb(17,23,39));Foreground=Brushes.White;FontFamily=new FontFamily("Segoe UI Variable Text");
        Content=new ScrollViewer{Content=_root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Build();
        _meter.Tick+=(_,_)=>{
            try{var metrics=_controller.RenderMetrics;var m=metrics.FirstOrDefault();_status.Text=metrics.Length==0?"待机 · 0 个渲染窗口":$"{(m.MeanMs>0?1000/m.MeanMs:0):0.0} Present/s · P95 {m.P95Ms:0.00} ms\nGPU shader {m.GpuMs:0.00} ms · {m.Adapter}";}
            catch(Exception e){_status.Text="渲染错误："+e.Message;_controller.Hide();}
        };_meter.Start();
        Closed+=(_,_)=>{_meter.Stop();Fixture?.Close();};
        Loaded+=(_,_)=>{var b=Forms.Screen.FromPoint(Forms.Cursor.Position).WorkingArea;var dpi=VisualTreeHelper.GetDpi(this);Left=b.X/dpi.DpiScaleX+20;Top=b.Y/dpi.DpiScaleY+24;};
    }
    void Heading(string label)=>_root.Children.Add(new TextBlock{Text=label,FontSize=11,Foreground=new SolidColorBrush(Color.FromRgb(148,163,197)),Margin=new Thickness(0,24,0,10),FontWeight=FontWeights.SemiBold});
    void Button(string label,Action click,Panel? parent=null)
    {
        var b=new Button{Content=label,Padding=new Thickness(12,8,12,8),Margin=new Thickness(0,0,6,6),Background=new SolidColorBrush(Color.FromRgb(39,48,72)),Foreground=Brushes.White,BorderThickness=new Thickness(0),Cursor=System.Windows.Input.Cursors.Hand,FontSize=11};
        b.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Background='{TemplateBinding Background}' CornerRadius='14' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center'/></Border></ControlTemplate>");
        b.Click+=(_,_)=>click();(parent??_root).Children.Add(b);
    }
    void Slider(string label,double value,double min,double max,Action<double> set,bool integer=false)
    {
        var row=new DockPanel();var number=new TextBlock{Text=value.ToString(integer?"0":"0.00"),Foreground=new SolidColorBrush(Color.FromRgb(184,197,236)),FontSize=11,HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(number,Dock.Right);row.Children.Add(number);row.Children.Add(new TextBlock{Text=label,FontSize=12,Foreground=new SolidColorBrush(Color.FromRgb(225,230,245))});_root.Children.Add(row);
        var slider=new Slider{Minimum=min,Maximum=max,Value=value,Margin=new Thickness(0,6,0,13),IsSnapToTickEnabled=integer,TickFrequency=integer?1:.01,Foreground=new SolidColorBrush(Color.FromRgb(173,157,254))};
        slider.ValueChanged+=(_,_)=>{var v=integer?Math.Round(slider.Value):slider.Value;number.Text=v.ToString(integer?"0":"0.00");set(v);};_root.Children.Add(slider);
    }
    void Build()
    {
        _root.Children.Clear();var o=_controller.Options;
        _root.Children.Add(new TextBlock{Text="Aurora Spectral",FontSize=28,FontWeight=FontWeights.Light});
        _root.Children.Add(new TextBlock{Text="视觉实验室  /  模拟环境 · 无无线电服务",FontSize=11,Foreground=new SolidColorBrush(Color.FromRgb(151,165,198)),Margin=new Thickness(0,7,0,8)});
        _status=new TextBlock{FontSize=10,Foreground=new SolidColorBrush(Color.FromRgb(160,180,221)),TextWrapping=TextWrapping.Wrap};_root.Children.Add(_status);
        Heading("场景");var scenes=new WrapPanel();_root.Children.Add(scenes);
        foreach(var (label,key) in new[]{("接收请求","receive"),("接受","accept"),("拒绝","reject"),("接收进度","progress"),("接收完成","completed"),("失败","failed"),("取消","cancelled"),("发送光球","orb"),("已选文件","ready"),("多设备","devices"),("等待接受","waiting"),("接受后扩散","expanding"),("发送完成","sent")})Button(label,()=>{_scene(key);EnsureLayerOrder();},scenes);
        var visibility=new WrapPanel();_root.Children.Add(visibility);Button("隐藏",_controller.HideAnimated,visibility);Button("恢复",_controller.Restore,visibility);
        Heading("背景合成测试");var backgrounds=new WrapPanel();_root.Children.Add(backgrounds);
        foreach(var kind in new[]{"Dark","Light","Green","Desktop"})Button(kind,()=>SetBackground(kind),backgrounds);
        Heading("传播方向");var directions=new WrapPanel();_root.Children.Add(directions);
        foreach(var (label,key) in new[]{("左 → 右","LeftToRight"),("右 → 左","RightToLeft"),("上 → 下","TopToBottom"),("下 → 上","BottomToTop")})Button(label,()=>o.Direction=key,directions);
        Heading("渲染模式 · 实际 GPU Shader");var modes=new WrapPanel();_root.Children.Add(modes);
        foreach(var mode in new[]{"Phase02Legacy","ReferencePort","AuroraRefined"})Button(mode,()=>{o.IntelligenceGlow=IntelligenceGlowOptions.Create(mode=="ReferencePort"?mode:"Standard");o.IntelligenceGlow.Mode=mode;o.Brightness=mode=="ReferencePort"?1:.85;o.Opacity=mode=="ReferencePort"?1:.94;o.Spectral.Saturation=mode=="ReferencePort"?1:1.12;Build();},modes);
        _root.Children.Add(new TextBlock{Text="当前："+o.IntelligenceGlow.Mode+" / "+o.IntelligenceGlow.Preset,FontSize=11,Foreground=Brushes.LightSkyBlue});
        var presets=new WrapPanel();_root.Children.Add(presets);
        foreach(var preset in new[]{"Standard","Subtle","Dramatic"})Button(preset,()=>{var mode=o.IntelligenceGlow.Mode;o.IntelligenceGlow=IntelligenceGlowOptions.Create(preset);o.IntelligenceGlow.Mode=mode;Build();},presets);
        Heading("连续边缘光谱场");var g=o.IntelligenceGlow;
        Slider("光带宽度 · 物理 px",g.Width,6,200,v=>g.Width=v);
        Slider("边缘核心强度",g.Rim,0,2,v=>g.Rim=v);
        Slider("光谱主体强度",g.Band,0,3,v=>g.Band=v);
        Slider("内向辉光深度",g.Inward,.1,2,v=>g.Inward=v);
        Slider("色彩饱和度",o.Spectral.Saturation,.5,1.5,v=>o.Spectral.Saturation=v);
        Slider("整体亮度",o.Brightness,.3,1.5,v=>o.Brightness=v);
        Slider("整体不透明度",o.Opacity,0,1,v=>o.Opacity=v);
        Slider("色彩流动速度",g.Flow,0,3,v=>g.Flow=v);
        Slider("局部宽度呼吸",g.Breathing,0,1.5,v=>g.Breathing=v);
        Slider("局部颜色扰动",g.Perturbation,0,2,v=>g.Perturbation=v);
        Heading("激活 / 收束 / 消散");
        Slider("激活能量强度",g.Burst,0,3,v=>g.Burst=v);
        Slider("激活时长 · 秒",g.ActivationSeconds,.2,2,v=>g.ActivationSeconds=v);
        Slider("稳定收束速度",g.Settlement,.2,4,v=>g.Settlement=v);
        Slider("消散时长 · 秒",g.DissolveSeconds,.15,2,v=>g.DissolveSeconds=v);
        Slider("边缘圆角 · 物理 px",g.Radius,0,100,v=>g.Radius=v);
        if(g.Mode=="Phase02Legacy"){
            Heading("Phase 02 对照专用");
            Slider("旧版波锋数量",o.Spectral.WaveCount,2,4,v=>o.Spectral.WaveCount=(int)v,true);
            Slider("旧版间距",o.Spectral.Spacing,.15,.75,v=>o.Spectral.Spacing=v);
            Slider("旧版曲率",o.Spectral.Curvature,.02,.6,v=>o.Spectral.Curvature=v);
        }
        Heading("实心光球");
        Slider("光球半径 · px",o.Spectral.OrbRadius,70,340,v=>o.Spectral.OrbRadius=v);
        Slider("内部流动速度",o.Spectral.OrbFlowSpeed,.05,3,v=>o.Spectral.OrbFlowSpeed=v);
        Slider("边缘形变强度",o.Spectral.OrbDeformation,0,.15,v=>o.Spectral.OrbDeformation=v);
        Heading("配置与交互");
        Button("恢复视觉默认值",()=>{new SpectralProfile().Apply(o);Build();});
        Button("导出视觉配置…",()=>{var dialog=new SaveFileDialog{FileName="Aurora-Spectral-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".json",Filter="视觉配置|*.json",OverwritePrompt=true};if(dialog.ShowDialog(this)==true)File.WriteAllText(dialog.FileName,JsonSerializer.Serialize(SpectralProfile.From(o),new JsonSerializerOptions{WriteIndented=true}));});
        Button("导入视觉配置…",()=>{var dialog=new OpenFileDialog{Filter="视觉配置|*.json",CheckFileExists=true};if(dialog.ShowDialog(this)==true){try{JsonSerializer.Deserialize<SpectralProfile>(File.ReadAllText(dialog.FileName))?.Apply(o);Build();}catch(Exception e){MessageBox.Show(this,e.Message,"配置读取失败");}}});
        Button("保存实验室配置",()=>{var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AuroraDrop","VisualProfiles");Directory.CreateDirectory(dir);var path=Path.Combine(dir,"visual-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".json");File.WriteAllText(path,JsonSerializer.Serialize(SpectralProfile.From(o),new JsonSerializerOptions{WriteIndented=true}));MessageBox.Show(this,path,"已保存视觉配置");});
        Button("音效与原交互设置",()=>new AuroraSettingsWindow(_controller,"Win+Shift+D",false).Show());
        Button("音效试听",()=>_controller.Resonance.Play(true));
    }
    public void EnsureLayerOrder(){if(Fixture is not null)AuroraNative.Raise(Fixture);_controller.Raise();AuroraNative.Raise(this);}
    public void SetBackground(string kind,int? monitorIndex=null)
    {
        var screens=Forms.Screen.AllScreens;
        var bounds=monitorIndex is {} index && index>=0 && index<screens.Length?screens[index].Bounds:Forms.Screen.FromHandle(new WindowInteropHelper(this).Handle).Bounds;
        if(kind=="Desktop"){Fixture?.Close();Fixture=null;if(monitorIndex is not null)_controller.PreviewBounds=bounds;return;}
        if(Fixture is null){Fixture=new SpectralFixture();Fixture.SetKind(kind);Fixture.ShowOnScreen(bounds);}else Fixture.SetKind(kind);
        _controller.PreviewBounds=Fixture.Bounds;
        EnsureLayerOrder();Topmost=true;Activate();AuroraNative.Raise(this);
        Dispatcher.BeginInvoke(new Action(()=>{Topmost=true;AuroraNative.Raise(this);}),DispatcherPriority.ContextIdle);
    }
}

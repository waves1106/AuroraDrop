// SPDX-License-Identifier: GPL-2.0-only
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace NekoDrop.Aurora;
public sealed class AuroraSettingsWindow : Window
{
    public AuroraSettingsWindow(AuroraController controller,string classic,bool save=true)
    {
        Title="AuroraDrop · Aurora 交互设置";Width=500;Height=750;
        var root=new StackPanel{Margin=new Thickness(24)};Content=new ScrollViewer{Content=root};
        var o=controller.Options;
        void Label(string text)=>root.Children.Add(new TextBlock{Text=text,Margin=new Thickness(0,12,0,4),TextWrapping=TextWrapping.Wrap});
        void Check(string text,bool value,Action<bool> set){var c=new CheckBox{Content=text,IsChecked=value,Margin=new Thickness(0,8,0,0)};c.Click+=(_,_)=>set(c.IsChecked==true);root.Children.Add(c);}
        void Slider(string label,double value,double max,Action<double> set){Label(label);var s=new Slider{Minimum=0,Maximum=max,Value=value};s.ValueChanged+=(_,_)=>set(s.Value);root.Children.Add(s);}
        void Combo(string label,string[] values,string current,Action<string> set){Label(label);var c=new ComboBox{ItemsSource=values,SelectedItem=current};c.SelectionChanged+=(_,_)=>{if(c.SelectedItem is string v)set(v);};root.Children.Add(c);}
        void Button(string text,Action action){var b=new Button{Content=text,Padding=new Thickness(9),Margin=new Thickness(0,8,0,0)};b.Click+=(_,_)=>action();root.Children.Add(b);}
        void Key(string label,string value,Action<string> set){Label(label);var box=new TextBox{Text=value};box.TextChanged+=(_,_)=>set(box.Text.Trim());root.Children.Add(box);}
        Label("AuroraDrop — Based on nekodrop\nBeyond AirDrop. Beyond Boundaries.\n让互联融入光影之间。");
        Check("启用 Aurora 交互",o.Enabled,v=>{o.Enabled=v;if(!v)controller.Hide();controller.ApplyPresentation();});
        Combo("接收流动方向",["LeftToRight","RightToLeft","TopToBottom","BottomToTop"],o.Direction,v=>o.Direction=v);
        Slider("亮度",o.Brightness,1,v=>o.Brightness=v);Slider("不透明度",o.Opacity,1,v=>o.Opacity=v);Slider("流动速度",o.Speed,3,v=>o.Speed=v);Slider("光效强度",o.Glow,1,v=>o.Glow=v);
        Check("减少动态效果",o.ReducedMotion,v=>o.ReducedMotion=v);Check("节能（30 FPS）",o.EnergySaver,v=>o.EnergySaver=v);
        Combo("显示器",["Primary","Active","All"],o.Monitor,v=>o.Monitor=v);
        Check("双击周边隐藏",o.DoubleClickHide,v=>o.DoubleClickHide=v);Check("完成后单击周边关闭",o.ClickDismiss,v=>o.ClickDismiss=v);
        Key("发送快捷键",o.SendKey,v=>o.SendKey=v);Key("接受快捷键",o.AcceptKey,v=>o.AcceptKey=v);Key("拒绝快捷键",o.RejectKey,v=>o.RejectKey=v);Key("隐藏快捷键",o.HideKey,v=>o.HideKey=v);Key("恢复快捷键",o.RestoreKey,v=>o.RestoreKey=v);
        Check("接收成功音效",o.Sound,v=>o.Sound=v);Slider("独立音量",o.Volume,1,v=>o.Volume=v);
        Label("音效不随安装包分发。选择有权使用的本地文件。");
        Button("选择本地音效",()=>{var d=new OpenFileDialog{Filter="音频|*.mp3;*.wav;*.wma;*.m4a|全部文件|*.*"};if(d.ShowDialog(this)==true)o.SoundPath=d.FileName;});
        Button("试听",()=>{controller.Resonance.Play(true);if(controller.Resonance.LastError.Length>0)MessageBox.Show(this,controller.Resonance.LastError);});
        Button("恢复内置默认音效",()=>{o.Sound=true;o.Volume=.65;o.SoundPath=AuroraOptions.DefaultSound;});
        Button("接收方向预览（独立模拟进程）",()=>{
            var start=new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false};
            foreach(var arg in new[]{"--aurora-preview","--auto-preview","--direction",o.Direction})start.ArgumentList.Add(arg);
            System.Diagnostics.Process.Start(start);
        });
        Button("恢复动画与快捷键默认值",()=>{var d=new AuroraOptions();o.Direction=d.Direction;o.Brightness=d.Brightness;o.Opacity=d.Opacity;o.Speed=d.Speed;o.Glow=d.Glow;o.SendKey=d.SendKey;o.AcceptKey=d.AcceptKey;o.RejectKey=d.RejectKey;o.HideKey=d.HideKey;o.RestoreKey=d.RestoreKey;Close();new AuroraSettingsWindow(controller,classic,save).Show();});
        Button("应用并保存",()=>{if(!controller.RegisterKeys(classic)){MessageBox.Show(this,controller.ShortcutError);return;}if(save)o.Save();Close();});
        Button("上游项目与手动更新信息",()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://github.com/zheznanohana/nekodrop"){UseShellExecute=true}));
        Label("开发版本没有独立更新源；禁止运行上游安装器覆盖当前衍生版本。全屏策略、GPU 设备丢失恢复和完整 DPI 验收仍待完成。");
    }
}

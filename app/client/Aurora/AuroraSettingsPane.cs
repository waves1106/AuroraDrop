// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace NekoDrop.Aurora;

/// <summary>Formal UI settings use a detached draft and the original Save/Cancel flow.</summary>
public sealed class AuroraSettingsPane : StackPanel
{
    readonly AuroraController _controller;
    AuroraOptions _draft;
    AuroraResonance? _audition;
    public AuroraOptions Draft=>_draft;
    readonly StackPanel[] _groups = [new(), new(), new()];
    int _section;
    int _target;

    void BuildSections()
    {
        var bar = new StackPanel { Orientation = Orientation.Horizontal };
        var container = new Border { Child = bar, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 16, 0, 8) };
        container.SetResourceReference(StyleProperty, "SegmentBox");
        Children.Add(container);
        string[] labels = L.Code == "zh" ? ["声音", "动效", "快捷键与引擎"] : ["Sounds", "Motion", "Keys & engine"];
        for (var i = 0; i < labels.Length; i++)
        {
            int index = i;
            var button = new RadioButton { Content = labels[i], IsChecked = _section == i };
            button.SetResourceReference(StyleProperty, "Segment");
            button.Checked += (_, _) =>
            {
                StopAudition();
                _groups[_section].Visibility = Visibility.Collapsed;
                _section = index;
                _groups[index].Visibility = Visibility.Visible;
                Motion.FadeIn(_groups[index], 5, 160);
            };
            bar.Children.Add(button);
            _groups[i].Children.Clear();
            _groups[i].Visibility = i == _section ? Visibility.Visible : Visibility.Collapsed;
            Children.Add(_groups[i]);
        }
    }
    public void StopAudition(){_audition?.Dispose();_audition=null;}
    public AuroraSettingsPane(AuroraController controller){_controller=controller;_draft=VisualParameters.Clone(controller.Options);_draft.Symphony.Validate();Build();Unloaded+=(_,_)=>{_audition?.Dispose();_audition=null;};}
    void Card(string title,Action<StackPanel> fill,bool folded=false){title=VisualLabels.Display(title);var body=new StackPanel();
        if(!folded){var heading=new TextBlock{Text=title,FontSize=16,Margin=new Thickness(0,0,0,10)};heading.SetResourceReference(StyleProperty,"T13S");body.Children.Add(heading);}
        fill(body);UIElement content=body;if(folded){var heading=new TextBlock{Text=title,TextWrapping=TextWrapping.Wrap};heading.SetResourceReference(StyleProperty,"T13S");var expander=new Expander{Header=heading,Content=body,IsExpanded=false};expander.SetResourceReference(Control.ForegroundProperty,"Text");content=expander;}var border=new Border{Child=content};System.Windows.Automation.AutomationProperties.SetName(border,title);border.SetResourceReference(StyleProperty,"CardPad");_groups[_target].Children.Add(border);}
    static void Check(Panel p,string label,bool value,Action<bool> set){label=VisualLabels.Display(label);var row=new DockPanel{Margin=new Thickness(0,5,0,5)};var c=new CheckBox{IsChecked=value,VerticalAlignment=VerticalAlignment.Center};System.Windows.Automation.AutomationProperties.SetName(c,label);c.SetResourceReference(StyleProperty,"WinToggle");DockPanel.SetDock(c,Dock.Right);row.Children.Add(c);row.Children.Add(new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,12,0),VerticalAlignment=VerticalAlignment.Center});c.Click+=(_,_)=>set(c.IsChecked==true);p.Children.Add(row);}
    static void Button(Panel p,string label,Action action){label=VisualLabels.Display(label);var b=new Button{Content=label,Margin=new Thickness(0,4,7,4),HorizontalAlignment=HorizontalAlignment.Left};b.SetResourceReference(StyleProperty,"WinButton");b.Click+=(_,_)=>{try{action();}catch(Exception e){MessageBox.Show(Window.GetWindow(b),e.Message,"AuroraDrop");}};p.Children.Add(b);}
    static void Label(Panel p,string text){text=VisualLabels.Display(text);var t=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,4)};t.SetResourceReference(StyleProperty,"Sub12");p.Children.Add(t);}
    static void Slider(Panel p,string label,double value,double min,double max,Action<double> set,double step=.01){label=VisualLabels.Display(label);var text=new TextBlock{Text=$"{label} · {value:0.###}",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,2)};text.SetResourceReference(StyleProperty,"Sub12");p.Children.Add(text);var s=new Slider{Value=value,Minimum=min,Maximum=max,TickFrequency=step,IsSnapToTickEnabled=true,Margin=new Thickness(0,3,0,8)};s.SetResourceReference(StyleProperty, "GlassSlider");System.Windows.Automation.AutomationProperties.SetName(s,label);s.ValueChanged+=(_,_)=>{set(s.Value);text.Text=$"{label} · {s.Value:0.###}";};p.Children.Add(s);}
    static void Choice(Panel p,string label,string[] names,string[] values,string current,Action<string> set){Label(p,label);var c=new ComboBox{ItemsSource=names.Select(VisualLabels.Display).ToArray(),SelectedIndex=Math.Max(0,Array.IndexOf(values,current)),Margin=new Thickness(0,2,0,8)};System.Windows.Automation.AutomationProperties.SetName(c,VisualLabels.Display(label));c.SetResourceReference(StyleProperty,"WinCombo");c.SelectionChanged+=(_,_)=>{if(c.SelectedIndex>=0)set(values[c.SelectedIndex]);};p.Children.Add(c);}
    void Build(){_audition?.Dispose();_audition=null;Children.Clear();BuildSections();_target=1;var o=_draft;var s=o.Symphony;TextBlock? presetStatus=null;
        Card("Aurora 交互动画",p=>{
            Check(p,"启用全局交互动画",o.Enabled,v=>o.Enabled=v);Check(p,"接收文件时显示 Aurora 动画",o.ReceiveAnimation,v=>o.ReceiveAnimation=v);Check(p,"发送文件时使用 Aurora 交互",o.SendAnimation,v=>o.SendAnimation=v);
            Choice(p,"接收方向",["从左到右","从右到左","从上到下","从下到上"],["LeftToRight","RightToLeft","TopToBottom","BottomToTop"],o.Direction,v=>o.Direction=v);
            presetStatus=new TextBlock{Text=VisualLabels.Display("当前配置：")+o.IntelligenceGlow.Preset,TextWrapping=TextWrapping.Wrap};presetStatus.SetResourceReference(StyleProperty,"Sub12");p.Children.Add(presetStatus);
            Choice(p,"内置视觉预设",["自定义 / 已导入","Standard","Subtle","Dramatic"],["Custom","Standard","Subtle","Dramatic"],o.IntelligenceGlow.Preset,v=>{if(v=="Custom")return;var defaults=new AuroraOptions{IntelligenceGlow=IntelligenceGlowOptions.Create(v)};foreach(var d in VisualParameters.All)d.Set(o,d.Get(defaults));o.IntelligenceGlow.Preset=v;o.Symphony.Waves=new SymphonyOptions().Waves;o.Symphony.Validate();Build();});
        });
        foreach(var group in VisualParameters.All.Select(d=>d.Group).Distinct())Card(group,p=>{
            if(group=="发送光球入场扩散"){Check(p,"唤出光球时扩散一次",s.SendEntranceBurst,v=>s.SendEntranceBurst=v);Label(p,"只属于入场反馈；扩散结束后光球保留，与传输成功三次扩散独立。速度 1 对应约 1 秒。");}
            if(group=="完成扩散"){Check(p,"传输成功时显示完成扩散",s.CompletionBurst,v=>s.CompletionBurst=v);Choice(p,"声光同步",["默认同步（已分析的 Resonance）","自动同步（导入音频）","自定义时间轴"],["Default","Auto","Custom"],s.SyncMode,v=>s.SyncMode=v);Label(p,"自动同步由音频决定各次时间；自定义模式可独立于声音播放，整段最长 60 秒。"+s.ValidationWarning);}
            foreach(var d in VisualParameters.All.Where(d=>d.Group==group)){Slider(p,d.Name,d.Get(o),d.Min,d.Max,v=>{d.Set(o,v);o.IntelligenceGlow.Preset="Custom";if(presetStatus is not null)presetStatus.Text=VisualLabels.Display("当前配置：Custom");},d.Step);System.Windows.Automation.AutomationProperties.SetAutomationId((Slider)p.Children[p.Children.Count-1],d.Path);}
            Button(p,"恢复本组默认值",()=>{var defaults=new AuroraOptions();foreach(var d in VisualParameters.All.Where(d=>d.Group==group))d.Set(o,d.Get(defaults));if(group=="完成扩散"){s.Waves=new SymphonyOptions().Waves;s.SyncMode="Default";}Build();});
        },true);
        Card("完成扩散 · 自定义时间轴",p=>{
            Label(p,"自定义同步模式下生效。最多五次；次数决定实际采用的行数，时间相对声音实际播放起点。");
            for(var i=0;i<5;i++){var index=i;var wave=s.Waves[i];Label(p,L.Code=="en"?$"Ripple {i+1}":$"第 {i+1} 次扩散");Slider(p,"开始 · 秒",wave.Start,0,60,v=>s.Waves[index].Start=v,.05);Slider(p,"持续 · 秒",wave.Duration,.15,8,v=>s.Waves[index].Duration=v,.05);Slider(p,"相对强度",wave.Strength,0,1.5,v=>s.Waves[index].Strength=v);}
        },true);
        _target=0;
        AudioCard(true);AudioCard(false);
        _target=2;
        Card("快捷键",p=>{
            Label(p,"点击控件后按实际组合键；Esc 取消，Backspace 清除。保存后生效。录制时暂停本进程原快捷键，不记录普通输入。");
            foreach(var (label,name) in new[]{("发送光球","SendKey"),("接受请求","AcceptKey"),("拒绝请求","RejectKey"),("隐藏界面","HideKey"),("恢复界面","RestoreKey")}){
                Label(p,label);var property=typeof(AuroraOptions).GetProperty(name)!;var recorder=new ShortcutRecorder{Value=(string)property.GetValue(o)!,Margin=new Thickness(0,2,0,6),HorizontalAlignment=HorizontalAlignment.Left};recorder.SetResourceReference(StyleProperty,"WinButton");recorder.Captured+=value=>property.SetValue(o,value);p.Children.Add(recorder);}
            Button(p,"恢复默认快捷键",()=>{var d=new AuroraOptions();foreach(var name in new[]{"SendKey","AcceptKey","RejectKey","HideKey","RestoreKey"}){var prop=typeof(AuroraOptions).GetProperty(name)!;prop.SetValue(o,prop.GetValue(d));}Build();});
        },true);
        Card("窗口、显示与性能",p=>{Check(p,"传输中双击周边隐藏动画",o.DoubleClickHide,v=>o.DoubleClickHide=v);Check(p,"完成后单击周边关闭",o.ClickDismiss,v=>o.ClickDismiss=v);Check(p,"后台完成时重新显示视觉反馈",o.NotifyHiddenCompletion,v=>o.NotifyHiddenCompletion=v);Choice(p,"目标显示器",["当前活动显示器","主显示器","全部显示器"],["Active","Primary","All"],o.Monitor,v=>o.Monitor=v);Choice(p,"全屏应用策略",["允许显示","保持后台，可用快捷键恢复"],["Allow","Hide"],o.FullScreenPolicy,v=>o.FullScreenPolicy=v);Check(p,"减少动态效果",o.ReducedMotion,v=>o.ReducedMotion=v);Check(p,"节能模式（30 FPS）",o.EnergySaver,v=>o.EnergySaver=v);},true);
        Card("AirDrop 接收诊断",p=>{if(Application.Current is App app){Label(p, L.Code == "en" && app.DiscoveryStatus.Contains("连续发送失败") ? app.DiscoveryStatus
            .Replace("。广播正常不等同于 iPhone 已发现此电脑，请继续真机验证。", ". Confirm visibility on your iPhone.")
            .Replace("接收广播：", "Announcements · ").Replace("附近设备查询：", "Device queries · ")
            .Replace("运行中，连续发送失败 ", "running, consecutive failures ").Replace("已停止，连续发送失败 ", "stopped, consecutive failures ")
            .Replace(" 次", "").Replace("；附近设备查询", " / Device queries").Replace("；", " / ") : app.DiscoveryStatus);Button(p,"检查接收发现状态",()=>{app.RefreshDiscovery();Build();});Button(p,"重新初始化发现",()=>{app.RefreshDiscovery(true);Build();});Button(p,"刷新诊断显示",Build);}});
        Card("视觉引擎状态",p=>{Label(p,_controller.RuntimeStatus);Button(p,"重置视觉引擎",()=>{_controller.ResetVisualEngine();Build();});});
        Card("视觉配置管理",p=>{
            Button(p,"保存为自定义预设",()=>{Directory.CreateDirectory(VisualParameters.PresetDirectory);var d=new SaveFileDialog{Filter="视觉预设|*.json",InitialDirectory=VisualParameters.PresetDirectory,FileName="Aurora-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".json",OverwritePrompt=true};if(d.ShowDialog(Window.GetWindow(this))==true){o.IntelligenceGlow.Preset=Path.GetFileNameWithoutExtension(d.FileName);VisualParameters.Export(d.FileName,o);Build();}});
            Button(p,"加载自定义预设",()=>ImportProfile(VisualParameters.PresetDirectory));Button(p,"导入视觉配置",()=>ImportProfile(null));
            Button(p,"导出视觉配置",()=>{var dialog=new SaveFileDialog{Filter="视觉配置|*.json",FileName="Aurora-Symphony-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".json",OverwritePrompt=true};if(dialog.ShowDialog(Window.GetWindow(this))==true)VisualParameters.Export(dialog.FileName,o);});
            Button(p,"恢复全部 UI 默认值",()=>{_draft=new AuroraOptions();Build();});
            Label(p,"只操作独立 UI 配置，不改变网络、Apple ID 或传输历史。个人音频不随配置导出；在其他电脑上需重新导入资源。所有修改仍需点击原设置页的保存。");
        });
    }
    void ImportProfile(string? initial){var d=new OpenFileDialog{Filter="视觉配置|*.json",CheckFileExists=true};if(initial is not null&&Directory.Exists(initial))d.InitialDirectory=initial;if(d.ShowDialog(Window.GetWindow(this))==true){_draft=VisualParameters.Import(d.FileName);Build();}}
    void AudioCard(bool arrival){var o=_draft;var s=o.Symphony;Card(arrival?"Aurora Arrival（极光降临）":"Aurora Resonance（极光共鸣）",p=>{
        Check(p,"启用音效",arrival?s.ArrivalSound:o.Sound,v=>{if(arrival)s.ArrivalSound=v;else o.Sound=v;});
        if(arrival){Check(p,"接收请求入场音效",s.ReceiveArrival,v=>s.ReceiveArrival=v);Check(p,"发送光球入场音效",s.SendArrival,v=>s.SendArrival=v);}
        var path=arrival?s.ArrivalPath:o.SoundPath;
        Label(p,File.Exists(path)?Path.GetFileName(path):"自定义资源缺失，将使用内置音效");
        Slider(p,"独立音量",arrival?s.ArrivalVolume:o.Volume,0,1,v=>{if(arrival)s.ArrivalVolume=v;else o.Volume=v;});
        var status=new TextBlock{TextWrapping=TextWrapping.Wrap};status.SetResourceReference(StyleProperty,"Sub12");p.Children.Add(status);
        var actions = new WrapPanel();
        p.Children.Add(actions);
        Button(actions,"试听",()=>{_audition?.Dispose();var audition=new AuroraResonance(o);_audition=audition;audition.StatusChanged+=()=>status.Text=audition.LastError.Length>0?audition.LastError:audition.Status;if(arrival)audition.AuditionArrival();else audition.Play(true);});Button(actions,"停止试听",()=>_audition?.Stop());
        Button(actions,"导入个人音频",async()=>{var d=new OpenFileDialog{Filter="音频|*.mp3;*.wav;*.m4a;*.wma",CheckFileExists=true};if(d.ShowDialog(Window.GetWindow(this))==true){try{status.Text=VisualLabels.Display("正在保存并分析个人音频…");var imported=await PersonalAudio.ImportAsync(d.FileName);var analyzed=await AudioEnvelope.Analyze(imported);if(arrival)s.ArrivalPath=imported;else{o.SoundPath=imported;s.SyncMode="Auto";}if(analyzed is null){status.Text=VisualLabels.Display("已保留资源，但无法分析，请检查音频或使用自定义时间轴。");}else Build();}catch(Exception e){status.Text=e.Message;}}});
        Button(actions,"恢复内置默认音效",()=>{if(arrival){s.ArrivalPath=new SymphonyOptions().ArrivalPath;s.ArrivalVolume=.65;}else{o.SoundPath=AuroraOptions.PersonalDefaultSound;o.Volume=.65;}Build();});
        Label(p,"资源以不覆盖方式保存在个人 Sounds 目录，升级后保留；未经许可的音频不随安装包分发。真实成功反馈优先于试听，不排队叠加。");
        Label(p,arrival?"入场音效最长播放 5 秒；原文件不会改动。":"完成音效最长播放 20 秒；原文件不会改动。");
    });}
    public bool Commit(string classic,out string error,bool persist=true,bool register=true){if(_draft.Symphony.RequestedLength()>60){error="完成时间轴超过 60 秒，请缩短开始时间、间隔或余韵。";return false;}_draft.Symphony.ValidationWarning="";VisualParameters.Validate(_draft);
        var seen=new HashSet<(uint,System.Windows.Input.Key)>();if(Hotkey.TryParse(classic,out var m,out var k))seen.Add((m,k));
        foreach(var key in new[]{_draft.SendKey,_draft.AcceptKey,_draft.RejectKey,_draft.HideKey,_draft.RestoreKey}){if(string.IsNullOrWhiteSpace(key))continue;if(!Hotkey.TryParse(key,out m,out k)||!seen.Add((m,k))){error="UI 快捷键无效或重复："+key;return false;}}
        var old=VisualParameters.Clone(_controller.Options);VisualParameters.Copy(_draft,_controller.Options);
        if(register&&!_controller.RegisterKeys(classic)){error=_controller.ShortcutError;VisualParameters.Copy(old,_controller.Options);return false;}
        try{if(persist)_controller.Options.Save();}catch(Exception e){VisualParameters.Copy(old,_controller.Options);if(register)_controller.RegisterKeys(classic);error=e.Message;return false;}
        _controller.ApplyPresentation();_= _controller.Resonance.Prewarm();error="";return true;
    }
}

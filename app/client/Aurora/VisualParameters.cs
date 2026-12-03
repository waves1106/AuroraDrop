// SPDX-License-Identifier: GPL-2.0-only
using System.Reflection;
using System.IO;
using System.Text.Json;
namespace NekoDrop.Aurora;
public sealed record VisualParameter(string Group,string Name,string Path,double Min,double Max,double Step=.01)
{
    public (object Target,PropertyInfo Property) Resolve(AuroraOptions o){object value=o;var parts=Path.Split('.');foreach(var part in parts[..^1])value=value.GetType().GetProperty(part)!.GetValue(value)!;return(value,value.GetType().GetProperty(parts[^1])!);}
    public double Get(AuroraOptions o){var(t,p)=Resolve(o);return Convert.ToDouble(p.GetValue(t));}
    public void Set(AuroraOptions o,double value){var(t,p)=Resolve(o);value=double.IsFinite(value)?Math.Clamp(value,Min,Max):Get(new AuroraOptions());p.SetValue(t,p.PropertyType==typeof(int)?(object)(int)Math.Round(value):value);}
}
public static class VisualParameters
{
    public static readonly VisualParameter[] All=[
        new("光谱渲染","光带宽度 · 物理 px","IntelligenceGlow.Width",6,200,1),new("光谱渲染","边缘核心强度","IntelligenceGlow.Rim",0,2),
        new("光谱渲染","光谱主体强度","IntelligenceGlow.Band",0,3),new("光谱渲染","内向辉光深度","IntelligenceGlow.Inward",.1,2),
        new("光谱渲染","色彩饱和度","Spectral.Saturation",.5,1.5),new("光谱渲染","整体亮度","Brightness",.3,1.5),new("光谱渲染","整体不透明度","Opacity",0,1),
        new("光谱渲染","色彩流动速度","IntelligenceGlow.Flow",0,3),new("光谱渲染","局部宽度呼吸","IntelligenceGlow.Breathing",0,1.5),new("光谱渲染","局部颜色扰动","IntelligenceGlow.Perturbation",0,2),
        new("光谱渲染","整体辉光倍率","Glow",0,1.5),new("光谱渲染","整体流动倍率","Speed",.1,3),
        new("入场与退场","激活能量强度","IntelligenceGlow.Burst",0,3),new("入场与退场","激活时长 · 秒","IntelligenceGlow.ActivationSeconds",.2,2),
        new("入场与退场","稳定收束速度","IntelligenceGlow.Settlement",.2,4),new("入场与退场","消散时长 · 秒","IntelligenceGlow.DissolveSeconds",.15,2),new("入场与退场","边缘圆角 · 物理 px","IntelligenceGlow.Radius",0,100,1),
        new("发送光球","光球半径 · 物理 px","Spectral.OrbRadius",70,340,1),new("发送光球","内部流动速度","Spectral.OrbFlowSpeed",.05,3),new("发送光球","边缘形变","Spectral.OrbDeformation",0,.15,.001),
        new("发送光球入场扩散","扩散速度","Symphony.EntranceSpeed",.5,2),new("发送光球入场扩散","扩散强度","Symphony.EntranceStrength",0,1.5),new("发送光球入场扩散","扩散宽度","Symphony.EntranceWidth",.25,2),new("发送光球入场扩散","扩散范围","Symphony.EntranceRange",.3,1.5),
        new("完成扩散","扩散次数","Symphony.Count",1,5,1),new("完成扩散","扩散速度","Symphony.CompletionSpeed",.25,3),new("完成扩散","扩散强度","Symphony.CompletionStrength",0,1.5),new("完成扩散","扩散宽度","Symphony.CompletionWidth",.25,2),new("完成扩散","扩散范围","Symphony.CompletionRange",.3,1.5),new("完成扩散","附加间隔 · 秒","Symphony.Interval",0,5,.05),new("完成扩散","余韵时长 · 秒","Symphony.Tail",0,15,.1),new("完成扩散","辉光衰减速度","Symphony.Decay",.1,4)
    ];
    public static void Validate(AuroraOptions o){o.Symphony??=new();o.Spectral??=new();o.IntelligenceGlow??=new();foreach(var d in All)d.Set(o,d.Get(o));o.Symphony.Validate();
        if(o.Direction is not ("LeftToRight" or "RightToLeft" or "TopToBottom" or "BottomToTop"))o.Direction="LeftToRight";
        if(o.Monitor is not ("Active" or "Primary" or "All"))o.Monitor="Active";
        if(o.FullScreenPolicy is not ("Allow" or "Hide"))o.FullScreenPolicy="Allow";
        o.IntelligenceGlow.Mode="AuroraRefined";o.Volume=double.IsFinite(o.Volume)?Math.Clamp(o.Volume,0,1):.65;
    }
    public static AuroraOptions Clone(AuroraOptions o)=>JsonSerializer.Deserialize<AuroraOptions>(JsonSerializer.Serialize(o))!;
    public static void Copy(AuroraOptions from,AuroraOptions to){foreach(var p in typeof(AuroraOptions).GetProperties().Where(p=>p.CanWrite))p.SetValue(to,p.GetValue(from));}
    public static AuroraOptions Import(string path){if(new FileInfo(path).Length>1_000_000)throw new InvalidDataException("视觉配置过大");var text=File.ReadAllText(path);using var json=JsonDocument.Parse(text);var root=json.RootElement;
        var result=JsonSerializer.Deserialize<AuroraOptions>(text)??throw new InvalidDataException("无法读取视觉配置");
        // Both Phase03 SpectralProfile and current full UI options share these visual fields.
        if(root.TryGetProperty("SchemaVersion",out var version)&&version.GetInt32()>6)throw new InvalidDataException("配置来自更新版本，请先升级应用");
        Validate(result);return result;}
    public static void Export(string path,AuroraOptions o){if(File.Exists(path))throw new IOException("目标文件已存在，请选择新文件名");File.WriteAllText(path,JsonSerializer.Serialize(o,new JsonSerializerOptions{WriteIndented=true}));}
    public static string PresetDirectory=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AuroraDrop","VisualProfiles");
}

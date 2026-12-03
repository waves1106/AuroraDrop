// SPDX-License-Identifier: GPL-2.0-only
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
namespace NekoDrop.Aurora;

public sealed class BurstWave
{
    public double Start { get; set; }
    public double Duration { get; set; }=1.2;
    public double Strength { get; set; }=1;
}
public sealed class SymphonyOptions
{
    public bool ArrivalSound { get; set; }=true;
    public bool ReceiveArrival { get; set; }=true;
    public bool SendArrival { get; set; }=true;
    public double ArrivalVolume { get; set; }=.65;
    public string ArrivalPath { get; set; }=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AuroraDrop","Sounds","AuroraArrival.mp3");
    public bool SendEntranceBurst { get; set; }=true;
    public double EntranceSpeed { get; set; }=1;
    public double EntranceStrength { get; set; }=.8;
    public double EntranceWidth { get; set; }=1;
    public double EntranceRange { get; set; }=1;
    public bool CompletionBurst { get; set; }=true;
    public string SyncMode { get; set; }="Default";
    public double CompletionSpeed { get; set; }=1;
    public double CompletionStrength { get; set; }=1;
    public double CompletionWidth { get; set; }=1;
    public double CompletionRange { get; set; }=1;
    public int Count { get; set; }=3;
    public double Interval { get; set; }
    public double Tail { get; set; }=3.24;
    public double Decay { get; set; }=1;
    [System.Text.Json.Serialization.JsonIgnore] public string ValidationWarning { get; set; }="";
    public List<BurstWave> Waves { get; set; }=[new(){Start=.02,Duration=1.15,Strength=.7},new(){Start=1.93,Duration=1.25},new(){Start=3.40,Duration=1.35,Strength=.65}];
    public void Validate()
    {
        static double C(double v,double a,double b,double fallback)=>double.IsFinite(v)?Math.Clamp(v,a,b):fallback;
        ArrivalVolume=C(ArrivalVolume,0,1,.65);EntranceSpeed=C(EntranceSpeed,.5,2,1);EntranceStrength=C(EntranceStrength,0,1.5,.8);
        EntranceWidth=C(EntranceWidth,.25,2,1);EntranceRange=C(EntranceRange,.3,1.5,1);
        CompletionSpeed=C(CompletionSpeed,.25,3,1);CompletionStrength=C(CompletionStrength,0,1.5,1);CompletionWidth=C(CompletionWidth,.25,2,1);CompletionRange=C(CompletionRange,.3,1.5,1);
        Count=Math.Clamp(Count,1,5);Interval=C(Interval,0,5,0);Tail=C(Tail,0,15,3.24);Decay=C(Decay,.1,4,1);
        if(SyncMode is not ("Default" or "Auto" or "Custom"))SyncMode="Default";
        Waves??=[];Waves=Waves.Take(5).Where(w=>w is not null).ToList();
        foreach(var w in Waves){w.Start=C(w.Start,0,60,0);w.Duration=C(w.Duration,.15,8,1.2);w.Strength=C(w.Strength,0,1.5,1);}
        while(Waves.Count<5){var i=Waves.Count;Waves.Add(new(){Start=i*1.5,Duration=1.2,Strength=.65});}
        if(RequestedLength()>60){SyncMode="Default";CompletionSpeed=1;Interval=0;ValidationWarning="时间轴超过 60 秒，已改用安全的默认同步；原配置文件保留。";}
    }
    public double RequestedLength(){if(SyncMode=="Auto")return 0;var waves=SyncMode=="Custom"?Waves.Take(Math.Clamp(Count,1,5)):Enumerable.Range(0,Math.Clamp(Count,1,5)).Select(i=>i<3?new SymphonyOptions().Waves[i]:new BurstWave{Start=i*1.5,Duration=1.2,Strength=.65});return waves.DefaultIfEmpty(new()).Select((w,i)=>(w.Start+i*Interval+w.Duration)/Math.Max(.25,CompletionSpeed)).Max()+Tail/Math.Max(.25,CompletionSpeed);}
}

public sealed class AudioEnvelope
{
    public double Duration { get; set; }
    public double Onset { get; set; }
    public double[] Rms { get; set; }=[];
    public int SampleRate { get; set; }
    public string Sha256 { get; set; }="";
    public static readonly Dictionary<string,AudioEnvelope> Cache=new(StringComparer.OrdinalIgnoreCase);
    [DllImport("AuroraSpectral.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)]
    static extern int spectral_analyze_audio(string path,double[] rms,int capacity,out int count,out int rate,out double duration);
    public static async Task<AudioEnvelope?> Analyze(string path)
    {
        try{
            var info=new FileInfo(path);if(!info.Exists||info.Length>100_000_000)return null;
            var key=Path.GetFullPath(path)+"|"+info.LastWriteTimeUtc.Ticks;
            lock(Cache)if(Cache.TryGetValue(key,out var cached))return cached;
            var result=await Task.Run(()=>{var rms=new double[30000];var hr=spectral_analyze_audio(path,rms,rms.Length,out var count,out var rate,out var duration);if(hr<0||count<1)return null;
                var peak=rms.Take(count).Max();var onset=Array.FindIndex(rms,0,count,x=>x>Math.Max(.002,peak*.035))*.01;
                using var input=File.OpenRead(path);var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(input));
                return new AudioEnvelope{Duration=duration,Onset=Math.Max(0,onset),Rms=rms[..count],SampleRate=rate,Sha256=hash};});
            if(result is not null)lock(Cache){if(Cache.Count>=32)Cache.Clear();Cache[key]=result;}return result;
        }catch(Exception){return null;}
    }
}

public sealed class SymphonyTimeline
{
    static int _next;
    public int Id { get; }=Interlocked.Increment(ref _next);
    public double EventTime { get; set; }
    public required string Kind { get; init; }
    public required List<BurstWave> Waves { get; init; }
    public double Width { get; init; }=1;
    public double Range { get; init; }=1;
    public double End { get; init; }
    public double Decay { get; init; }=1;
    public double Anchor { get; private set; }=Now;
    public static double Now=>Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;
    public double Position=>Math.Max(0,Now-Anchor);
    public double LastDrift { get; private set; }
    public void Align(double audioPosition){LastDrift=Position-audioPosition;Anchor=Now-Math.Max(0,audioPosition);}
    public static SymphonyTimeline Create(AuroraOptions options,bool entrance,AudioEnvelope? envelope=null)
    {
        var s=options.Symphony;s.Validate();
        if(entrance)return new(){Kind="Entrance",Waves=[new(){Start=envelope?.Onset??.09,Duration=1/s.EntranceSpeed,Strength=s.EntranceStrength}],Width=s.EntranceWidth,Range=s.EntranceRange,End=(envelope?.Onset??.09)+1/s.EntranceSpeed};
        List<BurstWave> waves;
        // The validated Resonance fingerprint is the only file using its tuned default.
        var known=envelope?.Sha256=="9E926DE501F2C5CDABD38754B7A87BFF0973731E85641B739F8A877840E927FE";
        if(s.SyncMode=="Custom")waves=s.Waves.Take(s.Count).Select((w,i)=>new BurstWave{Start=(w.Start+i*s.Interval)/s.CompletionSpeed,Duration=w.Duration/s.CompletionSpeed,Strength=w.Strength*s.CompletionStrength}).ToList();
        else if((s.SyncMode=="Auto"||!known)&&envelope is {Duration:>0} e){
            var span=Math.Clamp(e.Duration,.6,15);var count=s.Count;
            waves=Enumerable.Range(0,count).Select(i=>{
                var from=(int)(i*span/count*100);var to=Math.Min(e.Rms.Length,(int)((i+1)*span/count*100));
                var peak=from<to?Enumerable.Range(from,to-from).MaxBy(j=>e.Rms[j]):from;
                var duration=Math.Clamp(span/count*.75,.2,1.35);var start=Math.Clamp(peak*.01-duration*.35,Math.Max(0,i*span/count),span-.15);
                return new BurstWave{Start=start/s.CompletionSpeed,Duration=duration/s.CompletionSpeed,Strength=(i==1?1:i==0?.7:.65)*s.CompletionStrength};}).ToList();
        }else {var defaults=new SymphonyOptions();defaults.Validate();waves=defaults.Waves.Take(s.Count).Select((w,i)=>new BurstWave{Start=(w.Start+i*s.Interval)/s.CompletionSpeed,Duration=w.Duration/s.CompletionSpeed,Strength=w.Strength*s.CompletionStrength}).ToList();}
        var end=waves.Max(w=>w.Start+w.Duration)+Math.Min(s.Tail,15)/s.CompletionSpeed;
        return new(){Kind="Completion",Waves=waves,Width=s.CompletionWidth,Range=s.CompletionRange,Decay=s.Decay,End=Math.Min(60,s.SyncMode!="Custom"&&envelope is {Duration:>0}?Math.Max(waves.Max(w=>w.Start+w.Duration),Math.Min(end,envelope.Duration)):end)};
    }
}

public static class PersonalAudio
{
    public static Task<string> ImportAsync(string source)=>Task.Run(()=>Import(source));
    public static string Import(string source)
    {
        var ext=Path.GetExtension(source).ToLowerInvariant();if(ext is not (".mp3" or ".wav" or ".m4a" or ".wma"))throw new InvalidDataException("不支持的音频格式");
        if(new FileInfo(source).Length>100_000_000)throw new InvalidDataException("请选择 100 MB 以内的音效文件");
        using var input=File.OpenRead(source);var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(input));
        var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AuroraDrop","Sounds","Imports");Directory.CreateDirectory(dir);
        var dest=Path.Combine(dir,hash+ext);if(!File.Exists(dest)){try{File.Copy(source,dest,false);}catch(IOException)when(File.Exists(dest)){}}
        using var saved=File.OpenRead(dest);if(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(saved))!=hash)throw new IOException("已有个人资源内容不一致，已保留原文件，请选择其他资源");return dest;
    }
}

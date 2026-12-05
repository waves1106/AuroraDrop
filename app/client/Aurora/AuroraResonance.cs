// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Windows.Media;
using System.Windows.Threading;
namespace NekoDrop.Aurora;

/// <summary>One bounded sound coordinator across real events and settings auditions.</summary>
public sealed class AuroraResonance : IDisposable
{
    readonly MediaPlayer _player=new();
    readonly AuroraOptions _options;
    readonly DispatcherTimer _sample=new(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(16)};
    static AuroraResonance? _active;
    readonly HashSet<string> _events=new(StringComparer.Ordinal);
    readonly Queue<string> _eventOrder=new();
    bool _playing,_preview,_started;
    string _kind="Completion";
    double _openedAt;
    double _requestedAt;
    Action<SymphonyTimeline>? _visual;
    SymphonyTimeline? _timeline;
    readonly List<Action<SymphonyTimeline>> _joined=[];
    AudioEnvelope? _arrivalAnalysis,_completionAnalysis;
    public string LastError { get; private set; }="";
    public string Status { get; private set; }="Idle";
    public TimeSpan Position=>_playing?_player.Position:TimeSpan.Zero;
    public TimeSpan? Duration=>_player.NaturalDuration.HasTimeSpan?_player.NaturalDuration.TimeSpan:null;
    public event Action? StatusChanged;
    public List<object> TimingLog { get; }=[];
    public AuroraResonance(AuroraOptions options)
    {
        _options=options;
        _player.MediaOpened+=(_,_)=>{if(!_playing)return;Status="Playing";_openedAt=SymphonyTimeline.Now;_player.Play();_sample.Start();StatusChanged?.Invoke();};
        _player.MediaEnded+=(_,_)=>{if(!_playing)return;if(!_started)StartVisual(_player.Position.TotalSeconds);Finish("Completed");};
        _player.MediaFailed+=(_,e)=>{if(!_playing)return;System.Diagnostics.Trace.WriteLine(e.ErrorException);LastError=e.ErrorException.Message;StartVisual(0);Finish("Failed");};
        _sample.Tick+=(_,_)=>{
            if(!_playing)return;
            ApplyOptions();if(!_playing)return;
            if(Status=="Opening"){if(SymphonyTimeline.Now-_openedAt>1.5){LastError="音频打开超时，本次视觉反馈已独立继续";StartVisual(0);Finish("Failed");}return;}
            var position=_player.Position.TotalSeconds;
            if(!_started&&(position>0||SymphonyTimeline.Now-_openedAt>.35))StartVisual(position);
            if(_timeline is not null&&position>0){_timeline.Align(position);if(TimingLog.Count<2000)TimingLog.Add(new{kind=_kind,wall=SymphonyTimeline.Now,position,drift=_timeline.LastDrift});}
            if(SymphonyTimeline.Now-_openedAt>Math.Max(30,(Duration?.TotalSeconds??0)+5))Finish("Failed");
            if(position>(_kind=="Entrance"?5:20))Finish("Completed");
        };
        _=Prewarm();
    }
    public async Task Prewarm(){_arrivalAnalysis=await AudioEnvelope.Analyze(AuroraOptions.ResolveSound(_options.Symphony.ArrivalPath,true));_completionAnalysis=await AudioEnvelope.Analyze(AuroraOptions.ResolveSound(_options.SoundPath));}
    public void ApplyOptions(){if(!_playing)return;_player.Volume=Math.Clamp(_kind=="Entrance"?_options.Symphony.ArrivalVolume:_options.Volume,0,1);if(!_options.Sound||(_kind=="Entrance"&&!_options.Symphony.ArrivalSound)){_player.Volume=0;StartVisual(_player.Position.TotalSeconds);Finish("Muted");}}
    bool Once(string key){if(!_events.Add(key))return false;_eventOrder.Enqueue(key);if(_eventOrder.Count>512)_events.Remove(_eventOrder.Dequeue());return true;}
    public void Arrival(string key,bool sending,Action<SymphonyTimeline>? visual=null)
    {
        if(!Once("arrival:"+key))return;
        if(sending?!_options.Symphony.SendArrival:!_options.Symphony.ReceiveArrival){Deliver(visual,SymphonyTimeline.Create(_options,true,_arrivalAnalysis));return;}
        Begin("Entrance",_options.Symphony.ArrivalPath,_options.Symphony.ArrivalVolume,_options.Symphony.ArrivalSound&&_options.Sound,false,visual);
    }
    public void Completion(string key,Action<SymphonyTimeline>? visual=null,double eventTime=0)
    {
        if(!Once("completion:"+key))return;
        Begin("Completion",_options.SoundPath,_options.Volume,_options.Sound,false,visual,eventTime);
    }
    public void Play(bool preview=false)=>Begin("Completion",_options.SoundPath,_options.Volume,_options.Sound,preview,null);
    public void AuditionArrival()=>Begin("Entrance",_options.Symphony.ArrivalPath,_options.Symphony.ArrivalVolume,_options.Sound&&_options.Symphony.ArrivalSound,true,null);
    void Begin(string kind,string path,double volume,bool enabled,bool preview,Action<SymphonyTimeline>? visual,double eventTime=0)
    {
        if(!_player.Dispatcher.CheckAccess()){_player.Dispatcher.BeginInvoke(()=>Begin(kind,path,volume,enabled,preview,visual,eventTime));return;}
        var requestedAt=eventTime>0?eventTime:SymphonyTimeline.Now;
        if(TimingLog.Count<2000)TimingLog.Add(new{kind,eventName="event-requested",wall=requestedAt,preview});
        if(!enabled){var silent=SymphonyTimeline.Create(_options,kind=="Entrance",kind=="Entrance"?_arrivalAnalysis:_completionAnalysis);silent.EventTime=requestedAt;if(TimingLog.Count<2000)TimingLog.Add(new{kind,eventName="visual-start-muted",wall=SymphonyTimeline.Now});Deliver(visual,silent);return;}
        if(_active is {_playing:true} active){
            // No queue. Real completion preempts arrival/preview. Identical completion
            // shares the current clock, while each real task keeps its own dedupe key.
            if(!preview&&!active._preview&&active._kind=="Completion"){
                if(kind=="Completion"){if(active._timeline is {} current)Deliver(visual,current);else if(visual is not null){if(active._joined.Count>=32)active._joined.RemoveAt(active._joined.Count-1);active._joined.Add(visual);}}
                else if(kind=="Entrance")Deliver(visual,SymphonyTimeline.Create(_options,true,_arrivalAnalysis));
                return;
            }
            if(preview&&!active._preview){LastError="真实任务反馈播放中，请稍后试听";StatusChanged?.Invoke();return;}
            active.Stop();
        }
        _requestedAt=requestedAt;_kind=kind;_preview=preview;_visual=visual;_timeline=null;_started=false;LastError="";
        path=AuroraOptions.ResolveSound(path,kind=="Entrance");
        if(!File.Exists(path)){LastError="音效资源缺失，请重新导入个人音频";Status="Failed";StartVisual(0);StatusChanged?.Invoke();return;}
        try{_active=this;_playing=true;Status="Opening";_openedAt=SymphonyTimeline.Now;_player.Volume=Math.Clamp(volume,0,1);_player.Open(new Uri(Path.GetFullPath(path)));_sample.Start();StatusChanged?.Invoke();}
        catch(Exception e){LastError=e.Message;StartVisual(0);Finish("Failed");}
    }
    void StartVisual(double position)
    {
        if(_started)return;_started=true;
        var envelope=_kind=="Entrance"?_arrivalAnalysis:_completionAnalysis;
        if(envelope is null&&Duration is {} natural)envelope=new AudioEnvelope{Duration=natural.TotalSeconds};
        _timeline=SymphonyTimeline.Create(_options,_kind=="Entrance",envelope);_timeline.EventTime=_requestedAt;_timeline.Align(position);
        if(TimingLog.Count<2000)TimingLog.Add(new{kind=_kind,eventName="visual-start",wall=SymphonyTimeline.Now,audioPosition=position});
        var action=_visual;_visual=null;Deliver(action,_timeline);
        foreach(var joined in _joined.ToArray())Deliver(joined,_timeline);_joined.Clear();
    }
    void Deliver(Action<SymphonyTimeline>? action,SymphonyTimeline timeline){try{action?.Invoke(timeline);}catch(Exception e){LastError="视觉反馈异常："+e.Message;System.Diagnostics.Trace.WriteLine(e);}}
    void Finish(string status){_sample.Stop();_playing=false;_player.Close();Status=status;if(_active==this)_active=null;StatusChanged?.Invoke();}
    public void Stop(){_visual=null;_timeline=null;_joined.Clear();Finish("Stopped");}
    public void Dispose()=>Stop();
}

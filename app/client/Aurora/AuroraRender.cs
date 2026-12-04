// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
namespace NekoDrop.Aurora;

/// <summary>D3D11 analytic spectral field in a native DirectComposition surface. No WPF drawing or bitmap frame copies.</summary>
public sealed class AuroraRender : IDisposable
{
    const string Library="AuroraSpectral.dll";
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    public struct NativeMetrics
    {
        public ulong Frames;
        public double Elapsed,MeanMs,P95Ms,GpuMs;
        public uint Presented,Refresh;
        public int StatisticsValid,DeviceRestarts;
        public uint PremultipliedViolations,ZeroAlphaColor;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] public string Adapter;
        public double P50Ms,P99Ms;
        public double Burst0Qpc,Burst1Qpc,Burst2Qpc,Burst3Qpc,Burst4Qpc,MaxBurstSubmissionDelayMs;
        public int BurstTimelineId;
    }
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int spectral_create(int x,int y,int width,int height,string shader,out IntPtr renderer);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern void spectral_set(IntPtr renderer,float[] parameters);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int spectral_metrics(IntPtr renderer,out NativeMetrics metrics);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int spectral_intervals(IntPtr renderer,double[] values,int count);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)] static extern int spectral_capture(IntPtr renderer,string path);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern void spectral_destroy(IntPtr renderer);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] public static extern int spectral_live();
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] public static extern ulong spectral_frames();
    readonly AuroraOptions _options;
    readonly float[] _parameters=new float[96];
    SymphonyTimeline? _symphony;
    public SymphonyTimeline? Symphony { get=>_symphony;set{_symphony=value;Update();} }
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern int spectral_abi();
    readonly DispatcherTimer _settingsTimer;
    IntPtr _renderer;
    public System.Drawing.Rectangle Bounds { get; private set; }
    public bool Orb { get; set; }
    public bool Expanding { get; set; }
    public bool Hollow { get; set; }
    public bool Transferring { get; set; }
    public bool AwaitingActivation { get; set; }
    public bool SuppressBurst { get; set; }
    public double Fade { get; set; }=1;
    double _hollow,_fade;
    bool _completed;
    long _completedAt;
    public bool Completed { get=>_completed;set{if(value&&!_completed)_completedAt=Environment.TickCount64;_completed=value;} }
    public NativeMetrics Metrics
    {
        get {if(_renderer==IntPtr.Zero)return default;Marshal.ThrowExceptionForHR(spectral_metrics(_renderer,out var metrics));return metrics;}
    }
    public long Frames => (long)Metrics.Frames;
    public double[] FrameTimes
    {
        get {if(_renderer==IntPtr.Zero)return [];var values=new double[16384];var count=spectral_intervals(_renderer,values,values.Length);return values[..count];}
    }
    public AuroraRender(AuroraOptions options)
    {
        _options=options;
        _settingsTimer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(1.0/30)};
        _settingsTimer.Tick+=(_,_)=>Update();
    }
    public void Show(System.Drawing.Rectangle bounds,string? validationShader=null)
    {
        if(_renderer!=IntPtr.Zero){if(Bounds!=bounds)throw new InvalidOperationException("Cached surface bounds differ");_hollow=0;_completed=false;_symphony=null;Update();spectral_visible(_renderer,1);_settingsTimer.Start();return;}
        Bounds=bounds;
        if(spectral_abi()!=96)throw new InvalidOperationException("Aurora renderer ABI mismatch; use the complete matching application bundle.");
        var shader=validationShader??Path.Combine(AppContext.BaseDirectory,"Spectral.hlsl");
        Marshal.ThrowExceptionForHR(spectral_create(bounds.X,bounds.Y,bounds.Width,bounds.Height,shader,out _renderer));
        Update();_settingsTimer.Start();
    }
    public event Action<Exception>? Failed;
    internal long LastSettingsUpdateAt { get; private set; }=Environment.TickCount64;
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern void spectral_inject_failure(IntPtr renderer,int code);
    internal void InjectFailure(int code){if(_renderer!=IntPtr.Zero)spectral_inject_failure(_renderer,code);}
    void Update(){try{UpdateCore();}catch(Exception e){_settingsTimer.Stop();System.Windows.Application.Current.Dispatcher.BeginInvoke(()=>Failed?.Invoke(e));}}
    void UpdateCore()
    {
        LastSettingsUpdateAt=Environment.TickCount64;
        if(_renderer==IntPtr.Zero)return;
        var s=_options.Spectral;
        _hollow+=(Hollow?1-_hollow:-_hollow)*.15;
        _parameters[3]=Expanding?2:Orb?1:0;
        _parameters[4]=(float)Math.Clamp(s.WaveCount,2,4);
        _parameters[5]=(float)Math.Clamp(s.Spacing,.15,.75);
        _parameters[6]=(float)Math.Clamp(s.Curvature,.02,.6);
        _parameters[7]=(float)(Math.Clamp(s.WaveSpeed,20,700)*Math.Clamp(_options.Speed,.05,3));
        _parameters[8]=(float)Math.Clamp(s.CoreWidth,.5,6);
        _parameters[9]=(float)Math.Clamp(s.BodyWidth,3,40);
        _parameters[10]=(float)Math.Clamp(s.BloomRadius,3,70);
        _parameters[11]=(float)(Math.Clamp(s.BloomStrength,0,1.5)*Math.Clamp(_options.Glow,0,1.5));
        _parameters[12]=(float)Math.Clamp(s.Saturation,.5,1.5);
        _parameters[13]=(float)Math.Clamp(_options.Opacity,0,1);
        _parameters[14]=(float)(Math.Clamp(_options.Brightness,0,1.5)*(_options.IntelligenceGlow.Mode=="Phase02Legacy"?1:Math.Clamp(_options.Glow,0,1.5)));
        _parameters[15]=_options.Direction switch {"RightToLeft"=>1,"TopToBottom"=>2,"BottomToTop"=>3,_=>0};
        _parameters[16]=(float)(Math.Clamp(s.OrbRadius,70,340)*(1+.65*_hollow));
        _parameters[17]=(float)Math.Clamp(s.OrbFlowSpeed,.05,3);
        _parameters[18]=(float)Math.Clamp(s.OrbDeformation,0,.15);
        _parameters[19]=(float)_hollow;
        _fade=AwaitingActivation?0:Math.Clamp(Fade,0,1); // native monotonic-clock envelope, independent of Dispatcher cadence
        _parameters[20]=(float)_fade;
        _parameters[21]=_completed ? (float)(.6*Math.Exp(-(Environment.TickCount64-_completedAt)/500.0)) : 0;
        _parameters[22]=_options.ReducedMotion?10:_options.EnergySaver?30:0;
        _parameters[23]=_options.ReducedMotion?1:0;
        var g=_options.IntelligenceGlow;
        _parameters[32]=(float)Math.Clamp(g.Width,6,200);
        _parameters[33]=(float)Math.Clamp(g.Rim,0,2);
        _parameters[34]=(float)Math.Clamp(g.Band,0,3);
        _parameters[35]=(float)Math.Clamp(g.Inward,.1,2);
        _parameters[36]=(float)(Math.Clamp(g.Flow,0,3)*Math.Clamp(_options.Speed,.05,3));
        _parameters[37]=(float)Math.Clamp(g.Breathing,0,1.5);
        _parameters[38]=(float)Math.Clamp(g.Perturbation,0,2);
        _parameters[39]=(float)Math.Clamp(g.Burst,0,3);
        _parameters[40]=(float)Math.Clamp(g.ActivationSeconds,.2,2);
        _parameters[41]=(float)Math.Clamp(g.Settlement,.2,4);
        _parameters[42]=(float)Math.Clamp(g.DissolveSeconds,.15,2);
        _parameters[43]=(float)Math.Clamp(g.Radius,0,100);
        _parameters[44]=g.Mode switch {"Phase02Legacy"=>0,"ReferencePort"=>1,_=>2};
        _parameters[45]=Transferring?1:0;
        Array.Clear(_parameters,64,32);
        if(Symphony is {} timeline&&timeline.Position<=timeline.End&&!_options.ReducedMotion&&!SuppressBurst){
            for(var i=0;i<Math.Min(5,timeline.Waves.Count);i++){var w=timeline.Waves[i];_parameters[64+i*4]=(float)w.Start;_parameters[65+i*4]=(float)w.Duration;_parameters[66+i*4]=(float)w.Strength;}
            _parameters[84]=timeline.Kind=="Entrance"?1:2;_parameters[86]=(float)timeline.Range;_parameters[87]=(float)timeline.Width;
            _parameters[88]=(float)Math.Floor(timeline.Anchor);_parameters[89]=(float)(timeline.Anchor-Math.Floor(timeline.Anchor));_parameters[90]=(float)timeline.End;_parameters[91]=(float)timeline.Decay;
            _parameters[92]=timeline.Id;
        }
        if(Completed&&Symphony is {Kind:"Completion"} ended&&ended.Position>ended.End&&!_options.ReducedMotion)_parameters[22]=15;
        spectral_set(_renderer,_parameters);
    }
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern void spectral_raise(IntPtr renderer);
    public void Raise(){if(_renderer!=IntPtr.Zero)spectral_raise(_renderer);}
    public void Capture(string path)=>Marshal.ThrowExceptionForHR(spectral_capture(_renderer,Path.GetFullPath(path)));
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern void spectral_activation_anchor(IntPtr renderer,double qpc);
    public void ActivateAt(double anchor){if(_renderer==IntPtr.Zero)return;AwaitingActivation=false;spectral_activation_anchor(_renderer,anchor);Fade=1;Update();}
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern void spectral_validation_clock(IntPtr renderer,double seconds);
    internal void FreezeForValidation(double seconds)=>spectral_validation_clock(_renderer,seconds);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)] static extern void spectral_visible(IntPtr renderer,int visible);
    public void Pause(){_settingsTimer.Stop();if(_renderer!=IntPtr.Zero)spectral_visible(_renderer,0);}
    public void Stop()
    {
        _settingsTimer.Stop();
        if(_renderer==IntPtr.Zero)return;
        spectral_destroy(_renderer);_renderer=IntPtr.Zero;
    }
    public void Dispose()=>Stop();
}

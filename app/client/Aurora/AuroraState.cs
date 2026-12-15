// SPDX-License-Identifier: GPL-2.0-only
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace NekoDrop.Aurora;

public enum TaskPhase { Idle, IncomingRequest, AwaitingAcceptance, Preparing, Transferring, Completed, Partial, Rejected, Cancelled, Failed }
public enum UiPhase { Hidden, ReceiveEntering, ReceiveRequest, ReceiveProgress, ReceiveCompleted, SendOrb, SendFileSelection, SendReady, SendWaiting, SendExpanding, SendCompleted, Dismissing }
public sealed class AuroraOptions
{
    [System.Text.Json.Serialization.JsonExtensionData] public Dictionary<string, JsonElement>? ExtraFields { get; set; }
    public int SchemaVersion { get; set; }=6;
    public SymphonyOptions Symphony { get; set; }=new();
    public SpectralOptions Spectral { get; set; } = new();
    public IntelligenceGlowOptions IntelligenceGlow { get; set; } = new();
    public bool Enabled { get; set; } = true;
    public bool ReceiveAnimation { get; set; } = true;
    public bool SendAnimation { get; set; } = true;
    public bool NotifyHiddenCompletion { get; set; }
    public string FullScreenPolicy { get; set; } = "Allow";
    public string Direction { get; set; } = "LeftToRight";
    public double Brightness { get; set; } = .85;
    public double Opacity { get; set; } = .94;
    public double Speed { get; set; } = 1;
    public double Glow { get; set; } = 1;
    public bool ReducedMotion { get; set; }
    public bool EnergySaver { get; set; }
    public string Monitor { get; set; } = "Active";
    public bool DoubleClickHide { get; set; } = true;
    public bool ClickDismiss { get; set; } = true;
    public bool Sound { get; set; } = true;
    public double Volume { get; set; } = .65;
    public string SoundPath { get; set; } = DefaultSound;
    public static string DefaultSound => Path.Combine(AppContext.BaseDirectory,"Sounds","Completion.mp3");
    public static string DefaultArrival => Path.Combine(AppContext.BaseDirectory,"Sounds","Arrival.wav");
    public static string PersonalDefaultSound => DefaultSound;
    public static string ResolveSound(string path,bool arrival=false){
        if(File.Exists(path))return path;
        var builtIn=arrival?DefaultArrival:DefaultSound;
        return File.Exists(builtIn)?builtIn:Path.Combine(AppContext.BaseDirectory,"Sounds",arrival?"Arrival.wav":"Completion.wav");
    }
    static bool WasGeneratedDefault(string path,bool arrival){
        try{
            var old=Path.Combine(AppContext.BaseDirectory,"Sounds",arrival?"Arrival.wav":"Completion.wav");
            if(!string.Equals(Path.GetFullPath(path),old,StringComparison.OrdinalIgnoreCase)||!File.Exists(old))return false;
            using var stream=File.OpenRead(old);var hash=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream));
            return hash==(arrival?"B31FDCCBB7B93D7C51FDBE88D8FAE78DF0450274130D1DC22718AA4E917311FC":"E61A4F0EBE15F5CF551A1472FD7CEF61BD0585288640BCA64BDC2394DFD699DB");
        }catch(Exception){return false;}
    }
    public string SendKey { get; set; } = "Ctrl+Alt+Shift+D";
    public string AcceptKey { get; set; } = "Ctrl+Alt+Shift+A";
    public string RejectKey { get; set; } = "Ctrl+Alt+Shift+R";
    public string HideKey { get; set; } = "Ctrl+Alt+Shift+H";
    public string RestoreKey { get; set; } = "Ctrl+Alt+Shift+P";
    public static string ConfigPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AuroraDrop", "aurora.json");
    public static AuroraOptions Load(string? path=null)
    {
        try { var o=JsonSerializer.Deserialize<AuroraOptions>(File.ReadAllText(path??ConfigPath)) ?? new();if(string.IsNullOrWhiteSpace(o.SoundPath)||WasGeneratedDefault(o.SoundPath,false))o.SoundPath=DefaultSound;o.Symphony??=new();if(WasGeneratedDefault(o.Symphony.ArrivalPath,true))o.Symphony.ArrivalPath=DefaultArrival;o.Symphony.Validate();VisualParameters.Validate(o);return o; }
        catch (Exception) { return new(); }
    }
    public void Save(string? path=null)
    {
        path=Path.GetFullPath(path??ConfigPath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (File.Exists(path)) File.Copy(path, path + "." + DateTime.UtcNow.Ticks + ".bak");
        File.WriteAllText(path, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
public sealed class AuroraTask
{
    internal long Sequence { get; set; }
    public required string Id { get; init; }
    public bool Receive { get; init; }
    public string Peer { get; set; } = "";
    public string Summary { get; set; } = "";
    public int FileCount { get; init; }
    public string Folder { get; set; } = "";
    public string Error { get; set; } = "";
    public TaskPhase Phase { get; set; }
    public bool Hidden { get; set; }
    public bool ArrivalSignalled { get; set; }
    public bool RequestSeen { get; set; }
    public bool EntryPresented { get; set; }
    public double CompletedAt { get; set; }
    public SymphonyTimeline? CompletionFeedback { get; set; }
    public bool Answered { get; set; }
    public double Done { get; set; }
    public double Total { get; set; }
    public double? Rate { get; set; }
    public long LastTick { get; set; } = Stopwatch.GetTimestamp();
    public double LastBytes { get; set; }
    public bool Terminal => Phase is TaskPhase.Completed or TaskPhase.Partial or TaskPhase.Rejected or TaskPhase.Cancelled or TaskPhase.Failed;
    public void Sample(double done, double total)
    {
        var now = Stopwatch.GetTimestamp();
        var seconds = (now - LastTick) / (double)Stopwatch.Frequency;
        if (done < LastBytes) { LastBytes = done; LastTick = now; Rate = null; }
        else if (seconds >= .25)
        {
            var rate = (done - LastBytes) / seconds;
            Rate = Rate is { } old ? old * .65 + rate * .35 : rate;
            LastBytes = done; LastTick = now;
        }
        Done = done; Total = total;
    }
    public string Detail => Phase == TaskPhase.Transferring
        ? $"{Size(Done)} / {(Total > 0 ? Size(Total) : (L.Code=="en"?"Unknown size":"大小未知"))}  ·  {(Rate is > 0 ? Size(Rate.Value) + "/s" : (L.Code=="en"?"Measuring":"测速中"))}  ·  {(Rate is > 0 && Total >= Done ? TimeSpan.FromSeconds(Math.Min(864000, (Total-Done)/Rate.Value)).ToString(@"hh\:mm\:ss") : (L.Code=="en"?"ETA unavailable":"剩余时间未知"))}" : Phase switch
        { TaskPhase.IncomingRequest => (L.Code=="en"?"Incoming files":"请求接收文件"), TaskPhase.AwaitingAcceptance => (L.Code=="en"?"Waiting for approval":"等待对方接受"), TaskPhase.Partial => L.T("send.partialTitle"), TaskPhase.Completed => (L.Code=="en"?"Completed · ":"已完成 · ") + Folder, TaskPhase.Preparing => (L.Code=="en"?"Preparing":"正在准备"), TaskPhase.Rejected => Receive ? (L.Code=="en"?"Declined":"已拒绝") : (L.Code=="en"?"Declined by recipient":"对方已拒绝"), TaskPhase.Cancelled => (L.Code=="en"?"Cancelled":"已取消"), TaskPhase.Failed => (L.Code=="en"?"Transfer failed · ":"传输失败 · ") + Error, _ => "" };
    public static string Size(double n) => n >= 1073741824 ? $"{n/1073741824:0.0} GiB" : n >= 1048576 ? $"{n/1048576:0.0} MiB" : n >= 1024 ? $"{n/1024:0.0} KiB" : $"{n:0} B";
}
/// <summary>Only real engine events enter here in production. UI visibility has no engine side effects.</summary>
public sealed class AuroraCoreAdapter
{
    long _sequence;
    public Dictionary<string, AuroraTask> Tasks { get; } = new(StringComparer.Ordinal);
    public event Action<AuroraTask>? Changed;
    public event Action<AuroraTask>? Received;
    public event Action<AuroraTask>? Completed;
    public event Action<AuroraTask>? Activated;
    void PruneCompleted(){var old=Tasks.Values.Where(t=>t.Terminal).OrderBy(t=>t.Sequence).ToArray();foreach(var task in old.Take(Math.Max(0,old.Length-256)))Tasks.Remove(task.Id);}
    static string S(JsonObject o, string k) => (string?)o[k] ?? "";
    static double N(JsonObject o, string k) => double.TryParse(o[k]?.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n) && double.IsFinite(n) ? Math.Max(0,n) : 0;
    public void StartSend(string id, string peer, IEnumerable<string> files)
    {
        if (id.Length == 0 || Tasks.ContainsKey(id)) return;
        var names = files.Select(Path.GetFileName).ToArray();
        var t = new AuroraTask { Sequence=++_sequence, Id=id, Peer=peer, Receive=false, FileCount=names.Length, Summary=string.Join(" · ", names), Phase=TaskPhase.AwaitingAcceptance };
        PruneCompleted();Tasks[id] = t; Changed?.Invoke(t);
    }
    public bool Answer(string id, bool accept)
    {
        if (!Tasks.TryGetValue(id, out var t) || t.Phase != TaskPhase.IncomingRequest || t.Answered) return false;
        t.Answered=true; t.Phase=accept ? TaskPhase.Preparing : TaskPhase.Rejected; Changed?.Invoke(t); return true;
    }
    public void Feed(JsonObject o, bool autoAccepted = false)
    {
        var ev=S(o,"event"); var id=S(o,"id");
        if (id.Length == 0 || ev is not ("asked" or "incoming" or "stored" or "lost" or "send")) return;
        if (!Tasks.TryGetValue(id,out var t))
        {
            if (ev == "send") return;
            t=new AuroraTask { Sequence=++_sequence, Id=id, Receive=true }; Tasks.Add(id,t);
        }
        if (t.Terminal || t.Receive == (ev == "send")) return;
        if (t.Phase == TaskPhase.IncomingRequest && ev is "incoming" or "stored") return;
        if (ev == "send" && t.Phase == TaskPhase.Transferring && S(o,"state") == "asking") return;
        switch(ev)
        {
            case "asked":
                if (t.RequestSeen || t.Phase == TaskPhase.Transferring) return;
                t.RequestSeen=true;
                t.Peer=S(o,"sender");
                t.Summary=o["files"] is JsonArray files ? string.Join(" · ",files.Select(f=>f is JsonObject fo ? (string?)fo["name"] ?? (L.Code=="en"?"File":"文件") : f?.ToString())) : (L.Code=="en"?"File details unavailable":"文件信息未提供");
                if (o["pin"]?.ToString() is { Length: 4 } pin && pin.All(char.IsAsciiDigit))
                    t.Summary = L.F("qs.pin", pin) + " · " + t.Summary;
                t.Answered=autoAccepted;
                if(!t.ArrivalSignalled)t.Phase=autoAccepted ? TaskPhase.Preparing : TaskPhase.IncomingRequest; break;
            case "incoming": t.Phase=TaskPhase.Transferring; t.Sample(N(o,"done"),N(o,"total")); break;
            case "lost": t.Error=S(o,"reason");t.Phase=t.Error switch { "cancelled"=>TaskPhase.Cancelled, "declined" or "rejected"=>TaskPhase.Rejected, _=>TaskPhase.Failed }; break;
            case "stored":
                // The engine emits stored only after extraction/storage. Also require local files to exist.
                t.Folder=S(o,"folder");
                var names=o["names"] as JsonArray ?? o["files"] as JsonArray;
                var safe = names is { Count: > 0 } && t.Folder.Length>0 && names.All(f=>
                {
                    var name=f is JsonObject fo ? (string?)fo["name"] : f?.ToString();
                    if (string.IsNullOrEmpty(name)) return false;
                    var root=Path.TrimEndingDirectorySeparator(Path.GetFullPath(t.Folder))+Path.DirectorySeparatorChar;
                    var path=Path.GetFullPath(Path.Combine(t.Folder,name));
                    return path.StartsWith(root,StringComparison.OrdinalIgnoreCase) && (File.Exists(path)||Directory.Exists(path));
                });
                t.Phase=safe ? TaskPhase.Completed : TaskPhase.Failed;
                if(!safe)t.Error=(L.Code=="en"?"Unable to verify saved files":"引擎报告保存完成，但未能核实全部本地文件");
                if (safe) Received?.Invoke(t); break;
            case "send":
                t.Error=S(o,"reason");
                t.Phase=S(o,"state") switch { "asking" when t.Phase != TaskPhase.Transferring=>TaskPhase.AwaitingAcceptance, "sending" or "finishing"=>TaskPhase.Transferring, "sent" or "done" when (bool?)o["allFilesSent"] == false=>TaskPhase.Partial, "sent" or "done"=>TaskPhase.Completed, "declined" or "rejected"=>TaskPhase.Rejected, "cancelled"=>TaskPhase.Cancelled, "failed"=>S(o,"reason")=="cancelled" ? TaskPhase.Cancelled : TaskPhase.Failed, "timeout" or "disconnected" or "interrupted"=>TaskPhase.Failed, _=>t.Phase };
                if (t.Phase == TaskPhase.Partial)
                {
                    var count = (o["sentItems"] as JsonArray ?? new JsonArray()).OfType<JsonValue>()
                        .Select(v => v.TryGetValue<int>(out var n) ? n : -1)
                        .Where(n => n >= 0 && n < t.FileCount).Distinct().Count();
                    t.Summary = L.F("send.partial",count,t.FileCount);
                }
                t.Sample(o["done"] is null ? N(o,"sent") : N(o,"done"),N(o,"total")); break;
        }
        if(t.Phase==TaskPhase.Completed)t.CompletedAt=SymphonyTimeline.Now;
        Changed?.Invoke(t);
        if(ev=="asked"&&!t.ArrivalSignalled){t.ArrivalSignalled=true;Activated?.Invoke(t);}
        if(t.Phase==TaskPhase.Completed)Completed?.Invoke(t);PruneCompleted();
    }
}

// SPDX-License-Identifier: GPL-2.0-only
using System.Diagnostics;
using System.Runtime.InteropServices;
namespace NekoDrop.Aurora;

internal sealed class ResourceMonitor : IDisposable
{
    [DllImport("user32.dll")] static extern uint GetGuiResources(IntPtr process,uint flags);
    [DllImport("pdh.dll",CharSet=CharSet.Unicode)] static extern uint PdhOpenQuery(string? source,IntPtr data,out IntPtr query);
    [DllImport("pdh.dll",CharSet=CharSet.Unicode)] static extern uint PdhAddEnglishCounter(IntPtr query,string name,IntPtr data,out IntPtr counter);
    [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr query);
    [DllImport("pdh.dll",CharSet=CharSet.Unicode)] static extern uint PdhGetFormattedCounterArray(IntPtr counter,uint format,ref uint bytes,ref uint count,IntPtr values);
    [DllImport("pdh.dll")] static extern uint PdhCloseQuery(IntPtr query);
    IntPtr _query,_dedicated,_shared,_engines;
    readonly Stopwatch _clock=Stopwatch.StartNew();
    public string GpuStatus { get; private set; }="Unavailable";
    public ResourceMonitor(){if(PdhOpenQuery(null,IntPtr.Zero,out _query)==0&&PdhAddEnglishCounter(_query,@"\GPU Process Memory(*)\Dedicated Usage",IntPtr.Zero,out _dedicated)==0&&PdhAddEnglishCounter(_query,@"\GPU Process Memory(*)\Shared Usage",IntPtr.Zero,out _shared)==0)GpuStatus="Available";
        if (_query!=IntPtr.Zero) PdhAddEnglishCounter(_query,@"\GPU Engine(*)\Utilization Percentage",IntPtr.Zero,out _engines);
    }
    long? Read(IntPtr counter){
        if(counter==IntPtr.Zero)return null;uint bytes=0,count=0;
        var status=PdhGetFormattedCounterArray(counter,0x400,ref bytes,ref count,IntPtr.Zero);
        if(status!=0x800007D2||bytes==0)return null;
        var buffer=Marshal.AllocHGlobal((int)bytes);
        try{if(PdhGetFormattedCounterArray(counter,0x400,ref bytes,ref count,buffer)!=0)return null;long total=0;var matched=false;
            for(var i=0;i<count;i++){var row=IntPtr.Add(buffer,i*24);var name=Marshal.PtrToStringUni(Marshal.ReadIntPtr(row))??"";var state=Marshal.ReadInt32(row,8);if(name.Contains($"pid_{Environment.ProcessId}_",StringComparison.OrdinalIgnoreCase)&&state is 0 or 1){total+=Marshal.ReadInt64(row,16);matched=true;}}
            return matched?total:null;
        }finally{Marshal.FreeHGlobal(buffer);}
    }
    public sealed record Sample(DateTimeOffset Utc,double Elapsed,string Scene,string Phase,int Cycle,int Handles,int Threads,uint UserObjects,uint GdiObjects,long WorkingSet,long PrivateBytes,long? GpuDedicated,long? GpuShared,int RetainedSurfaces,double CpuSeconds,long? GpuEnginePercent);
    public Sample Take(string scene,string phase,int cycle,int retained){
        if(_query!=IntPtr.Zero)PdhCollectQueryData(_query);
        using var p=Process.GetCurrentProcess();p.Refresh();return new(DateTimeOffset.UtcNow,_clock.Elapsed.TotalSeconds,scene,phase,cycle,p.HandleCount,p.Threads.Count,GetGuiResources(p.Handle,1),GetGuiResources(p.Handle,0),p.WorkingSet64,p.PrivateMemorySize64,Read(_dedicated),Read(_shared),retained,p.TotalProcessorTime.TotalSeconds,Read(_engines));
    }
    public void Dispose(){if(_query!=IntPtr.Zero){PdhCloseQuery(_query);_query=IntPtr.Zero;}}
}

// SPDX-License-Identifier: GPL-2.0-only
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
namespace NekoDrop.Aurora;
internal static class AuroraNative
{
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int n);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int n,int v);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    public static uint Dpi(Window window)=>GetDpiForWindow(new WindowInteropHelper(window).Handle);
    [StructLayout(LayoutKind.Sequential)] struct NativeRect {public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out NativeRect rect);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder text,int capacity);
    public static bool FullScreenApp(System.Drawing.Rectangle display)
    {
        var h=GetForegroundWindow();var name=new System.Text.StringBuilder(128);GetClassName(h,name,128);
        if(name.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd")return false;
        if(!GetWindowRect(h,out var r))return false;
        return r.Left<=display.Left&&r.Top<=display.Top&&r.Right>=display.Right&&r.Bottom>=display.Bottom;
    }
    public static System.Drawing.Rectangle Bounds(Window window)
    {
        GetWindowRect(new WindowInteropHelper(window).Handle,out var r);
        return System.Drawing.Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);
    }
    public static void PositionPanel(Window window,System.Drawing.Rectangle display,bool orb)
    {
        var h=new WindowInteropHelper(window).Handle;
        // Move to the destination monitor first, allowing WM_DPICHANGED to settle.
        SetWindowPos(h,IntPtr.Zero,display.X+display.Width/2,display.Y+6,0,0,0x1|0x4|0x10);
        var scale=Math.Max(96,GetDpiForWindow(h))/96.0;
        var width=window.Width*scale;var height=window.Height*scale;
        var x=(int)Math.Round(display.X+(display.Width-width)/2);
        var y=orb?(int)Math.Round(display.Y+(display.Height-height)/2):display.Y+6;
        SetWindowPos(h,IntPtr.Zero,x,y,0,0,0x1|0x4|0x10);
    }
    public static void Place(Window window,System.Drawing.Rectangle bounds,bool through,bool topmost=true)
    {
        var h=new WindowInteropHelper(window).EnsureHandle();
        SetWindowLong(h,-20,GetWindowLong(h,-20)|0x08000000|0x80|(through?0x20:0));
        SetWindowPos(h,new IntPtr(topmost?-1:-2),bounds.X,bounds.Y,0,0,0x1|0x10);
        SetWindowPos(h,new IntPtr(topmost?-1:-2),bounds.X,bounds.Y,bounds.Width,bounds.Height,0x10|0x40);
    }
    public static void Raise(Window window)=>SetWindowPos(new WindowInteropHelper(window).Handle,new IntPtr(-1),0,0,0,0,0x1|0x2|0x10);
    delegate IntPtr MouseProc(int code,IntPtr wp,IntPtr lp);
    [StructLayout(LayoutKind.Sequential)] struct MouseData { public int X,Y; public uint Data,Flags,Time;public IntPtr Extra; }
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id,MouseProc proc,IntPtr module,uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr wp,IntPtr lp);
    [DllImport("user32.dll")] public static extern uint GetDoubleClickTime();
    // Observer only. Every event is forwarded; no input is ever consumed.
    internal sealed class MouseObserver : IDisposable
    {
        readonly MouseProc _proc;readonly IntPtr _hook;
        public MouseObserver(Action<int,int> click)
        {
            _proc=(code,wp,lp)=> { if(code>=0 && wp.ToInt32()==0x202) { var d=Marshal.PtrToStructure<MouseData>(lp); System.Windows.Application.Current.Dispatcher.BeginInvoke(()=>click(d.X,d.Y)); } return CallNextHookEx(IntPtr.Zero,code,wp,lp); };
            _hook=SetWindowsHookEx(14,_proc,IntPtr.Zero,0);
        }
        public void Dispose(){if(_hook!=IntPtr.Zero)UnhookWindowsHookEx(_hook);}
    }
}

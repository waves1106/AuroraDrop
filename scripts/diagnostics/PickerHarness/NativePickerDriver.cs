// SPDX-License-Identifier: GPL-2.0-only
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Automation;
namespace NekoDrop.Diagnostics;

// Separate process: UIA never runs on, or loads into, the WPF controller's UI thread.
internal static class NativePickerDriver
{
    internal sealed record Request(int Cycle,string[] Paths);
    delegate bool EnumProc(IntPtr h,IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc callback,IntPtr p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder text,int size);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetKeyboardLayout(uint thread);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
    internal static List<IntPtr> Dialogs(int pid){var list=new List<IntPtr>();EnumWindows((h,_)=>{GetWindowThreadProcessId(h,out var owner);var name=new System.Text.StringBuilder(100);GetClassName(h,name,100);if(owner==pid&&name.ToString()=="#32770")list.Add(h);return true;},IntPtr.Zero);return list;}
    internal static void CloseOwned(int pid){foreach(var h in Dialogs(pid))PostMessage(h,0x10,IntPtr.Zero,IntPtr.Zero);}
    static AutomationElement? Find(AutomationElement root,string id,ControlType? type=null)=>root.FindFirst(TreeScope.Descendants,type is null?new PropertyCondition(AutomationElement.AutomationIdProperty,id):new AndCondition(new PropertyCondition(AutomationElement.AutomationIdProperty,id),new PropertyCondition(AutomationElement.ControlTypeProperty,type)));
    static AutomationElement FileEdit(AutomationElement root){
        var host=Find(root,"1148");
        var edit=host?.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit));
        if(edit is not null)return edit;
        edit=Find(root,"1148",ControlType.Edit);
        if(edit is not null)return edit;
        foreach(AutomationElement candidate in root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit))){
            var name=candidate.Current.Name;
            if(name.StartsWith("文件名",StringComparison.Ordinal)||name.StartsWith("File name",StringComparison.OrdinalIgnoreCase))return candidate;
        }
        throw new InvalidOperationException("UIA filename Edit not identified; refusing to type into another control");
    }
    static void Invoke(AutomationElement root,string id){var button=Find(root,id,ControlType.Button)??throw new InvalidOperationException("Dialog button not identified: "+id);((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke();}
    static object Drive(int pid,Request request){
        var watch=Stopwatch.StartNew();List<IntPtr> dialogs=[];
        while(watch.Elapsed.TotalSeconds<8){dialogs=Dialogs(pid);if(dialogs.Count>0)break;Thread.Sleep(50);}
        if(dialogs.Count!=1)throw new InvalidOperationException("Expected exactly one native dialog, got "+dialogs.Count);
        Thread.Sleep(200); // Let the host record foreground ownership before UIA closes it.
        var handle=dialogs[0];var foreground=GetForegroundWindow()==handle;
        var thread=GetWindowThreadProcessId(handle,out _);var layout=GetKeyboardLayout(thread).ToInt64().ToString("X");
        var root=AutomationElement.FromHandle(handle);string? supplied=null,readback=null;
        if(request.Paths.Length==0)Invoke(root,"2");
        else{
            var paths=request.Paths.Select(Path.GetFullPath).ToArray();
            if(paths.Any(path=>!File.Exists(path)||path.Contains('"')))throw new InvalidOperationException("Missing file or invalid quote in fixture path");
            supplied=string.Join(" ",paths.Select(path=>"\""+path+"\""));
            var edit=FileEdit(root);var value=(ValuePattern)edit.GetCurrentPattern(ValuePattern.Pattern);
            if(value.Current.IsReadOnly)throw new InvalidOperationException("Filename is read-only");
            value.SetValue(supplied);readback=value.Current.Value;
            if(readback!=supplied)throw new InvalidOperationException("ValuePattern readback differs from requested paths");
            Invoke(root,"1");
        }
        watch.Restart();
        while(watch.Elapsed.TotalSeconds<6){
            dialogs=Dialogs(pid);if(dialogs.Count==0)return new{request.Cycle,pass=true,nativeDialogs=1,dialogHwnd=handle.ToInt64(),foreground,supplied,readback,keyboardLayout=layout,clipboardAccessed=false,method="UIA ValuePattern + InvokePattern; no SendKeys",invalidNameDialog=false};
            var error=dialogs.FirstOrDefault(h=>h!=handle);
            if(error!=IntPtr.Zero){
                var element=AutomationElement.FromHandle(error);
                var messages=element.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Text));
                var text=string.Join(" | ",messages.Cast<AutomationElement>().Select(x=>x.Current.Name));
                CloseOwned(pid);throw new InvalidOperationException("Native validation/error popup: "+text);
            }
            Thread.Sleep(50);
        }
        CloseOwned(pid);throw new TimeoutException("Native dialog did not close after UIA action");
    }
    internal static int Run(int pid,int cycles,string folder){
        void Save(string path,object data){File.WriteAllText(path+".tmp",JsonSerializer.Serialize(data));File.Move(path+".tmp",path);}
        for(var i=0;i<cycles;i++){
            var path=Path.Combine(folder,$"request-{i:D3}.json");var response=Path.Combine(folder,$"response-{i:D3}.json");
            while(!File.Exists(path)){if(File.Exists(Path.Combine(folder,"stop-driver")))return 0;Thread.Sleep(40);}
            try{var request=JsonSerializer.Deserialize<Request>(File.ReadAllText(path))!;var result=Drive(pid,request);Save(response,result);}
            catch(Exception e){
                var controls=new List<object>();
                foreach(var h in Dialogs(pid))try{foreach(AutomationElement el in AutomationElement.FromHandle(h).FindAll(TreeScope.Descendants,new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button))))controls.Add(new{el.Current.Name,el.Current.AutomationId,el.Current.ClassName,type=el.Current.ControlType.ProgrammaticName});}catch(ElementNotAvailableException){}
                CloseOwned(pid);Save(response,new{cycle=i,pass=false,classification="AutomationToolFailure",error=e.ToString(),controls});return 1;
            }
        }
        return 0;
    }
}

// SPDX-License-Identifier: GPL-2.0-only
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
namespace NekoDrop;
/// <summary>Focused WPF key capture only. No global keyboard hook or keystroke log.</summary>
public sealed class ShortcutRecorder : Button
{
    string _value="";
    IDisposable? _suspension;
    bool _recording;
    Key _releaseKey=Key.None;
    public event Action<string>? Captured;
    public bool IsRecording=>_recording;
    public string Value { get=>_value;set{_value=value;Refresh();} }
    public ShortcutRecorder(){Unloaded+=(_,_)=>CancelRecording();ToolTip="点击后按组合键；Esc 取消；无修饰键 Backspace 清除";}
    void Refresh()=>Content=IsRecording?"请按下快捷键…":string.IsNullOrEmpty(_value)?"未设置":Hotkey.Show(_value);
    public void BeginRecording(){if(IsRecording)return;CancelRecording();_suspension=Hotkey.SuspendAll();_recording=true;Focus();Refresh();}
    public void CancelRecording(){_recording=false;_releaseKey=Key.None;_suspension?.Dispose();_suspension=null;Refresh();if(Hotkey.RestoreError.Length>0){ToolTip=Hotkey.RestoreError;Content=Hotkey.Show(_value)+" ⚠";}}
    void Finish(Key key){_recording=false;_releaseKey=key;Refresh();Captured?.Invoke(Value);}
    protected override void OnClick(){if(IsRecording)CancelRecording();else BeginRecording();base.OnClick();}
    public bool Capture(Key key,ModifierKeys modifiers,bool repeated=false)
    {
        if(!IsRecording)return false;if(repeated)return true;
        if(key==Key.Escape){CancelRecording();_releaseKey=key;return true;}
        if(key==Key.Back&&modifiers==ModifierKeys.None){Value="";Finish(key);return true;}
        var combo=Hotkey.FromKeys(modifiers,key);if(combo is null)return true;
        if(!Hotkey.TryParse(combo,out _,out _)){ToolTip="此组合键由系统保留或无效";return true;}
        Value=combo;Finish(key);return true;
    }
    protected override void OnPreviewKeyDown(KeyEventArgs e){
        var main=e.Key==Key.System?e.SystemKey:e.Key==Key.ImeProcessed?e.ImeProcessedKey:e.Key;
        if(_releaseKey==main){e.Handled=true;return;}
        if(IsRecording){var key=main;var mods=Keyboard.Modifiers;
            if(Keyboard.IsKeyDown(Key.LWin)||Keyboard.IsKeyDown(Key.RWin))mods|=ModifierKeys.Windows;
            e.Handled=Capture(key,mods,e.IsRepeat);return;}base.OnPreviewKeyDown(e);
    }
    protected override void OnPreviewKeyUp(KeyEventArgs e){var key=e.Key==Key.System?e.SystemKey:e.Key;if(_releaseKey==key){CancelRecording();e.Handled=true;}else if(IsRecording)e.Handled=true;else base.OnPreviewKeyUp(e);}
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e){CancelRecording();base.OnLostKeyboardFocus(e);}
}

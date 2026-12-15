// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Text.Json;
using NekoDrop.Aurora;
namespace NekoDrop;

internal static class PhaseFixtures
{
    public static int Run(string dir)
    {
        if (!Path.IsPathFullyQualified(dir) || Directory.Exists(dir)) return 2;
        Directory.CreateDirectory(dir);
        Settings.ReadOnly = true;
        ModuleSettings.Folder = Path.Combine(dir,"modules");
        var checks = new List<string>();
        void Check(bool ok,string name)
        {
            if (!ok) throw new InvalidOperationException(name);
            checks.Add(name);
        }
        try
        {
            var legacy = Path.Combine(dir,"legacy.json");
            var invalid = Path.Combine(dir,"invalid.json");
            var visual = Path.Combine(dir,"visual.json");
            var destination = Path.Combine(dir,"receive");
            var sound = Path.Combine(dir,"sound.wav");
            File.WriteAllText(legacy, JsonSerializer.Serialize(new { SaveFolder=destination, Ask=false,
                PluginsOff=new[]{"org.example.echo"}, FutureOption=77, Language="en" }));
            File.WriteAllText(invalid, "{");
            File.WriteAllText(visual,JsonSerializer.Serialize(new {Brightness=0.7,SoundPath=sound,FutureVisual=2}));
            var s = Settings.LoadFrom(legacy);
            Check(Settings.LoadFrom(Path.Combine(dir,"missing")).AutoAcceptMode=="off","missing config safe defaults");
            Check(s.SaveFolder==destination && s.Language=="en","legacy receive folder and language");
            Check(!s.Ask && s.AutoAcceptMode=="everyone","legacy explicit auto-accept");
            Check(s.PluginsOff.Contains("org.example.echo"),"plugin state");
            Check(JsonSerializer.Serialize(s).Contains("\"FutureOption\":77"),"unrecognized fields retained");
            Check(Settings.LoadFrom(invalid).Unreadable && File.ReadAllText(invalid)=="{","invalid config preserved");
            var options=AuroraOptions.Load(visual);
            Check(options.SoundPath==sound && options.Brightness==0.7,"custom audio and visual");
            Check(JsonSerializer.Serialize(options).Contains("\"FutureVisual\":2"),"visual extension retained");
            PluginSelfTest.Offline(Check);
            var plugin=PluginSelfTest.Example();
            Check(PluginPermissions.Denied(plugin.Id).Contains(PluginPermissions.Internet),"sensitive defaults off");
            PluginPermissions.SetAllowed(plugin.Id,PluginPermissions.Internet,true);
            Check(!PluginPermissions.Denied(plugin.Id).Contains(PluginPermissions.Internet),"explicit permission");
            PluginPermissions.SetAllowed(plugin.Id,PluginPermissions.Internet,false);
            Check(PluginPermissions.Denied(plugin.Id).Contains(PluginPermissions.Internet),"permission revoked");
            Check(PluginPermissions.Denied(plugin.Id).Contains(PluginPermissions.ClipboardRead),"no implicit clipboard permission");
            return 0;
        }
        catch(Exception ex) { File.WriteAllText(Path.Combine(dir,"error.log"),ex.ToString()); return 1; }
        finally { File.WriteAllText(Path.Combine(dir,"checks.json"),JsonSerializer.Serialize(checks)); }
    }
}

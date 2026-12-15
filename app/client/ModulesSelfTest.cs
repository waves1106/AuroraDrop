using System.IO;

namespace NekoDrop;

/// <summary>--modules-selftest: reading modules.json and applying it to settings.</summary>
internal static class ModulesSelfTest
{
    public static int Run()
    {
        var fails = 0;
        void Check(bool ok, string what) { if (!ok) { fails++; Console.Error.WriteLine($"FAIL {what}"); } }
        var dir = Path.Combine(Path.GetTempPath(), $"aurora-modules-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        var file = Path.Combine(dir, "modules.json");
        try
        {
            Modules.Load(Path.Combine(dir, "missing.json"));
            Check(!Modules.Managed && Modules.All.All(Modules.Has), "no file: every module on");

            File.WriteAllText(file, """{ "modules": ["quickshare", "list", "grid", "retired"] }""");
            Modules.Load(file);
            Check(Modules.Managed, "file read");
            Check(!Modules.Has("retired") && Modules.Manifests.All(m => Modules.All.Contains(m.Module)), "only supported modules are visible");
            Check(Modules.Has(Modules.QuickShare) && !Modules.Has(Modules.Huawei), "listed / not listed");
            Check(Modules.InstalledViews.SequenceEqual(["list", "grid"]), "installed views");
            var s = new Settings { QuickShareOn = true, HuaweiShareOn = true, FinderLook = true, DragFloatWindow = true, Accent = "rose", DeviceView = "radar" };
            Modules.Apply(s);
            Check(s.QuickShareOn && !s.HuaweiShareOn && !s.FinderLook && !s.DragFloatWindow, "settings of missing modules off");
            Check(s.Accent == "", "no themes: accent follows Windows");
            Check(s.DeviceView == "list", "view moved to an installed one");
            s.DeviceView = "grid"; Modules.Apply(s);
            Check(s.DeviceView == "grid", "installed view kept");

            // New installations require opt-in.
            Check(!Modules.Has(Modules.Clash) && !ClashTun.MayTurnOn(s), "clash: off by default");
            s.ClashLink = ClashTun.Off; Modules.Apply(s);
            Check(!Modules.Has(Modules.Clash) && !ClashTun.MayTurnOn(s), "clash: removed by the user stays off");
            s.ClashLink = ClashTun.Auto; Modules.Apply(s);
            Check(Modules.Has(Modules.Clash) && !Modules.Listed(Modules.Clash) && !ClashTun.MayTurnOn(s), "clash: turned on for this user");
            s.ClashLink = ""; Modules.Apply(s);
            var up = System.Net.NetworkInformation.OperationalStatus.Up;
            Check(ClashTun.IsTun("Meta Tunnel", up) && ClashTun.IsTun("Meta Tunnel #2", up), "clash: mihomo adapter");
            Check(!ClashTun.IsTun("Meta Tunnel", System.Net.NetworkInformation.OperationalStatus.Down), "clash: adapter down");
            Check(!new[] { "Tailscale Tunnel", "winawdl Tunnel", "WireGuard Tunnel", "Wintun Userspace Tunnel", "TAP-Windows Adapter V9" }.Any(d => ClashTun.IsTun(d, up)), "clash: other tunnels");

            file = Path.Combine(dir,"empty.json");
            File.WriteAllText(file, """{ "modules": [] }""");
            Modules.Load(file);
            Check(Modules.InstalledViews.SequenceEqual(["radar"]), "no view listed: radar");

            file = Path.Combine(dir,"invalid.json");
            File.WriteAllText(file, "{ not json");
            Modules.Load(file);
            Check(!Modules.Managed && Modules.Has(Modules.Finder), "unreadable: every module on");
        }
        finally
        {
            Console.WriteLine("Retained generated module fixtures.");
            Modules.Load(Path.Combine(AppContext.BaseDirectory, "modules.json"));
        }
        Console.WriteLine(fails == 0 ? "modules selftest: ok" : $"modules selftest: {fails} failed");
        return fails == 0 ? 0 : 1;
    }
}

// SPDX-License-Identifier: GPL-2.0-only
using System.IO;
using System.Text.Json.Nodes;
namespace NekoDrop.Aurora;
public static class AuroraSelfTest
{
    public static int Run()
    {
        var a=new AuroraCoreAdapter();var checks=new List<string>();var sound=0;
        void Check(bool condition,string name){if(!condition)throw new InvalidOperationException(name);checks.Add(name);}
        JsonObject E(string ev,string id)=>new(){["event"]=ev,["id"]=id};
        a.Received+=_=>sound++;
        var ask=E("asked","r1");ask["sender"]="fixture";ask["files"]=new JsonArray("fixture.txt");a.Feed(ask);
        Check(a.Tasks["r1"].Phase==TaskPhase.IncomingRequest,"incoming waits for user");
        Check(a.Answer("r1",true),"accept once");Check(!a.Answer("r1",true),"duplicate answer blocked");
        var p=E("incoming","r1");p["done"]=10;p["total"]=100;a.Feed(p);a.Tasks["r1"].Hidden=true;
        p["done"]=50;a.Feed(p);Check(a.Tasks["r1"].Done==50 && a.Tasks["r1"].Phase==TaskPhase.Transferring,"hidden task still progresses");
        var dir=Path.Combine(Path.GetTempPath(),"AuroraDrop-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,"fixture.txt"),"fixture");
        var stored=E("stored","r1");stored["folder"]=dir;stored["names"]=new JsonArray("fixture.txt");a.Feed(stored);a.Feed(stored);
        Check(sound==1 && a.Tasks["r1"].Hidden,"hidden success once, no popup reset");
        var bad=E("stored","bad");bad["folder"]=dir;bad["names"]=new JsonArray("missing.txt");a.Feed(bad);
        Check(a.Tasks["bad"].Phase==TaskPhase.Failed && sound==1,"missing file never success");
        var lost=E("lost","cancel");lost["reason"]="cancelled";a.Feed(lost);Check(a.Tasks["cancel"].Phase==TaskPhase.Cancelled && sound==1,"cancel never success");
        a.StartSend("s1","fixture target",["fixture.txt"]);Check(a.Tasks["s1"].Phase==TaskPhase.AwaitingAcceptance,"send waits for real acceptance");
        var send=E("send","s1");send["state"]="sending";a.Feed(send);Check(a.Tasks["s1"].Phase==TaskPhase.Transferring,"real sending event advances state");
        send["state"]="sent";a.Feed(send);Check(a.Tasks["s1"].Phase==TaskPhase.Completed && sound==1,"send has no receive sound");
        var r2=E("asked","r2");a.Feed(r2);Check(a.Tasks["r1"].Phase==TaskPhase.Completed && a.Tasks["r2"].Phase==TaskPhase.IncomingRequest,"independent task identity");
        a.Answer("r2",false);Check(a.Tasks["r2"].Phase==TaskPhase.Rejected,"reject reaches terminal state");
        int successes=0; a.Completed+=_=>successes++;
        a.StartSend("batch","peer",["one","two"]);
        var batch=E("send","batch");batch["state"]="sending";
        batch["total"]=2;batch["done"]=2;a.Feed(batch);
        Check(!a.Tasks["batch"].Terminal,"100 percent is not terminal");
        batch["state"]="done";batch["allFilesSent"]=false;batch["sentItems"]=new JsonArray(0);a.Feed(batch);
        a.StartSend("batch","other",["other"]);batch["allFilesSent"]=true;a.Feed(batch);
        Check(a.Tasks["batch"].Phase==TaskPhase.Partial && successes==0,"partial survives late success");
        var pin=E("asked","pin");pin["pin"]="0123";a.Feed(pin);a.Answer("pin",true);a.Feed(pin);
        Check(a.Tasks["pin"].Summary.Contains("0123")&&!a.Answer("pin",true),"PIN visible and duplicate blocked");
        foreach(var state in new[]{"declined","cancelled","failed"})
        {
            a.StartSend(state,"fixture",["file"]);
            var status=E("send",state);status["state"]=state;a.Feed(status);
            status["state"]="done";a.Feed(status);
            Check(a.Tasks[state].Phase==(state=="declined"?TaskPhase.Rejected:state=="failed"?TaskPhase.Failed:TaskPhase.Cancelled)&&successes==0,state+" stays terminal");
        }
        Check(a.Tasks["batch"].Summary==L.F("send.partial",1,2),"partial reports exact count");
        var consent=E("asked","consent");a.Feed(consent);
        a.Feed(E("incoming","consent"));a.Feed(E("stored","consent"));
        Check(a.Tasks["consent"].Phase==TaskPhase.IncomingRequest,"progress and stored cannot grant consent");
        foreach(var reason in new[]{"timeout","disconnected","interrupted"})
        {
            a.StartSend(reason,"peer",["one"]);var msg=E("send",reason);
            msg["state"]=reason;a.Feed(msg);msg["state"]="sent";a.Feed(msg);
            Check(a.Tasks[reason].Phase==TaskPhase.Failed && successes==0,reason+" rejects late completion");
        }
        a.StartSend("retry","peer",["one"]);
        var retry=E("send","retry");retry["state"]="sending";retry["done"]=9;a.Feed(retry);
        retry["state"]="asking";retry["done"]=0;a.Feed(retry);
        Check(a.Tasks["retry"].Done==9,"late asking cannot rewind transfer");
        retry["state"]="done";a.Feed(retry);a.Feed(retry);
        Check(successes==1,"new retry completes exactly once");
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"aurora-selftest.json"),System.Text.Json.JsonSerializer.Serialize(new{passed=checks.Count,checks,retainedFixture=dir}));
        return 0;
    }
}

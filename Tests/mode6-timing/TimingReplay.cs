using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Newtonsoft.Json.Linq;
using J2534Diag;

public static class TimingReplay
{
    public static int Checks;
    public static void Check(bool ok,string text) { Checks++;if(!ok)throw new Exception(text); }
    public static byte[] Hex(string s) { return Enumerable.Range(0,s.Length/2).Select(i=>Convert.ToByte(s.Substring(i*2,2),16)).ToArray(); }
    public sealed class Engine
    {
        public long Now;
        public readonly List<int> Windows=new List<int>();
        public readonly List<byte> Sent=new List<byte>();
        public readonly Mode6DiscoverySession Session;
        public readonly JObject Fixture;
        public readonly string Scenario;
        public CancellationTokenSource Cancellation;
        Mode6Request current;
        byte[] pending;
        long due;
        bool delivered;
        public Engine(Mode6DiscoverySession session,JObject fixture,string scenario)
        {Session=session;Fixture=fixture;Scenario=scenario;}
        public void Send(Mode6Request q)
        {
            current=q;Sent.Add(q.MonitorId);delivered=false;
            pending=Hex((string)Fixture[q.IsAvailability?"Availability":"Results"][q.MonitorId.ToString()]);
            long started=Now;
            if(q.MonitorId==0xA7)
            {
                Now+=(int)Fixture["A7SendCostMs"];
                int delay=Scenario=="boundary"?606:Scenario=="expired"?607:(int)Fixture["A7CompletionMs"];
                due=started+delay;
            }
            else due=Now+20;
        }
        public bool Wait(int milliseconds,CancellationToken token)
        {
            if(current!=null && milliseconds!=50)Windows.Add(milliseconds);
            if(current!=null && current.MonitorId==0xA7 && Scenario=="cancel" && milliseconds!=50)
            {Cancellation.Cancel();return true;}
            long end=Now+milliseconds;
            if(!delivered && pending!=null && due<=end)
            {
                Now=Math.Max(Now,due);delivered=true;
                if(current.MonitorId==0xA7 && Scenario=="guards")
                {
                    Check(!Session.Accept(0x7E9,pending),"Expanded window refuses other responder");
                    Check(!Session.Accept(0x7E8,Hex((string)Fixture["Results"]["166"])),"Expanded window refuses prior monitor payload");
                }
                Session.Accept(0x7E8,pending);
            }
            Now=end;return token.IsCancellationRequested;
        }
    }
    public static Mode6ReportDocument Run(JObject fixture,string scenario,bool corrected,string directory)
    {
        Engine engine=null;
        var session=new Mode6DiscoverySession(false,()=>engine==null?0:engine.Now);
        session.ConfigureReportContext("offline replay of retained original payloads; synthetic scheduling; zero providers","");
        engine=new Engine(session,fixture,scenario);
        using(var cancellation=new CancellationTokenSource())
        {
            engine.Cancellation=cancellation;
            session.Run(engine.Send,engine.Wait,()=>new byte[]{0xA2,0xA3,0xA4,0xA5,0xA6,0xA7},cancellation.Token);
        }
        var report=session.CaptureReport();
        Check(engine.Sent.SequenceEqual(new byte[]{0,0x20,0x40,0x60,0x80,0xA0,0xA2,0xA3,0xA4,0xA5,0xA6,0xA7}),"Only original justified request chain");
        Check(engine.Windows.Take(6).All(v=>v==300),"Availability response window unchanged at300ms");
        Check(engine.Windows.Skip(6).All(v=>v==(corrected?500:300)),"Bounded result response window matches release policy");
        Check(engine.Now<30000 && session.Requests==12,"Replay remains within request/session bounds");
        int results=report.Rows.Count(r=>r.Event=="Result");
        bool accepts=corrected && scenario!="expired" && scenario!="cancel";
        Check(results==(accepts?12:10),"Correct number of accepted original result records: "+scenario);
        if(accepts)
        {
            Check(report.Rows.Single(r=>r.Event=="Result" && r.MonitorId==0xA7 && r.TestId==0x0C).RawValue==1,"Original cylinder6 current-cycle1 retained");
            Check(report.Rows.Single(r=>r.Event=="Result" && r.MonitorId==0xA7 && r.TestId==0x0B).RawValue==0,"Original cylinder6 history0 retained");
            Check(!report.Rows.Any(r=>r.Event=="NoResponse"),"Received final reply has no false timeout");
        }
        else if(scenario!="cancel")
        {
            Check(report.Rows.Count(r=>r.Event=="NoResponse" && r.MonitorId==0xA7)==1,"Expired A7 explicitly unanswered");
            Check(report.Rows.Any(r=>r.Event=="IgnoredResponse" && r.PayloadHex==(string)fixture["Results"]["167"]),"Original expired payload preserved without acceptance");
        }
        else Check(report.SessionStatus.Contains("Cancelled"),"Cancellation remains effective during extended window");
        Check(!session.Accept(0x7E8,Hex((string)fixture["Results"]["167"])),"Stopped session refuses late reply");
        // Snapshot before the deliberately rejected post-session probe.
        Mode6ReportFile.Write(Path.Combine(directory,scenario+".mode6.json"),report);
        var reread=Mode6ReportFile.Read(Path.Combine(directory,scenario+".mode6.json"));
        Check(reread.Document.Rows.Count(r=>r.Event=="Result")==results,"Independent file parser round-trip preserves result acceptance");
        return report;
    }
}

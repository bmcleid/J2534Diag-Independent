using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using J2534Diag;
using Newtonsoft.Json.Linq;

public static class Mode6ReportTests
{
    public static int Checks;
    public static void Check(bool value,string text){Checks++;if(!value)throw new Exception(text);}
    public static byte[] Bitmap(byte mid,uint bits)=>new byte[]{0x46,mid,(byte)(bits>>24),(byte)(bits>>16),(byte)(bits>>8),(byte)bits};
    public static byte[] Result(byte mid,byte tid=0x0C,byte units=0x24,ushort value=0)=>new byte[]{0x46,mid,tid,units,(byte)(value>>8),(byte)value,0,0,255,255};
    public static Mode6DiscoverySession Fixture()
    {
        var session=new Mode6DiscoverySession();session.ConfigureReportContext("offline synthetic fixture; no provider","SYNTHETIC");
        session.Run(q=>
        {
            if(!q.ResponseSource.HasValue){session.Accept(0x7E8,Bitmap(0,1));session.Accept(0x7E9,Bitmap(0,0));}
            else if(q.IsAvailability)session.Accept(0x7E8,Bitmap(q.MonitorId,q.MonitorId==0xA0?0x70000000u:1u));
            else if(q.MonitorId==0xA2)
            {
                session.Accept(0x7E9,Result(0xA2,value:99));
                session.Accept(0x7E8,Result(0xA2).Concat(Result(0xA2,0x0B,0x25,57).Skip(1)).ToArray());
            }
            else if(q.MonitorId==0xA3)session.Accept(0x7E8,new byte[]{0x7F,6,0x12});
        },(ms,t)=>false,()=>new byte[]{0xA2,0xA3,0xA4},CancellationToken.None);
        return session;
    }
    static void Reject(string json,string message){bool rejected=false;try{Mode6ReportFile.Parse(json);}catch(InvalidDataException){rejected=true;}Check(rejected,message);}
    public static Mode6ReportDocument Run(string directory)
    {
        Directory.CreateDirectory(directory);var session=Fixture();var snapshot=session.CaptureReport();string json=Mode6ReportFile.Serialize(snapshot);
        var round=Mode6ReportFile.Parse(json);
        Check(round.Format=="J2534Diag.Mode06" && round.SchemaVersion==1,"Versioned report identity");
        Check(round.SessionId==snapshot.SessionId && round.Revision==snapshot.Revision,"Session/revision round trip");
        Check(round.ExporterExeSha256.Length==64 && round.ConnectionContext.Contains("synthetic") && round.Vin=="SYNTHETIC","Provenance retained without authentication claim");
        Check(round.Rows.Count(r=>r.Event=="Request")==9,"All scheduled requests retained");
        Check(round.Rows.Any(r=>r.Event=="Availability" && r.Source==0x7E8 && r.MonitorId==0xA0 && r.Bitmap==0x70000000),"Original source bitmap retained");
        Check(round.Rows.Any(r=>r.Event=="Result" && r.RawValue==0 && r.RawMaximum==65535 && r.ScalingId==0x24),"Real zero/raw limits retained");
        Check(round.Rows.Any(r=>r.Event=="Result" && r.RawValue==57 && r.ScalingId==0x25),"Unknown scaling raw evidence retained");
        Check(round.Rows.Any(r=>r.Event=="IgnoredResponse" && r.Source==0x7E9 && r.PayloadHex.Contains("0063")),"Rejected other-source raw reply retained separately");
        Check(round.Rows.Any(r=>r.Event=="NegativeResponse" && r.PayloadHex=="7F0612"),"Negative reply raw bytes retained");
        Check(round.Rows.Any(r=>r.Event=="NoResponse" && r.MonitorId==0xA4),"Timeout outcome retained");
        Check(round.Rows.Any(r=>r.Event=="Support" && r.Source==0x7E9 && r.MonitorId==0xA2 && r.Detail=="NotAdvertised"),"No cross-responder support inheritance");
        Check(round.Rows.Any(r=>r.Event=="Support" && r.Source==0x7E8 && r.MonitorId==0xA4 && r.Detail=="Advertised"),"Advertised timeout not converted into unsupported");
        Check(round.Rows.Where(r=>r.Event=="Result").All(r=>r.Source==0x7E8),"Rejected measurement never promoted to result");
        string path=Path.Combine(directory,"Example-Synthetic-Mode06.mode6.json");Mode6ReportFile.Write(path,snapshot);var file=Mode6ReportFile.Read(path);
        Check(file.SourceSha256.Length==64 && file.SourcePath==Path.GetFullPath(path),"Saved byte provenance");
        Check(file.Document.Rows.Select(r=>r.SearchText).SequenceEqual(round.Rows.Select(r=>r.SearchText)),"Exact evidence fields survive disk round trip");
        Mode6ReportFile.Write(path,snapshot);Check(Mode6ReportFile.Read(path).SourceSha256==file.SourceSha256,"Atomic overwrite preserves intended exact bytes");
        Check(Directory.GetFiles(directory,".mode6-*.tmp").Length==0,"No orphan temporary file after success");
        bool failed=false;try{Mode6ReportFile.Write(Path.Combine(directory,"missing","report.json"),snapshot);}catch(IOException){failed=true;}
        Check(failed && session.CaptureReport().Rows.Count==snapshot.Rows.Count,"Write failure retains in-memory evidence");
        int before=snapshot.Rows.Count;session.Accept(0x7E8,new byte[]{0x46});Check(snapshot.Rows.Count==before && session.EvidenceRevision>snapshot.Revision,"Captured report detached from later updates");
        snapshot.Rows[0].Detail="locally modified copy";Check(session.CaptureReport().Rows[0].Detail!="locally modified copy","Snapshot rows do not expose mutable session state");
        var malformed=new Mode6DiscoverySession();malformed.Run(q=>malformed.Accept(0x7E8,new byte[]{0x46,0,1}),(ms,t)=>false,()=>new byte[]{0xA2},CancellationToken.None);
        var bad=malformed.CaptureReport();Check(bad.Rows.Any(r=>r.Event=="IgnoredResponse") && bad.Rows.Any(r=>r.Event=="NoResponse") && !bad.Rows.Any(r=>r.Event=="Availability"),"Malformed/no-discovery evidence remains explicit");
        var interrupted=new Mode6DiscoverySession();using(var cts=new CancellationTokenSource())
        {interrupted.Run(q=>{interrupted.Accept(0x7E8,Bitmap(0,1));cts.Cancel();},(ms,t)=>t.IsCancellationRequested,()=>new byte[]{0xA2},cts.Token);}
        Check(interrupted.CaptureReport().SessionStatus.Contains("Cancelled"),"Cancelled partial snapshot retained");
        var throwing=new Mode6DiscoverySession();try{throwing.Run(q=>{throw new IOException("synthetic send failure");},(ms,t)=>false,()=>new byte[]{0xA2},CancellationToken.None);}catch(IOException){}
        Check(throwing.CaptureReport().Rows.Any(r=>r.Event=="SendFailure" && r.Detail.Contains("synthetic")),"Send failure retained");
        var pending=new Mode6DiscoverySession();pending.Run(q=>pending.Accept(0x7E8,new byte[]{0x7F,6,0x78}),(ms,t)=>false,()=>new byte[]{0xA2},CancellationToken.None);
        Check(pending.CaptureReport().Rows.Any(r=>r.Event=="Support" && r.Detail=="Inconclusive"),"Pending timeout persists inconclusive support");
        var busy=new Mode6DiscoverySession();Exception workerError=null;var ready=new ManualResetEvent(false);var release=new ManualResetEvent(false);
        var thread=new Thread(()=>{try{busy.Run(q=>{busy.Accept(0x7E8,Bitmap(0,0));ready.Set();release.WaitOne();},(ms,t)=>false,()=>new byte[]{0xA2},CancellationToken.None);}catch(Exception e){workerError=e;}});thread.Start();
        Check(ready.WaitOne(2000),"Concurrent fixture ready");var during=busy.CaptureReport();release.Set();Check(thread.Join(2000) && workerError==null,"Concurrent writer completed");
        Check(during.Rows.Count(r=>r.Event=="Availability")==1 && during.Rows.Any(r=>r.Event=="Support" && r.Detail=="NotAdvertised"),"Snapshot captures matching bitmap/support under same lock");ready.Dispose();release.Dispose();
        var flooded=new Mode6DiscoverySession();flooded.Run(q=>{for(int i=0;i<4000;i++)flooded.Accept(0x7E8,new byte[]{0x46});},(ms,t)=>false,()=>new byte[]{0xA2},CancellationToken.None);
        var bounded=flooded.CaptureReport();Check(bounded.DiscardedEvents>0 && bounded.Rows.Count<=Mode6ReportFile.MaximumRows,"Bounded evidence reports discarded events");Mode6ReportFile.Serialize(bounded);
        var obj=JObject.Parse(json);obj["SchemaVersion"]=2;Reject(obj.ToString(),"Unknown schema rejected");obj=JObject.Parse(json);obj.Remove("Format");Reject(obj.ToString(),"Missing format rejected");
        obj=JObject.Parse(json);obj["Unexpected"]="field";Reject(obj.ToString(),"Unknown root field rejected");
        Reject(json.Replace("\"SchemaVersion\": 1","\"SchemaVersion\": 1, \"SchemaVersion\": 1"),"Duplicate metadata rejected");
        Reject(json+"{}","Trailing JSON rejected");Reject("Utc,SessionId,Event\nscalar,csv,report","Scalar CSV not misread as Mode06");
        obj=JObject.Parse(json);obj["Rows"][0]["Sequence"]=2;Reject(obj.ToString(),"Reordered record sequence rejected");
        obj=JObject.Parse(json);obj["Rows"][0]["PayloadHex"]="GG";Reject(obj.ToString(),"Invalid raw hex rejected");
        obj=JObject.Parse(json);obj["Rows"][0]["Source"]=0x7DF;Reject(obj.ToString(),"Invalid response source rejected");
        obj=JObject.Parse(json);obj["$type"]="System.IO.FileInfo, mscorlib";Reject(obj.ToString(),"Type metadata never instantiates types");
        obj=JObject.Parse(json);var resultRow=obj["Rows"].First(r=>(string)r["Event"]=="Result");resultRow["RawValue"]=0.4;Reject(obj.ToString(),"Fractional raw value cannot become measured zero");
        obj=JObject.Parse(json);resultRow=obj["Rows"].First(r=>(string)r["Event"]=="Result");resultRow["RawValue"]=123;Reject(obj.ToString(),"Parsed result must match saved raw bytes");
        obj=JObject.Parse(json);var bitmapRow=obj["Rows"].First(r=>(string)r["Event"]=="Availability");bitmapRow["Bitmap"]=123;Reject(obj.ToString(),"Parsed support bitmap must match saved raw bytes");
        Reject(new string(' ',Mode6ReportFile.MaximumBytes+1),"Oversized input rejected");
        string invalid=Path.Combine(directory,"invalid-utf8.json");File.WriteAllBytes(invalid,new byte[]{255,254,255});bool utf=false;try{Mode6ReportFile.Read(invalid);}catch(System.Text.DecoderFallbackException){utf=true;}Check(utf,"Invalid UTF8 rejected");
        // Leave a valid sample for real GUI acceptance and user delivery; all values are explicitly synthetic.
        Console.WriteLine("PASS Mode06 report model checks="+Checks);return round;
    }
}

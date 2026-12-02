using System;
using System.IO;
using System.Linq;
using J2534Diag;

public static class RawEvidenceModels
{
    static int checks;
    static void Check(bool ok, string message) { checks++; if (!ok) throw new Exception(message); }
    public static void Run(string directory)
    {
        Directory.CreateDirectory(directory);
        var report = new FuelTrimSessionReport(1000);
        DateTime utc = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        report.Begin("offline synthetic raw evidence", "", utc);
        var definitions = ObdPidMap.GetObdPids(false);
        long ticks = 1;
        foreach (uint id in new uint[] { 0x7E8, 0x7E9, 0x18DAF110 })
        foreach (byte pid in new byte[] { 0x0C, 6, 7, 8, 9, 0x11 })
        foreach (int raw in pid == 0x0C ? new int[] { 0, 2846, 65535 } : new int[] { 0, 128, 255 })
        {
            var frame = new byte[12];
            frame[0]=(byte)(id>>24);frame[1]=(byte)(id>>16);frame[2]=(byte)(id>>8);frame[3]=(byte)id;
            frame[4]=(byte)(pid==0x0C?4:3);frame[5]=0x41;frame[6]=pid;
            frame[7]=(byte)(pid==0x0C?raw>>8:raw);if(pid==0x0C)frame[8]=(byte)raw;
            frame[11]=0xAA; // Padding is retained verbatim, not normalized.
            uint status=id>0x7FF?0x100u:0u;
            string original=BitConverter.ToString(frame).Replace("-", "");
            FuelTrimInput input;
            Check(FuelTrimScalarFrame.TryRead(frame,status,out input),"Valid fixture framing");
            Array.Clear(frame,0,frame.Length);
            Check(input.RawFrameHex==original && input.RxStatus==status,"Immutable original bytes/status survive receiver buffer reuse");
            double value=definitions.Single(p=>p.Pid==pid).Formula(input.Data);
            Check(report.Observe(input.SourceKey,pid,value,ticks,utc,ticks,input),"Raw-linked observation accepted");
            Check(!report.Observe("different source",pid,value,ticks,utc,ticks,input),"Cross-source evidence refused");
            Check(!report.Observe(input.SourceKey,(byte)(pid==6?7:6),value,ticks,utc,ticks,input),"Cross-PID evidence refused");
            ticks++;
        }
        report.Stop(ticks,utc,"synthetic end");
        report.Event("Disconnect","Pending",utc); report.Event("Disconnect","Succeeded",utc);
        report.Export(Path.Combine(directory,"raw-model.csv"),"offline fixture",new string('a',64),"Succeeded");
        Check(report.AcceptedObservations==54,"Exactly 54 linked boundary observations");
        var legacy=new FuelTrimSessionReport(1000);legacy.Begin("legacy fixture","",utc);
        Check(legacy.Observe("0x7E8 / Mode01",6,0,1,utc,1),"Legacy Observe remains source-compatible");
        legacy.Export(Path.Combine(directory,"legacy.csv"),"fixture",new string('a',64),"Not attempted");
        Check(File.ReadAllText(Path.Combine(directory,"legacy.csv")).Contains("RawEvidence=Unavailable"),"Missing evidence explicitly labelled, never fabricated");
        Console.WriteLine("PASS raw evidence model checks="+checks+"; physical=False; providerHandles=0");
    }
}

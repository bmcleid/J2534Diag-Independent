using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using J2534Diag;

static class ModuleCoreTests
{
    static int checks;
    static void Check(bool condition,string name) {if(!condition)throw new Exception(name);checks++;Console.WriteLine("PASS "+name);}
    static byte[] Bytes(string text) {return Enumerable.Range(0,text.Length/2).Select(i=>Convert.ToByte(text.Substring(i*2,2),16)).ToArray();}
    static void Denied(Action action,string name) {try {action();}catch(InvalidOperationException) {Check(true,name);return;}throw new Exception("Not denied: "+name);}
    static readonly string[] Replies={"000005418147652919000000","0000054381B90200D3","000005498100000093FF0000","000005548100000093000000"};
    static readonly string[] Ends={"0000054181000000FF000000","0000054381000000F3","000005498100000093FF0000","000005548100000093000000"};
    sealed class Link:IGmModuleInjectedTransport
    {
        public int Sends,Reads;public bool FailSend,FailRead;public byte[] Sent;
        public IList<GmModuleFrame> Next=new List<GmModuleFrame>();public Action OnRead;
        public void Send(byte[] frame) {Sends++;Sent=(byte[])frame.Clone();if(FailSend)throw new IOException();}
        public IList<GmModuleFrame> Read(int max,int timeout) {Reads++;if(max!=16 || timeout<0 || timeout>100)throw new Exception("unbounded read");OnRead?.Invoke();if(FailRead)throw new IOException();var n=Next;Next=new List<GmModuleFrame>();return n;}
    }
    static GmModuleFrame Frame(string h,uint status=0) {return new GmModuleFrame {Data=Bytes(h),RxStatus=status};}
    static string Hash(byte[] bytes) {return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();}
    static string Document(string module,string[] frames,string origin="SavedEvidence") {
        return GmModuleEvidenceFile.Header+"\nOrigin="+origin+"\nVIN=3GYFNEE31CS519173\nSource=CarScanner-20261026-module-route-excerpt.txt\nSourceSHA256=0b12c6864ed7fe752bb1c949c362175c72ce52ab791a57474c6b9535c5fe2e86\nModule="+module+"\n"+string.Join("\n",frames.Select(f=>"RX="+f+";00000000"))+"\n";
    }
    static void RejectFile(string dir,string text,string name) {
        string path=Path.Combine(dir,"invalid.module.txt");File.WriteAllText(path,text,new UTF8Encoding(false));
        try {GmModuleEvidenceFile.Read(path);}catch(InvalidDataException) {Check(true,name);return;}
        throw new Exception("File accepted: "+name);
    }
    public static int Main(string[] args) {
        try {
            string root=Path.GetFullPath(args[0]);string output=Path.GetFullPath(args[1]);Directory.CreateDirectory(output);
            byte[] excerpt=File.ReadAllBytes(Path.Combine(root,"Tests/modules/CarScanner-20261026-module-route-excerpt.txt"));
            Check(Hash(excerpt)=="0b12c6864ed7fe752bb1c949c362175c72ce52ab791a57474c6b9535c5fe2e86","original normalized source excerpt SHA256");
            string source=Encoding.UTF8.GetString(excerpt);
            Check(!GmModuleReadSession.PhysicalQualified,"physical module activation withheld");
            for(int i=0;i<4;i++) {
                var r=GmModuleRoute.Reviewed[i];
                Check(source.Contains(Replies[i].Substring(5)) && source.Contains(Ends[i].Substring(5)),r.Name+" original response fixtures present");
                r.RequireRequest(r.RequestFrame());
                var modified=r.RequestFrame();modified[7]=0x5A;Denied(()=>r.RequireRequest(modified),r.Name+" other mask denied");
                modified=r.RequestFrame();modified[3]++;Denied(()=>r.RequireRequest(modified),r.Name+" other target denied");
                Denied(()=>DiagnosticTransmitPolicy.RequireReviewedLegacyFrame(r.RequestFrame()),r.Name+" cannot bypass generic gate");
                var reply=new GmModuleReply(r);reply.Accept(Bytes(Replies[i]),0);if(i<2)reply.Accept(Bytes(Ends[i]),0);
                var result=reply.Snapshot();Check(result.Complete && result.TerminalObserved,r.Name+" exact terminal handling");
                if(i<2)Check(result.Codes.Single().Code==(i==0?"C0765-29":"B3902-00") && result.Codes[0].RawStatus==(i==0?0x19:0xD3),r.Name+" exact DTC suffix and raw status");
                string path=Path.Combine(output,r.Name.Replace(" ","-")+".module.txt");
                File.WriteAllText(path,Document(r.Name,i<2?new[]{Replies[i],Ends[i]}:new[]{Replies[i]}),new UTF8Encoding(false));
                var file=GmModuleEvidenceFile.Read(path);
                Check(file.Result.Complete && file.FileSha256==Hash(File.ReadAllBytes(path)),r.Name+" offline report raw replay and byte hash");
                Check(file.ReviewText().Contains("claim") && file.ReviewText().Contains("Empty does not mean fault-free") && file.ReviewText().Contains(Replies[i]),r.Name+" report provenance and limitations");
            }
            var ebcm=GmModuleRoute.Named("EBCM");
            Action<string,uint,string> bad=(raw,flags,outcome)=> {var r=new GmModuleReply(ebcm);r.Accept(Bytes(raw),flags);Check(!r.Snapshot().Complete && r.Snapshot().Outcome==outcome,outcome);};
            bad("0000054181B90200D3",0,"WrongResponder");bad("0000054381B90200",0,"MalformedOrUnknownService");
            bad(Replies[1],1,"InvalidReceiveMetadata");bad("0000054381000000FF",0,"UnknownTerminal");bad("000005437FA911",0,"NegativeResponse");
            var p=new GmModuleReply(ebcm);p.Accept(Bytes(Replies[1]),0);Check(p.Snapshot().Outcome=="MissingTerminal","nonterminal row is partial");
            p.Accept(Bytes(Replies[1]),0);p.Accept(Bytes(Ends[1]),0);Check(p.Snapshot().Outcome=="DuplicateRecord","duplicate cannot become complete");
            p=new GmModuleReply(ebcm);p.Accept(Bytes(Ends[1]),0);p.Accept(Bytes(Replies[1]),0);Check(p.Snapshot().Outcome=="DataAfterTerminal","data after terminal rejected");
            p=new GmModuleReply(GmModuleRoute.Named("AFL"));p.Accept(Bytes("000005498100000093FB0000"),0);Check(p.Snapshot().Complete,"exact observed AFL FB variant");
            p=new GmModuleReply(GmModuleRoute.Named("AFL"));p.Accept(Bytes("000005498100000093FA0000"),0);Check(!p.Snapshot().Complete,"unknown AFL variant stays partial");
            p=new GmModuleReply(ebcm);for(int i=0;i<130;i++)p.Accept(Bytes(Replies[1]),0);Check(p.Snapshot().Outcome=="CapacityExceeded" && p.Snapshot().RawFrames.Count==128,"bounded raw retention");
            Denied(()=>GmModuleRoute.Named("AWD"),"AWD profile absent");
            var link=new Link();var done=GmModuleReadSession.RunInjected(ebcm,link,()=>false,CancellationToken.None);
            Check(link.Sends==0 && done.Outcome=="PermissionDenied","denial before send");
            var cancelled=new CancellationToken(true);done=GmModuleReadSession.RunInjected(ebcm,link,()=>true,cancelled);
            Check(link.Sends==0 && done.Outcome=="Cancelled","pre-cancel sends zero");
            link=new Link {Next=new List<GmModuleFrame>{Frame(Replies[1]),Frame(Ends[1])}};
            done=GmModuleReadSession.RunInjected(ebcm,link,()=>true,CancellationToken.None);
            Check(link.Sends==1 && link.Reads==1 && done.Complete && link.Sent.SequenceEqual(ebcm.RequestFrame()),"one exact send and bounded successful read");
            bool permit=true;link=new Link {Next=new List<GmModuleFrame>{Frame(Ends[1])},OnRead=()=>permit=false};
            done=GmModuleReadSession.RunInjected(ebcm,link,()=>permit,CancellationToken.None);
            Check(done.Outcome=="PermissionRevoked" && !done.Complete,"revocation discards terminal batch");
            var cts=new CancellationTokenSource();link=new Link {Next=new List<GmModuleFrame>{Frame(Ends[1])},OnRead=()=>cts.Cancel()};
            done=GmModuleReadSession.RunInjected(ebcm,link,()=>true,cts.Token);Check(done.Outcome=="Cancelled" && !done.Complete,"mid-read cancel refuses terminal batch");
            link=new Link {FailSend=true};done=GmModuleReadSession.RunInjected(ebcm,link,()=>true,CancellationToken.None);Check(done.Outcome=="TransportError" && link.Reads==0,"send error no read/retry");
            link=new Link {FailRead=true};done=GmModuleReadSession.RunInjected(ebcm,link,()=>true,CancellationToken.None);Check(done.Outcome=="TransportError" && link.Reads==1,"read error no retry");
            link=new Link {Next=Enumerable.Repeat(Frame(Ends[1]),17).ToList()};done=GmModuleReadSession.RunInjected(ebcm,link,()=>true,CancellationToken.None);Check(done.Outcome=="InvalidReadCount" && !done.Complete,"provider count bound");
            link=new Link();done=GmModuleReadSession.RunInjected(ebcm,link,()=>true,CancellationToken.None);Check(done.Outcome=="Timeout" && link.Reads==64 && link.Sends==1,"empty input bounded without resend");
            foreach(byte service in new byte[]{4,0x14,0x11,0x27,0x2E,0x31,0x34,0x36}) {
                var f=Bytes("000007E002010C0000000000");f[5]=service;Denied(()=>DiagnosticTransmitPolicy.RequireReviewedLegacyFrame(f),"forbidden service "+service.ToString("X2"));
            }
            foreach(byte pid in new byte[]{6,7,8,9,0x0C,0x11}) {var f=Bytes("000007DF0201000000000000");f[6]=pid;DiagnosticTransmitPolicy.RequireReviewedLegacyFrame(f);Check(true,"existing scalar request "+pid.ToString("X2"));}
            foreach(string h in new[]{"000007E00209020000000000","000007DF0322F19000000000","18DB33F10322F19000000000","000007DF0206000000000000","000007E00206A70000000000","000007E03000000000000000"}) {DiagnosticTransmitPolicy.RequireReviewedLegacyFrame(Bytes(h));Check(true,"reviewed legacy frame "+h);}
            Denied(()=>DiagnosticTransmitPolicy.RequireReviewedLegacyFrame(Bytes("000007DF02010C0100000000")),"unexpected padding denied");
            Denied(()=>DiagnosticTransmitPolicy.RequireReviewedLegacyFrame(new byte[11]),"short TX frame denied");
            Denied(()=>DiagnosticTransmitPolicy.RequireActiveDiagnostics(true),"capture-only blocks all transmission");
            string doc=Document("EBCM",new[]{Replies[1],Ends[1]});
            RejectFile(output,doc.Replace("Module=EBCM","Module=AWD"),"unknown file module rejected");
            RejectFile(output,doc.Replace("VIN=3GYFNEE31CS519173","VIN=3GYFNEE31CS519174"),"wrong recorded VIN rejected");
            RejectFile(output,doc.Replace("Origin=SavedEvidence","Origin=PhysicalVerified"),"forged physical origin rejected");
            RejectFile(output,doc.Replace("RX=0000054381B90200D3;00000000","RX=bogus;00000000"),"malformed raw file rejected");
            RejectFile(output,doc+"Decoded=B3902-repaired\n","unrecognized decoded claim rejected");
            RejectFile(output,new string('X',65537),"oversized file rejected");
            string manager=File.ReadAllText(Path.Combine(root,"Services/J2534Manager.cs"));
            string gate=manager.Substring(manager.IndexOf("public void SendDiagnosticMessage"),manager.IndexOf("public void SendFlowControl")-manager.IndexOf("public void SendDiagnosticMessage"));
            Check(gate.IndexOf("RequireReviewedLegacyFrame(frame)")<gate.IndexOf("Channel.SendMessage(frame)") && gate.Contains("message.ToArray()"),"same materialized bytes gated before sole native send");
            int sends=Directory.GetFiles(Path.Combine(root,"Services"),"*.cs").Concat(Directory.GetFiles(Path.Combine(root,"Forms"),"*.cs")).SelectMany(File.ReadAllLines).Count(l=>!l.TrimStart().StartsWith("//") && l.Contains("Channel.SendMessage("));
            Check(sends==1,"one application J2534 write call");
            Console.WriteLine("PASS TOTAL "+checks+" new checks; no provider/device/vehicle operations");return 0;
        } catch(Exception e) {Console.Error.WriteLine(e);return 1;}
    }
}

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace J2534Diag
{
    public sealed class GmModuleRoute
    {
        public string Name { get; private set; }
        public uint RequestId { get; private set; }
        public uint ResponseId { get; private set; }
        public int PayloadLength { get; private set; }
        internal string[] Ends { get; private set; }
        private GmModuleRoute(string name, uint request, uint response, int length, params string[] ends)
        { Name=name; RequestId=request; ResponseId=response; PayloadLength=length; Ends=ends; }
        public static readonly ReadOnlyCollection<GmModuleRoute> Reviewed = Array.AsReadOnly(new[] {
            new GmModuleRoute("BCM",0x241,0x541,8,"81000000FF000000"),
            new GmModuleRoute("EBCM",0x243,0x543,5,"81000000F3"),
            new GmModuleRoute("AFL",0x249,0x549,8,"8100000093FF0000","8100000093FB0000"),
            new GmModuleRoute("Parking brake",0x254,0x554,8,"8100000093000000") });
        public static GmModuleRoute Named(string name)
        {
            var route=Reviewed.SingleOrDefault(r=>r.Name==name);
            if(route==null) throw new InvalidOperationException("Module has no reviewed read profile.");
            return route;
        }
        public byte[] RequestFrame()
        {
            return new byte[] {0,0,(byte)(RequestId>>8),(byte)RequestId,3,0xA9,0x81,0x12,0,0,0,0};
        }
        public void RequireRequest(byte[] frame)
        {
            if(frame==null || !frame.SequenceEqual(RequestFrame()))
                throw new InvalidOperationException("Only this module's exact observed A9 mask12 request is permitted.");
        }
    }

    public sealed class GmModuleCode
    {
        public string Code { get; internal set; }
        public byte RawStatus { get; internal set; }
        public string FrameHex { get; internal set; }
    }
    public sealed class GmModuleResult
    {
        public string Module { get; internal set; }
        public string Outcome { get; internal set; }
        public bool TerminalObserved { get; internal set; }
        public bool Complete { get { return Outcome=="SourceFormatComplete"; } }
        public ReadOnlyCollection<GmModuleCode> Codes { get; internal set; }
        public ReadOnlyCollection<string> RawFrames { get; internal set; }
        public string Meaning { get { return "Historical mask12 read; raw status meanings unverified. Empty does not mean fault-free."; } }
    }

    // These are GM A9 CAN records, NOT ordinary ISO-TP SF/FF packets.
    // Exact observed variants only; never infer a different module's terminator.
    public sealed class GmModuleReply
    {
        private readonly GmModuleRoute _route;
        private readonly List<GmModuleCode> _codes=new List<GmModuleCode>();
        private readonly List<string> _raw=new List<string>();
        private readonly HashSet<string> _seen=new HashSet<string>();
        private string _error;
        private bool _end;
        public GmModuleReply(GmModuleRoute route) { _route=route ?? throw new ArgumentNullException("route"); }
        public bool Finished { get { return _end || _error!=null; } }
        public void Accept(byte[] frame, uint rxStatus)
        {
            if(_raw.Count>=128) { _error="CapacityExceeded"; return; }
            if(frame==null || frame.Length<5 || frame.Length>12) { _error="Malformed"; return; }
            byte[] bytes=(byte[])frame.Clone();
            string hex=BitConverter.ToString(bytes).Replace("-",""); _raw.Add(hex);
            uint id=((uint)bytes[0]<<24)|((uint)bytes[1]<<16)|((uint)bytes[2]<<8)|bytes[3];
            if(rxStatus!=0) { _error="InvalidReceiveMetadata"; return; }
            if(id!=_route.ResponseId) { _error="WrongResponder"; return; }
            if(_error!=null) return;
            if(_end) { _error="DataAfterTerminal"; return; }
            if(!_seen.Add(hex)) { _error="DuplicateRecord"; return; }
            byte[] p=bytes.Skip(4).ToArray();
            if(p.Length>=3 && (p[0]==0x7F && p[1]==0xA9 ||
                p.Length>=4 && p[0]==3 && p[1]==0x7F && p[2]==0xA9))
            { _error="NegativeResponse"; return; }
            if(p.Length!=_route.PayloadLength || p[0]!=0x81) { _error="MalformedOrUnknownService"; return; }
            string payload=BitConverter.ToString(p).Replace("-","");
            if(_route.Ends.Contains(payload)) { _end=true; return; }
            if(p[1]==0 && p[2]==0 && p[3]==0) { _error="UnknownTerminal"; return; }
            // Eight-byte observed records carry three trailing zero bytes.
            if(p.Length==8 && p.Skip(5).Any(b=>b!=0)) { _error="UnknownRecordVariant"; return; }
            string code=string.Format(System.Globalization.CultureInfo.InvariantCulture,"{0}{1}{2:X1}{3:X2}-{4:X2}",
                "PCBU"[p[1]>>6],(p[1]>>4)&3,p[1]&15,p[2],p[3]);
            _codes.Add(new GmModuleCode {Code=code,RawStatus=p[4],FrameHex=hex});
        }
        public GmModuleResult Snapshot(string forcedOutcome=null)
        {
            return new GmModuleResult {Module=_route.Name,Outcome=_error ?? forcedOutcome ?? (_end?"SourceFormatComplete":"MissingTerminal"),
                TerminalObserved=_end,Codes=_codes.Select(c=>new GmModuleCode {Code=c.Code,RawStatus=c.RawStatus,FrameHex=c.FrameHex}).ToList().AsReadOnly(),
                RawFrames=_raw.ToList().AsReadOnly()};
        }
    }

    public sealed class GmModuleFrame
    {
        public byte[] Data { get; set; }
        public uint RxStatus { get; set; }
    }
    // No production implementation binds this seam to J2534 yet. RunInjected is
    // for offline transport qualification only, never physical authorization.
    public interface IGmModuleInjectedTransport
    {
        void Send(byte[] frame);
        IList<GmModuleFrame> Read(int maximumFrames,int timeoutMilliseconds);
    }
    public static class GmModuleReadSession
    {
        public const bool PhysicalQualified=false;
        public static GmModuleResult RunInjected(GmModuleRoute route,IGmModuleInjectedTransport link,
            Func<bool> permission,CancellationToken cancellation)
        {
            if(route==null || link==null || permission==null) throw new ArgumentNullException();
            var reply=new GmModuleReply(route);
            try {
                cancellation.ThrowIfCancellationRequested();
                byte[] frame=route.RequestFrame();
                route.RequireRequest(frame); // Last policy boundary before this only send.
                if(!permission()) return reply.Snapshot("PermissionDenied");
                cancellation.ThrowIfCancellationRequested();
                var elapsed=Stopwatch.StartNew();
                link.Send(frame);
                for(int batch=0;batch<64 && elapsed.ElapsedMilliseconds<2000;batch++) {
                    cancellation.ThrowIfCancellationRequested();
                    if(!permission()) return reply.Snapshot("PermissionRevoked");
                    var frames=link.Read(16,(int)Math.Max(0,Math.Min(100,2000-elapsed.ElapsedMilliseconds)));
                    if(frames==null || frames.Count>16) return reply.Snapshot("InvalidReadCount");
                    cancellation.ThrowIfCancellationRequested();
                    if(!permission()) return reply.Snapshot("PermissionRevoked");
                    foreach(var received in frames) {
                        if(received==null) return reply.Snapshot("InvalidReadSlot");
                        reply.Accept(received.Data,received.RxStatus);
                    }
                    if(reply.Finished) return reply.Snapshot();
                }
                return reply.Snapshot("Timeout");
            } catch(OperationCanceledException) { return reply.Snapshot("Cancelled"); }
            catch(Exception) { return reply.Snapshot("TransportError"); }
        }
    }
}

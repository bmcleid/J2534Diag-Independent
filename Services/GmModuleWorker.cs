using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace J2534Diag
{
    internal static class GmModuleQualification
    {
#if GM_EBCM_QUALIFICATION && GM_BCM_QUALIFICATION
#error Qualification builds must select exactly one module.
#endif
        internal static string Module {get {
#if GM_BCM_QUALIFICATION
            return "BCM";
#else
            return "EBCM";
#endif
        }}
        internal static bool Enabled {get {
#if GM_EBCM_QUALIFICATION || GM_BCM_QUALIFICATION
            return true;
#else
            return false;
#endif
        }}
        internal static bool Allows(string module) {return Enabled && module==Module;}
        internal static string AttemptPath(string root) {return Path.Combine(root,Module+"-qualification-"+BuildIdentity.SourceCommit+".attempt-used");}
        internal static void ConsumeAttempt(string root)
        {
            if(!Enabled)throw new InvalidOperationException("No qualification build scope.");
            using(var f=new FileStream(AttemptPath(root),FileMode.CreateNew,FileAccess.Write,FileShare.Read))
            using(var w=new StreamWriter(f,new UTF8Encoding(false)))w.Write(DateTime.UtcNow.ToString("O"));
        }
    }
    public sealed class GmWorkerRequest
    {
        public string Format {get;set;}="J2534Diag.ModuleWorker/1";
        public string Origin {get;set;}
        public string Module {get;set;}
        public string Nonce {get;set;}
        public string ConsentUtc {get;set;}
        public string Vin {get;set;}
        public bool ReadConsent {get;set;}
        public bool SingleAdapterObserved {get;set;}
        public bool OtherAppsClosed {get;set;}
        public bool EngineOffObserved {get;set;}
        public string ReviewedProviderPath {get;set;}="";
        public string ReviewedProviderSha256 {get;set;}="";
        public string FixturePath {get;set;}="";
        public string FixtureSha256 {get;set;}="";
    }
    public sealed class GmWorkerReply
    {
        public string Format {get;set;}="J2534Diag.ModuleWorkerResult/1";
        public string Origin {get;set;}
        public string Module {get;set;}
        public string Nonce {get;set;}
        public string SourceCommit {get;set;}
        public int ProcessId {get;set;}
        public string Outcome {get;set;}
        public string ReadOutcome {get;set;}
        public string Cleanup {get;set;}
        public bool Quarantined {get;set;}
        public string[] RawFrames {get;set;}
        public string[] Trace {get;set;}
    }
    public static class GmModuleWorker
    {
        public const string FixtureSha256="eb21a5d4f51ed9777e92d79b731815fab4b6908f63cd02df3f341b2d2fc27e9d";
        internal static JsonSerializerSettings Settings {get {return new JsonSerializerSettings {TypeNameHandling=TypeNameHandling.None,MissingMemberHandling=MissingMemberHandling.Error,DateParseHandling=DateParseHandling.None,MaxDepth=8,CheckAdditionalContent=true};}}
        internal static T Parse<T>(string json)
        {
            if(json==null || json.Length>262144)throw new InvalidDataException("Worker message exceeds bounds.");
            JObject obj;
            using(var text=new StringReader(json))using(var reader=new JsonTextReader(text) {DateParseHandling=DateParseHandling.None,MaxDepth=8})
                obj=JObject.Load(reader,new JsonLoadSettings {DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error});
            var names=typeof(T).GetProperties().Select(p=>p.Name).ToArray();
            if(obj.Properties().Any(p=>!names.Contains(p.Name)))throw new InvalidDataException("Unknown worker field.");
            foreach(var p in typeof(T).GetProperties()) {
                JToken token=obj[p.Name];if(token==null)throw new InvalidDataException("Missing worker field: "+p.Name);
                Type type=p.PropertyType;
                if(type==typeof(string) && token.Type!=JTokenType.String || type==typeof(bool) && token.Type!=JTokenType.Boolean ||
                    type==typeof(int) && token.Type!=JTokenType.Integer || type==typeof(string[]) && (token.Type!=JTokenType.Array || token.Any(x=>x.Type!=JTokenType.String)))
                    throw new InvalidDataException("Invalid worker field type: "+p.Name);
            }
            return JsonConvert.DeserializeObject<T>(json,Settings);
        }
        public static void ValidateRequest(GmWorkerRequest r)
        {
            DateTime consent;
            if(r==null || r.Format!="J2534Diag.ModuleWorker/1" || (r.Origin!="Fixture" && r.Origin!="Registered") ||
                r.Nonce==null || r.Nonce.Length!=32 || !r.Nonce.All(Uri.IsHexDigit) || r.Vin!="3GYFNEE31CS519173" ||
                !r.ReadConsent || !r.SingleAdapterObserved || !r.OtherAppsClosed || !r.EngineOffObserved ||
                !DateTime.TryParseExact(r.ConsentUtc,"O",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out consent) ||
                consent.Kind!=DateTimeKind.Utc || consent>DateTime.UtcNow || DateTime.UtcNow-consent>TimeSpan.FromSeconds(60))
                throw new InvalidDataException("No fresh scoped module-read consent.");
            GmModuleRoute.Named(r.Module);
            if(r.Origin=="Registered") {
                if(!PhysicalReleaseAllowed() && !GmModuleQualification.Allows(r.Module))throw new InvalidOperationException("Physical module worker is not released.");
                if(!Path.IsPathRooted(r.ReviewedProviderPath) || r.ReviewedProviderSha256!=GmModuleProvider.TopdonSha256)throw new InvalidDataException("Reviewed provider identity is missing.");
                if(r.FixturePath!="" || r.FixtureSha256!="")throw new InvalidDataException("Physical request cannot supply a DLL path.");
            } else if(r.ReviewedProviderPath!="" || r.ReviewedProviderSha256!="" || r.FixtureSha256!=FixtureSha256 || string.IsNullOrWhiteSpace(r.FixturePath) || !Path.IsPathRooted(r.FixturePath))
                throw new InvalidDataException("Only the previously qualified compiled fixture is permitted.");
        }
        private static bool PhysicalReleaseAllowed() {return GmModuleReadSession.PhysicalQualified;}
        internal static void ValidateReply(GmWorkerRequest request,GmWorkerReply reply,int pid)
        {
            string[] outcomes={"SourceFormatComplete","Cancelled","TransportError","Timeout","PermissionDenied","PermissionRevoked","InvalidReadCount","InvalidReadSlot",
                "AcquisitionRefusedOrFailed","WrongResponder","Malformed","MalformedOrUnknownService","InvalidReceiveMetadata","DuplicateRecord","NegativeResponse",
                "DataAfterTerminal","UnknownTerminal","UnknownRecordVariant","CapacityExceeded","MissingTerminal","NotStarted"};
            bool noAcquisition=reply.Cleanup=="NotOpened" && reply.RawFrames!=null && reply.RawFrames.Length==0 && reply.Trace!=null &&
                !reply.Trace.Contains("Factory ENTER") && (reply.Outcome=="Cancelled" || reply.Outcome=="AcquisitionRefusedOrFailed");
            if(reply.Format!="J2534Diag.ModuleWorkerResult/1" || reply.Nonce!=request.Nonce || reply.Module!=request.Module || reply.Origin!=request.Origin ||
                reply.ProcessId!=pid || reply.SourceCommit!=BuildIdentity.SourceCommit || reply.RawFrames==null || reply.RawFrames.Length>128 ||
                reply.Trace==null || reply.Trace.Length>512 || reply.Trace.Any(x=>x==null || x.Length>9000) || reply.Quarantined ||
                reply.Cleanup!="Succeeded" && !noAcquisition || !outcomes.Contains(reply.Outcome) || reply.ReadOutcome!=reply.Outcome)
                throw new InvalidDataException("Worker identity/cleanup result is unverified.");
            var parser=new GmModuleReply(GmModuleRoute.Named(request.Module));
            foreach(string raw in reply.RawFrames) {
                if(raw==null || raw.Length<10 || raw.Length>24 || raw.Length%2!=0 || !raw.All(Uri.IsHexDigit))throw new InvalidDataException("Worker raw frame invalid.");
                parser.Accept(Enumerable.Range(0,raw.Length/2).Select(i=>Convert.ToByte(raw.Substring(i*2,2),16)).ToArray(),0);
            }
            if(reply.Outcome=="SourceFormatComplete" && !parser.Snapshot().Complete)throw new InvalidDataException("Worker completion disagrees with raw frames.");
        }
        public static int Entry()
        {
            try {
                // WinExe has redirected pipe handles but no console code page.
                // Set explicit stream readers/writers; OutputEncoding's setter
                // calls console APIs and fails with ERROR_INVALID_HANDLE here.
                Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false),1024) {AutoFlush=true});
                Console.SetError(new StreamWriter(Console.OpenStandardError(),new UTF8Encoding(false),1024) {AutoFlush=true});
                Console.SetIn(new StreamReader(Console.OpenStandardInput(),new UTF8Encoding(false,true),false,1024));
                string line=ReadLineBounded(Console.In,8192);var request=Parse<GmWorkerRequest>(line);ValidateRequest(request);
                var cancel=new CancellationTokenSource();
                var control=new Thread(()=> {try {string command=ReadLineBounded(Console.In,128);if(command==null || command=="cancel:"+request.Nonce)cancel.Cancel();else cancel.Cancel();}catch {cancel.Cancel();}}) {IsBackground=true};control.Start();
                NativeGmModuleApi api=null;var route=GmModuleRoute.Named(request.Module);
                var report=new NativeGmModuleSession().Run(route,()=> {
                    ValidateRequest(request);
                    GmModuleProvider reviewed=null;
                    if(request.Origin=="Registered") {
                        reviewed=GmModuleProvider.CaptureTopdon();
                        if(!string.Equals(reviewed.Path,Path.GetFullPath(request.ReviewedProviderPath),StringComparison.OrdinalIgnoreCase) || reviewed.Sha256!=request.ReviewedProviderSha256)
                            throw new InvalidDataException("Child provider differs from owner-reviewed registration/file.");
                    }
                    api=request.Origin=="Fixture"?(NativeGmModuleApi)new NativeGmModuleFixtureApi(request.FixturePath,request.FixtureSha256,route):
                        new NativeGmModuleRegisteredApi(reviewed,route);
                    return api;
                },()=>!cancel.IsCancellationRequested,cancel.Token,stage=>Console.Error.WriteLine(DateTime.UtcNow.ToString("O")+" "+stage));
                var reply=new GmWorkerReply {Origin=request.Origin,Module=request.Module,Nonce=request.Nonce,SourceCommit=BuildIdentity.SourceCommit,
                    ProcessId=Process.GetCurrentProcess().Id,Outcome=report.Result.Outcome,ReadOutcome=report.ReadOutcome,Cleanup=report.CleanupOutcome,
                    Quarantined=report.Quarantined,RawFrames=report.Result.RawFrames.ToArray(),Trace=report.Events.ToArray()};
                string json=JsonConvert.SerializeObject(reply,Settings);if(json.Length>262144)throw new InvalidDataException("Worker result exceeds bound.");
                Console.WriteLine(json);return report.Quarantined?4:0;
            } catch(Exception e) {Console.Error.WriteLine(e.GetType().Name+": "+e.Message);return 3;}
        }
        internal static string ReadLineBounded(TextReader reader,int max)
        {
            var line=new StringBuilder();int ch;
            while((ch=reader.Read())!=-1) {if(ch=='\n')return line.ToString().TrimEnd('\r');if(line.Length>=max)throw new InvalidDataException("Control line exceeds bound.");line.Append((char)ch);}
            return line.Length==0?null:line.ToString();
        }
    }
}

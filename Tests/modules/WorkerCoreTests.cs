using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using J2534Diag;

static class WorkerCoreTests
{
    static int checks;
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;Console.WriteLine("PASS "+name);}
    static void Denied(Action a,string name){try{a();}catch(Exception e)when(e is InvalidOperationException || e is InvalidDataException || e is ArgumentException || e is JsonException){Check(true,name);return;}throw new Exception("Not rejected: "+name);}
    static GmWorkerRequest Request(){return new GmWorkerRequest {Origin="Fixture",Module="EBCM",Nonce=Guid.NewGuid().ToString("N"),ConsentUtc=DateTime.UtcNow.ToString("O"),Vin="3GYFNEE31CS519173",ReadConsent=true,SingleAdapterObserved=true,OtherAppsClosed=true,EngineOffObserved=true,FixturePath=Path.GetFullPath("mock-gm-module.dll"),FixtureSha256=GmModuleWorker.FixtureSha256};}
    public static int Main(string[] args)
    {
        try {
            bool remaining=args[0]=="--remaining";
            string dir=Path.GetFullPath(args[remaining?1:0]);
            if(!remaining) {
            Directory.CreateDirectory(dir);string dll=Path.Combine(dir,"mock-gm-module.dll");File.WriteAllText(dll,"pure identity fixture; not loaded");
            string hash=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(dll))).ToLowerInvariant();string registration=dll;
            var identity=GmModuleProvider.CaptureQualificationRegistration(()=>registration,hash);
            Check(identity.IsFixture && identity.Path==dll && identity.Sha256==hash,"immutable qualification identity");
            using(var locked=new FileStream(dll,FileMode.Open,FileAccess.Read,FileShare.Read)) {identity.Revalidate(locked);Check(true,"locked-file revalidation");registration=Path.Combine(dir,"changed.dll");Denied(()=>identity.Revalidate(locked),"registration drift denied");registration=dll;}
            Denied(()=>GmModuleProvider.CaptureQualificationRegistration(()=>"relative.dll",hash),"relative registration refused");
            Denied(()=>GmModuleProvider.CaptureQualificationRegistration(()=>dll,new string('0',64)),"wrong provider hash refused");
            var initialRequest=Request();GmModuleWorker.ValidateRequest(initialRequest);Check(true,"fresh scoped request");
            foreach(string condition in new[]{"consent","single","apps","engine","vin","time","origin","module","fixture"}) {
                var r=Request();switch(condition){case "consent":r.ReadConsent=false;break;case "single":r.SingleAdapterObserved=false;break;case "apps":r.OtherAppsClosed=false;break;case "engine":r.EngineOffObserved=false;break;case "vin":r.Vin="UNKNOWN";break;case "time":r.ConsentUtc=DateTime.UtcNow.AddMinutes(-2).ToString("O");break;case "origin":r.Origin="PhysicalVerified";break;case "module":r.Module="AWD";break;case "fixture":r.FixtureSha256=new string('0',64);break;}
                Denied(()=>GmModuleWorker.ValidateRequest(r),"request boundary "+condition);
            }
            var physical=Request();physical.Origin="Registered";physical.FixturePath="";physical.FixtureSha256="";Denied(()=>GmModuleWorker.ValidateRequest(physical),"physical worker release denied");
            }
            var request=Request();
            string json=JsonConvert.SerializeObject(request,GmModuleWorker.Settings);
            Check(GmModuleWorker.Parse<GmWorkerRequest>(json).Nonce==request.Nonce,"strict request roundtrip");
            Denied(()=>GmModuleWorker.Parse<GmWorkerRequest>(json.Replace("\"ReadConsent\":true","\"ReadConsent\":\"true\"")),"string cannot impersonate boolean");
            Denied(()=>GmModuleWorker.Parse<GmWorkerRequest>(json.TrimEnd('}')+",\"$type\":\"Unknown.Type\"}"),"unknown metadata rejected");
            Denied(()=>GmModuleWorker.Parse<GmWorkerRequest>(json.TrimEnd('}')+",\"Origin\":\"Fixture\"}"),"duplicate JSON field rejected");
            Denied(()=>GmModuleWorker.Parse<GmWorkerRequest>("{}"),"missing fields rejected");
            var reply=new GmWorkerReply {Origin=request.Origin,Module=request.Module,Nonce=request.Nonce,SourceCommit=BuildIdentity.SourceCommit,ProcessId=12,
                Outcome="SourceFormatComplete",ReadOutcome="SourceFormatComplete",Cleanup="Succeeded",Quarantined=false,RawFrames=new[]{"0000054381000000F3"},Trace=new[]{"NativeUnload=Succeeded"}};
            GmModuleWorker.ValidateReply(request,reply,12);Check(true,"reply identity/raw completion accepted");
            reply.Nonce=Guid.NewGuid().ToString("N");Denied(()=>GmModuleWorker.ValidateReply(request,reply,12),"reply nonce substitution rejected");reply.Nonce=request.Nonce;
            Denied(()=>GmModuleWorker.ValidateReply(request,reply,13),"reply child identity rejected");
            reply.RawFrames=new string[0];Denied(()=>GmModuleWorker.ValidateReply(request,reply,12),"forged completion rejected by raw replay");
            reply.Outcome=reply.ReadOutcome="Cancelled";reply.Cleanup="NotOpened";reply.Trace=new string[0];GmModuleWorker.ValidateReply(request,reply,12);Check(true,"known no-acquisition cancellation is clean");
            reply.Trace=new[]{"Factory ENTER"};Denied(()=>GmModuleWorker.ValidateReply(request,reply,12),"unproved post-factory cleanup rejected");
            reply.Cleanup="Succeeded";reply.Quarantined=true;Denied(()=>GmModuleWorker.ValidateReply(request,reply,12),"quarantined child result rejected");
            Console.WriteLine("PASS TOTAL "+checks+" NEW provider/worker boundary checks; no DLL loaded/native call");return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}

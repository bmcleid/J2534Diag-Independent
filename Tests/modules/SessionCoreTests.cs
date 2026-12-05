using System;
using System.IO;
using System.Reflection;
using J2534Diag;

static class SessionCoreTests
{
    static int checks;
    static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;Console.WriteLine("PASS "+label);}
    static void Denied(Action action,string label){try{action();}catch(InvalidOperationException){Check(true,label);return;}catch(InvalidDataException){Check(true,label);return;}throw new Exception("Not denied: "+label);}
    public static int Main(string[] args)
    {
        try {
            string dll=Path.GetFullPath(args[0]),root=Path.GetFullPath(args[1]);Directory.CreateDirectory(root);
            if(args.Length>2 && args[2]=="--default-gate-only") {
                Check(!GmModuleQualification.Enabled && !GmModuleReadSession.PhysicalQualified,"ordinary build retains physical release block");
                Check(!GmModuleQualification.Allows("EBCM") && !GmModuleQualification.Allows("BCM"),"ordinary build cannot borrow qualification scope");return 0;
            }
            if(args.Length>2 && args[2]=="--qualification-only") {
                Check(GmModuleQualification.Enabled && !GmModuleReadSession.PhysicalQualified,"qualification scope does not claim physical acceptance");
                var scoped=new GmWorkerRequest {Origin="Registered",Module="EBCM",Nonce=Guid.NewGuid().ToString("N"),ConsentUtc=DateTime.UtcNow.ToString("O"),Vin="3GYFNEE31CS519173",ReadConsent=true,SingleAdapterObserved=true,OtherAppsClosed=true,EngineOffObserved=true,ReviewedProviderPath=dll,ReviewedProviderSha256=GmModuleProvider.TopdonSha256};
                GmModuleWorker.ValidateRequest(scoped);Check(true,"only scoped EBCM registration envelope admitted without native access");
                foreach(string target in new[]{"BCM","AFL","ParkingBrake","AWD"}) {scoped.Module=target;Denied(()=>GmModuleWorker.ValidateRequest(scoped),"qualification denies "+target);}
                GmModuleQualification.ConsumeAttempt(root);string attempt=GmModuleQualification.AttemptPath(root);string original=File.ReadAllText(attempt);
                bool refused=false;try{GmModuleQualification.ConsumeAttempt(root);}catch(IOException){refused=true;}
                Check(refused && File.ReadAllText(attempt)==original,"one build attempt is retained and cannot be repeated");
                return 0;
            }
            if(args.Length>2 && args[2]=="--nonce-only") {
                var nonceRequest=new GmWorkerRequest {Origin="Fixture",Module="EBCM",Nonce=Guid.NewGuid().ToString("N"),ConsentUtc=DateTime.UtcNow.ToString("O"),Vin="3GYFNEE31CS519173",ReadConsent=true,SingleAdapterObserved=true,OtherAppsClosed=true,EngineOffObserved=true,FixturePath=dll,FixtureSha256=GmModuleWorker.FixtureSha256};
                string nonceReceipt=Path.Combine(root,nonceRequest.Nonce+".launch-used");File.WriteAllText(nonceReceipt,"existing consent receipt");
                var supervisor=new GmModuleWorkerSupervisor(dll,"",root,5000,200);
                var outcome=supervisor.RunAsync(nonceRequest,System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                Check(outcome.Reply==null && outcome.ChildExited && !outcome.Quarantined && !File.Exists(Path.Combine(root,"provider.lease.dirty")),"consumed nonce refused before process/native launch");
                Check(File.ReadAllText(nonceReceipt)=="existing consent receipt","refusal preserves original one-shot receipt");
                return 0;
            }
            Func<GmModuleProvider> capture=()=>GmModuleProvider.Fixture(dll,GmModuleWorker.FixtureSha256);
            var physical=new GmModuleSessionController();Check(!physical.ReleaseAllowed && !physical.CanStart,"production release stays blocked without registry/device access");
            var c=new GmModuleSessionController(capture,Path.Combine(root,"normal"),true);
            Check(!c.CanStart,"no implicit provider review");
            Check(c.Review().Contains(GmModuleWorker.FixtureSha256) && c.CanStart,"static review binds exact fixture bytes");
            foreach(int missing in new[]{0,1,2,3}) {int i=missing;Denied(()=>c.Begin("EBCM",i!=0,i!=1,i!=2,i!=3),"missing confirmation "+i);}
            Denied(()=>c.Begin("AWD",true,true,true,true),"no guessed AWD route");
            Denied(()=>c.Begin("ParkingBrake",true,true,true,true),"parking-brake route absent from session UI scope");
            var request=c.Begin("EBCM",true,true,true,true);
            Check(File.Exists(c.PlanPath) && File.ReadAllText(c.PlanPath).Contains(request.Nonce),"plan saved before launch with fresh nonce");
            Check(!c.HasFreshReview && !c.CanStart,"review consumed at session boundary");
            Denied(()=>c.Begin("EBCM",true,true,true,true),"duplicate session refused");
            c.Complete(new GmWorkerOutcome {Outcome="WorkerRefused",ChildExited=true,Error="simulated no-device result"});
            Check(File.Exists(c.PlanPath+".outcome.json") && !c.HasFreshReview,"outcome retained and review remains consumed");
            c.Review();typeof(GmModuleSessionController).GetField("_reviewed",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(c,DateTime.UtcNow.AddMinutes(-2));
            Check(!c.CanStart,"expired review cannot start");
            string registration=dll;var drift=new GmModuleSessionController(()=>GmModuleProvider.CaptureQualificationRegistration(()=>registration,GmModuleWorker.FixtureSha256),Path.Combine(root,"drift"),true);
            drift.Review();registration=Path.Combine(root,"changed.dll");Denied(()=>drift.Begin("BCM",true,true,true,true),"changed registration blocked before launch");
            Check(!drift.HasFreshReview,"failed revalidation consumes prior review");
            c.Review();c.Begin("AFL",true,true,true,true);c.Complete(new GmWorkerOutcome {Outcome="WorkerCleanupUnverified",Quarantined=true,ChildExited=true});
            Denied(()=>c.Review(),"unknown cleanup blocks review and restart");
            var dirtyRoot=Path.Combine(root,"dirty");Directory.CreateDirectory(dirtyRoot);string marker=Path.Combine(dirtyRoot,"provider.lease.dirty");File.WriteAllText(marker,"preserve");
            var dirty=new GmModuleSessionController(capture,dirtyRoot,true);Denied(()=>dirty.Review(),"previous dirty marker blocks new controller");
            Check(dirty.RecoveryText().Contains("BLOCKED") && File.ReadAllText(marker)=="preserve","recovery inspection preserves dirty evidence");
            var disk=new GmModuleSessionController(capture,Path.Combine(root,"disk"),true);disk.Review();disk.Begin("BCM",true,true,true,true);Directory.CreateDirectory(disk.PlanPath+".outcome.json");
            bool failed=false;try{disk.Complete(new GmWorkerOutcome {Outcome="WorkerRefused",ChildExited=true});}catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
            Check(failed && !disk.CanStart && disk.RecoveryText().Contains("BLOCKED"),"outcome persistence failure blocks another session");
            Console.WriteLine("PASS TOTAL "+checks+" NEW controller checks; no DLL loaded or device accessed");return 0;
        } catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}

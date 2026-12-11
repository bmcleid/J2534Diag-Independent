using System;
using System.IO;
using System.Linq;
using J2534Diag;

static class QualificationScopeChecks
{
    static int checks;
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;Console.WriteLine("PASS "+text);}
    static void Denied(Action action,string text)
    {try{action();}catch(InvalidDataException){Check(true,text);return;}catch(InvalidOperationException){Check(true,text);return;}throw new Exception("Not refused: "+text);}
    static int Main(string[] args)
    {
        string expected=args[0],root=Path.GetFullPath(args[1]);Directory.CreateDirectory(root);
        Check(!GmModuleReadSession.PhysicalQualified,"ordinary physical release remains false");
        Check(GmModuleQualification.Enabled==(expected!="blocked"),"qualification enabled only in explicit profile");
        var request=new GmWorkerRequest {Origin="Registered",Nonce=Guid.NewGuid().ToString("N"),ConsentUtc=DateTime.UtcNow.ToString("O"),Vin="3GYFNEE31CS519173",ReadConsent=true,SingleAdapterObserved=true,OtherAppsClosed=true,EngineOffObserved=true,ReviewedProviderPath=Path.GetFullPath("reviewed-provider.dll"),ReviewedProviderSha256=GmModuleProvider.TopdonSha256};
        foreach(string module in new[]{"BCM","EBCM","AFL","Parking brake","AWD"}) {
            request.Module=module;
            if(module==expected){GmModuleWorker.ValidateRequest(request);Check(GmModuleQualification.Allows(module),"only selected registered envelope admitted: "+module);}
            else Denied(()=>GmModuleWorker.ValidateRequest(request),"registered envelope denied: "+module);
        }
        int captured=0;var controller=new GmModuleSessionController(()=>{captured++;throw new Exception("No provider capture permitted");},root,false);
        Check(!controller.CanStart,"new controller cannot start without review");
        Denied(()=>controller.Begin(expected=="BCM"?"EBCM":"BCM",true,true,true,true),"other target denied before provider capture");
        Check(captured==0,"profile checks never capture provider or load DLL");
        if(expected!="blocked") {
            Check(GmModuleQualification.Module==expected && Path.GetFileName(GmModuleQualification.AttemptPath(root))==expected+"-qualification-workspace.attempt-used","module-specific receipt scope");
            GmModuleQualification.ConsumeAttempt(root);var bytes=File.ReadAllBytes(GmModuleQualification.AttemptPath(root));
            bool rejected=false;try{GmModuleQualification.ConsumeAttempt(root);}catch(IOException){rejected=true;}
            Check(rejected && File.ReadAllBytes(GmModuleQualification.AttemptPath(root)).SequenceEqual(bytes),"second attempt refused; original receipt preserved");
            Check(BuildIdentity.Release==(expected=="BCM"?"R37-BCM-qualification":"R36-EBCM-qualification-readfix"),"module-specific runtime label");
        } else Denied(()=>GmModuleQualification.ConsumeAttempt(root),"default build cannot consume qualification attempt");
        if(expected=="BCM") {
            var route=GmModuleRoute.Named("BCM");
            Check(BitConverter.ToString(route.RequestFrame()).Replace("-","")=="0000024103A9811200000000" && route.ResponseId==0x541,"BCM retains exact source-observed request/responder");
            Denied(()=>route.RequireRequest(GmModuleRoute.Named("EBCM").RequestFrame()),"BCM final request boundary rejects EBCM bytes");
        }
        Console.WriteLine("PASS TOTAL "+checks+" changed-profile checks; no provider/device operation");return 0;
    }
}

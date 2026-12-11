using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace J2534Diag
{
    // UI policy and evidence only; all device work stays in the existing worker.
    internal sealed class GmModuleSessionController
    {
        private readonly Func<GmModuleProvider> _capture;
        private readonly bool _fixture;
        private GmModuleProvider _review;
        private DateTime _reviewed;
        private bool _active,_blocked;
        internal string DirectoryPath {get;private set;}
        internal string PlanPath {get;private set;}
        internal string ReviewText {get;private set;}="No provider reviewed. No device opened.";
        internal bool ReleaseAllowed {get {return _fixture || GmModuleReadSession.PhysicalQualified || GmModuleQualification.Enabled;}}
        internal bool HasFreshReview {get {return _review!=null && DateTime.UtcNow>=_reviewed && DateTime.UtcNow-_reviewed<TimeSpan.FromSeconds(60);}}
        internal bool CanStart {get {return ReleaseAllowed && HasFreshReview && !_active && !_blocked && (_fixture || !File.Exists(GmModuleQualification.AttemptPath(DirectoryPath))) && !File.Exists(Path.Combine(DirectoryPath,"provider.lease.dirty"));}}
        internal GmModuleSessionController():this(GmModuleProvider.CaptureTopdon,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"J2534Diag","ModuleWorkers","Registered"),false) {}
        internal GmModuleSessionController(Func<GmModuleProvider> capture,string directory,bool fixture)
        {_capture=capture;DirectoryPath=Path.GetFullPath(directory);_fixture=fixture;}
        internal void Invalidate() {_review=null;ReviewText="Review consumed or invalidated. Review again before another session.";}
        internal string RecoveryText()
        {
            bool attempted=GmModuleQualification.Enabled && File.Exists(GmModuleQualification.AttemptPath(DirectoryPath));
            bool dirty=File.Exists(Path.Combine(DirectoryPath,"provider.lease.dirty"));
            return "Evidence folder: "+DirectoryPath+"\r\n"+(attempted?"This build's qualification attempt is consumed. Preserve evidence; no second attempt.\r\n":"")+(dirty || _blocked?
                "BLOCKED: cleanup/evidence unverified. Preserve session files; close other diagnostic apps and obtain evidence review. No automatic reconnect, marker deletion or reset.":
                "No recorded cleanup block here. This does not prove adapter release or exclude another application's ownership.");
        }
        internal string Review()
        {
            if(_active)throw new InvalidOperationException("A module session is active.");
            Invalidate();
            if(_blocked || File.Exists(Path.Combine(DirectoryPath,"provider.lease.dirty")))throw new InvalidOperationException(RecoveryText());
            var provider=_capture();
            if(provider.IsFixture!=_fixture)throw new InvalidDataException("Review origin mismatch.");
            provider.Verify();_review=provider;_reviewed=DateTime.UtcNow;
            ReviewText=(_fixture?"QUALIFICATION FIXTURE ONLY":"HKLM64 AA-RLink static file/registration review")+"\r\n"+provider.Path+"\r\nSHA256: "+provider.Sha256+
                "\r\nNo DLL loaded, device opened or adapter/ECU identity authenticated. Review expires after 60 seconds.";
            return ReviewText;
        }
        internal GmWorkerRequest Begin(string module,bool consent,bool single,bool closed,bool engineOff)
        {
            if(!_fixture && GmModuleQualification.Enabled && !GmModuleQualification.Allows(module))throw new InvalidDataException("Qualification permits "+GmModuleQualification.Module+" only.");
            if(module!="EBCM" && module!="BCM" && module!="AFL")throw new InvalidDataException("Module is outside this UI release scope.");
            if(!consent || !single || !closed || !engineOff)throw new InvalidDataException("All scoped session confirmations are required.");
            if(!CanStart)throw new InvalidOperationException("Fresh review/release required, or recovery block is present.");
            var provider=_review;Invalidate(); // Consumed even if revalidation or persistence fails.
            provider.Verify();
            var request=new GmWorkerRequest {Origin=_fixture?"Fixture":"Registered",Module=module,Nonce=Guid.NewGuid().ToString("N"),ConsentUtc=DateTime.UtcNow.ToString("O"),Vin="3GYFNEE31CS519173",
                ReadConsent=true,SingleAdapterObserved=true,OtherAppsClosed=true,EngineOffObserved=true,
                FixturePath=_fixture?provider.Path:"",FixtureSha256=_fixture?provider.Sha256:"",
                ReviewedProviderPath=_fixture?"":provider.Path,ReviewedProviderSha256=_fixture?"":provider.Sha256};
            GmModuleWorker.ValidateRequest(request);
            Directory.CreateDirectory(DirectoryPath);PlanPath=Path.Combine(DirectoryPath,request.Nonce+".plan.json");
            using(var f=new FileStream(PlanPath,FileMode.CreateNew,FileAccess.Write,FileShare.Read))
            using(var w=new StreamWriter(f,new UTF8Encoding(false)))w.Write(JsonConvert.SerializeObject(new {Build=BuildIdentity.SourceCommit,OwnerAttestedVin=request.Vin,Request=request},Formatting.Indented));
            _active=true;return request;
        }
        internal void Complete(GmWorkerOutcome outcome)
        {
            try {
                if(!_active || PlanPath==null)throw new InvalidOperationException("No controller session to complete.");
                File.WriteAllText(PlanPath+".outcome.json",JsonConvert.SerializeObject(outcome,Formatting.Indented),new UTF8Encoding(false));
                if(outcome==null || !outcome.ChildExited || outcome.Quarantined)_blocked=true;
            } catch {_blocked=true;throw;}
            finally {_active=false;Invalidate();}
        }
    }
}

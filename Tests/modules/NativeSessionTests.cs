using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using J2534Diag;

static class NativeSessionTests
{
    static int checks;
    static void Check(bool ok,string name) {if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);checks++;}
    sealed class Api:INativeGmModuleApi
    {
        public readonly List<string> Calls=new List<string>();public string Fail="",Throw="";public Action<string> After;
        public int Writes,Reads;public bool Busy,IndicationQueue;public uint LastReadCount {get;private set;}
        public IEnumerable<string> NativeTrace {get{return Calls.ToArray();}}
        uint Call(string n) {Calls.Add(n);After?.Invoke(n);if(Throw==n)throw new InvalidOperationException(n);return Fail==n?7u:0u;}
        public uint Open(out uint d) {d=Fail=="Open"?0u:1u;return Call("Open");}
        public uint ConnectCan500k(uint d,out uint c) {c=Fail=="Connect"?0u:2u;return Call("Connect");}
        public uint StartExactFilter(uint c,uint responder,out uint f) {if(responder!=0x543)throw new Exception("filter");f=Fail=="Filter"?0u:3u;return Call("Filter");}
        public void WriteExact(uint c,byte[] frame,Func<bool> permission,CancellationToken cancellation)
        {GmModuleRoute.Named("EBCM").RequireRequest(frame);cancellation.ThrowIfCancellationRequested();if(!permission())throw new InvalidOperationException();Writes++;if(Call("Write")!=0)throw new InvalidOperationException();}
        public IList<GmModuleFrame> ReadFrames(uint c,int max,int timeout)
        {
            Check(max==16 && timeout>=0 && timeout<=100,"bounded read arguments");Reads++;if(Call("Read")!=0)throw new InvalidOperationException();
            if(Writes==0) {LastReadCount=Busy || IndicationQueue?1u:0u;return Busy?new List<GmModuleFrame>{Frame()}:new List<GmModuleFrame>();}
            LastReadCount=1;return new List<GmModuleFrame>{Frame()};
        }
        static GmModuleFrame Frame() {return new GmModuleFrame{Data=new byte[]{0,0,5,0x43,0x81,0,0,0,0xF3},RxStatus=0};}
        public uint StopFilter(uint c,uint f) {return Call("Stop");}
        public uint Disconnect(uint c) {return Call("Disconnect");}
        public uint Close(uint d) {return Call("Close");}
        public void Dispose() {if(Call("Unload")!=0)throw new InvalidOperationException();}
    }
    static NativeGmModuleReport Run(Api api,Func<bool> permit=null,CancellationToken token=default(CancellationToken))
    {return new NativeGmModuleSession().Run(GmModuleRoute.Named("EBCM"),()=>api,permit??(()=>true),token);}
    static void Clean(Api api,NativeGmModuleReport r,string name)
    {Check(r.CleanupOutcome=="Succeeded" && !r.Quarantined && J2534ConnectionOwnership.CurrentOwner==null,name+" cleanup/lease");Check(api.Calls.Last()=="Unload",name+" unload last");}
    public static int Main(string[] args)
    {
        try {
            if(args.Length==2 && args[0]=="--failure") {
                var api=new Api{Fail=args[1]};var report=Run(api);
                Check(report.Quarantined && report.Result.Outcome=="CleanupUnverified" && !report.Result.Complete,"cleanup failure suppresses completion");
                Check(J2534ConnectionOwnership.CurrentOwner!=null,"cleanup failure retains lease");
                int factory=0;new NativeGmModuleSession().Run(GmModuleRoute.Named("EBCM"),()=>{factory++;return new Api();},()=>true,CancellationToken.None);
                Check(factory==0,"quarantine blocks next factory");
                Check(api.Calls.Contains("Stop") && api.Calls.Contains("Disconnect") && api.Calls.Contains("Close"),"all cleanup stages attempted");
                Check(args[1]=="Unload" || !api.Calls.Contains("Unload"),"unsafe cleanup never unloads");
                Console.WriteLine("PASS child "+args[1]+" checks="+checks);return 0;
            }
            int created=0;var r=new NativeGmModuleSession().Run(GmModuleRoute.Named("EBCM"),()=>{created++;return new Api();},()=>false,CancellationToken.None);
            Check(created==0 && r.CleanupOutcome=="NotOpened" && !r.Quarantined,"no consent no factory");
            r=new NativeGmModuleSession().Run(GmModuleRoute.Named("EBCM"),()=>{created++;return new Api();},()=>true,new CancellationToken(true));
            Check(created==0 && r.Result.Outcome=="Cancelled","pre-cancel no factory");
            object owner=new object();J2534ConnectionOwnership.TryAcquire(owner,"other scanner");
            r=new NativeGmModuleSession().Run(GmModuleRoute.Named("EBCM"),()=>{created++;return new Api();},()=>true,CancellationToken.None);
            Check(created==0 && J2534ConnectionOwnership.CurrentOwner=="other scanner","competing owner preserved");J2534ConnectionOwnership.Release(owner);
            var apiOk=new Api();r=Run(apiOk);Check(r.Result.Complete && apiOk.Writes==1,"one exact request completes");
            Check(apiOk.Calls.SequenceEqual(new[]{"Open","Connect","Filter","Read","Write","Read","Stop","Disconnect","Close","Unload"}),"full lifecycle order");Clean(apiOk,r,"normal");
            foreach(string point in new[]{"Open","Connect","Filter","Read","Write"}) {
                var api=new Api{Fail=point};r=Run(api);Clean(api,r,"failure "+point);Check(!r.Result.Complete,"failure incomplete "+point);
            }
            foreach(string point in new[]{"Open","Connect","Filter","Read"}) {
                var cancel=new CancellationTokenSource();var api=new Api{After=n=>{if(n==point)cancel.Cancel();}};
                r=Run(api,()=>true,cancel.Token);Clean(api,r,"cancel "+point);Check(api.Writes==0 && !r.Result.Complete,"cancel prevents write "+point);
            }
            bool consent=true;var revoked=new Api{After=n=>{if(n=="Read")consent=false;}};r=Run(revoked,()=>consent);Clean(revoked,r,"revocation");Check(revoked.Writes==0,"final permission revoked zero writes");
            foreach(bool indication in new[]{false,true}) {
                var busy=new Api{Busy=!indication,IndicationQueue=indication};r=Run(busy);Clean(busy,r,"busyqueue");
                Check(busy.Writes==0 && busy.Reads==4 && !r.Result.Complete,"native nonempty queue withheld including indications");
            }
            var used=new NativeGmModuleSession();used.Run(GmModuleRoute.Named("EBCM"),()=>new Api(),()=>true,CancellationToken.None);
            bool denied=false;try {used.Run(GmModuleRoute.Named("EBCM"),()=>new Api(),()=>true,CancellationToken.None);}catch(InvalidOperationException){denied=true;}Check(denied,"session cannot be reused");
            foreach(string stage in new[]{"Stop","Disconnect","Close","Unload"}) {
                string host=Environment.ProcessPath;
                var start=new ProcessStartInfo(host){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};
                start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);start.ArgumentList.Add("--failure");start.ArgumentList.Add(stage);
                using(var child=Process.Start(start)) {string text=child.StandardOutput.ReadToEnd(),error=child.StandardError.ReadToEnd();if(!child.WaitForExit(10000)){child.Kill();throw new Exception("child timeout");}Console.Write(text);Check(child.ExitCode==0,"isolated cleanup "+stage+" "+error);}
            }
            Console.WriteLine("PASS new session checks="+checks+" plus isolated child assertions; no provider/device/vehicle");return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}

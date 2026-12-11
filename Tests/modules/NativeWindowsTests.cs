using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using J2534Diag;

static class NativeWindowsTests
{
    static int checks;
    static void Check(bool ok,string name) {if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);checks++;}
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
    static void Denied(Action action,string name) {bool denied=false;try{action();}catch(InvalidOperationException){denied=true;}Check(denied,name);}
    public static int Main(string[] args)
    {
        try {
            string dll=Path.GetFullPath(args[0]),hash=args[1],mode=args[2],module=args[3],output=Path.GetFullPath(args[4]);
            Directory.CreateDirectory(output);string tag=mode+"-"+module.Replace(" ","-");
            string log=Path.Combine(output,tag+".native.txt");
            Environment.SetEnvironmentVariable("GM_MODULE_CASE",mode);
            Environment.SetEnvironmentVariable("GM_MODULE_NATIVE_LOG",log);
            var route=GmModuleRoute.Named(module);NativeGmModuleFixtureApi api=null;
            if(mode=="gate") {
                api=new NativeGmModuleFixtureApi(dll,hash,route);uint device,channel,filter;
                Check(api.Open(out device)==0,"real fixture Open");Check(api.ConnectCan500k(device,out channel)==0,"real fixture CAN5/flags0/500k");
                Check(api.StartExactFilter(channel,route.ResponseId,out filter)==0,"real fixture exact PASS filter/no FC");
                var bad=route.RequestFrame();bad[5]=0x14;Denied(()=>api.WriteExact(channel,bad,()=>true,CancellationToken.None),"clear service denied before native entry");
                bad=route.RequestFrame();bad[3]++;Denied(()=>api.WriteExact(channel,bad,()=>true,CancellationToken.None),"wrong target denied before native entry");
                bad=route.RequestFrame();bad[7]=0x5A;Denied(()=>api.WriteExact(channel,bad,()=>true,CancellationToken.None),"unreviewed mask denied before native entry");
                Denied(()=>api.WriteExact(channel,route.RequestFrame(),()=>false,CancellationToken.None),"final native permission denial");
                bool cancelled=false;try{api.WriteExact(channel,route.RequestFrame(),()=>true,new CancellationToken(true));}catch(OperationCanceledException){cancelled=true;}
                Check(cancelled && api.NativeWriteEntries==0,"pre-native cancellation and zero rejected native entries");
                api.WriteExact(channel,route.RequestFrame(),()=>true,CancellationToken.None);
                Denied(()=>api.WriteExact(channel,route.RequestFrame(),()=>true,CancellationToken.None),"second native send withheld");
                Check(api.NativeWriteEntries==1,"exactly one native delegate entry");
                Check(api.StopFilter(channel,filter)==0 && api.Disconnect(channel)==0 && api.Close(device)==0,"direct fixture teardown");api.Dispose();
                Check(File.ReadAllLines(log).Count(x=>x=="WRITE_ENTER")==1,"C entry log agrees with pre-native observer");
                Check(GetModuleHandle(dll)==IntPtr.Zero,"actual fake DLL unloaded");
            } else {
                int factoryCalls=0;
                var report=new NativeGmModuleSession().Run(route,()=>{factoryCalls++;api=new NativeGmModuleFixtureApi(dll,hash,route);return api;},()=>true,CancellationToken.None);
                File.WriteAllLines(Path.Combine(output,tag+".session.txt"),new[]{"Read="+report.ReadOutcome,"Cleanup="+report.CleanupOutcome,"Quarantine="+report.Quarantined}.Concat(report.Events));
                Check(factoryCalls==1 && api!=null,"one fingerprinted fake binding");
                Check(api.NativeWriteEntries==(mode=="openfail" || mode=="connectfail" || mode=="filterfail" || mode=="queuebusy" || mode=="queueindication"?0:1),"exact native write-entry budget");
                bool quarantine=mode=="stopfail" || mode=="disconnectfail" || mode=="closefail";
                bool success=mode=="normal" || mode=="indication" || mode=="timeoutdata" || quarantine;
                Check(report.Result.Complete==(success && !quarantine),"complete result only after successful data and cleanup");
                Check(report.Quarantined==quarantine,"native cleanup quarantine state");
                string[] stages=File.ReadAllLines(log);
                if(quarantine) {
                    Check(report.Result.Outcome=="CleanupUnverified" && J2534ConnectionOwnership.CurrentOwner!=null,"cleanup failure suppresses accepted result and retains owner");
                    Check(stages.Contains("STOP") && stages.Contains("DISCONNECT") && stages.Contains("CLOSE"),"native cleanup attempts every remaining stage");
                    Check(GetModuleHandle(dll)!=IntPtr.Zero,"uncertain fake library retained");
                    int nextFactory=0;new NativeGmModuleSession().Run(route,()=>{nextFactory++;return api;},()=>true,CancellationToken.None);
                    Check(nextFactory==0,"native quarantine blocks restart before factory");
                } else {
                    Check(report.CleanupOutcome=="Succeeded" && J2534ConnectionOwnership.CurrentOwner==null,"native cleanup proven and shared lease released");
                    Check(GetModuleHandle(dll)==IntPtr.Zero,"native fake library absent after FreeLibrary");
                    if(mode=="normal" || mode=="indication" || mode=="timeoutdata") {
                        Check(report.Events.Any(x=>x.Contains("NativeRX")),"native raw payload evidence retained");
                        if(module=="EBCM")Check(report.Result.Codes.Single().Code=="B3902-00" && report.Result.Codes[0].RawStatus==0xD3,"exact original EBCM raw DTC/status through real PInvoke");
                    }
                    if(mode=="queueindication")Check(api.NativeWriteEntries==0 && report.Events.Count(x=>x=="PreWriteDrain=0")==4,"TX indications never masquerade as empty native queue");
                    if(mode=="timeoutdata")Check(report.Events.Any(x=>x.Contains("status=9 count=2")) && report.Events.Count(x=>x.StartsWith("NativeRX slot="))==2,"partial timeout admitted with complete native metadata");
                    if(mode=="wrongsource")Check(report.ReadOutcome=="WrongResponder","wrong source not decoded as expected module");
                }
            }
            Console.WriteLine("PASS case "+tag+" new checks="+checks+"; compiled fake only");return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}

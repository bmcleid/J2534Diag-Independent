using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;
using J2534Diag;

static class ModuleWorkerChecks
{
    static int checks,exit=1;
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;Console.WriteLine("PASS "+name);}
    static T Field<T>(object o,string name){return (T)o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);}
    static void Denied(Action action,string name){bool denied=false;try{action();}catch(InvalidDataException){denied=true;}Check(denied,name);}
    static GmWorkerRequest Request(string dll){return new GmWorkerRequest {Origin="Fixture",Module="EBCM",Nonce=Guid.NewGuid().ToString("N"),ConsentUtc=DateTime.UtcNow.ToString("O"),Vin="3GYFNEE31CS519173",ReadConsent=true,SingleAdapterObserved=true,OtherAppsClosed=true,EngineOffObserved=true,FixturePath=dll,FixtureSha256=GmModuleWorker.FixtureSha256};}
    static int Standin(string mode)
    {
        var r=GmModuleWorker.Parse<GmWorkerRequest>(Console.ReadLine());
        string ready=Environment.GetEnvironmentVariable("GM_STANDIN_READY");if(ready!=null)File.WriteAllText(ready,"ready");
        if(mode=="hang"){Thread.Sleep(Timeout.Infinite);return 4;}
        if(mode=="crash")return 17;
        if(mode=="stderrflood"){Console.Error.Write(new string('Y',100000));Console.Error.Flush();Thread.Sleep(Timeout.Infinite);return 4;}
        if(mode=="flood"){Console.Write(new string('X',300000));Console.Out.Flush();Thread.Sleep(Timeout.Infinite);return 4;}
        if(mode=="cooperative")Console.ReadLine();
        var reply=new GmWorkerReply {Origin=r.Origin,Module=r.Module,Nonce=mode=="forged"?Guid.NewGuid().ToString("N"):r.Nonce,SourceCommit=BuildIdentity.SourceCommit,
            ProcessId=Process.GetCurrentProcess().Id,Outcome="Cancelled",ReadOutcome="Cancelled",Cleanup="Succeeded",Quarantined=false,RawFrames=new string[0],Trace=new[]{"Standin cooperative exit; no native resource"}};
        Console.WriteLine(JsonConvert.SerializeObject(reply,GmModuleWorker.Settings));return 0;
    }
    static GmModuleWorkerSupervisor Supervisor(string mode,string root)
    {
        string executable=mode=="real"?typeof(BuildIdentity).Assembly.Location:Assembly.GetExecutingAssembly().Location;
        string arguments=mode=="real"?"--gm-module-worker":"--standin-"+mode;
        return new GmModuleWorkerSupervisor(executable,arguments,root,5000,200);
    }
    static async Task Ready(string path)
    {var elapsed=Stopwatch.StartNew();while(!File.Exists(path)){if(elapsed.ElapsedMilliseconds>5000)throw new Exception("standin not ready");await Task.Delay(20);}}
    [STAThread]public static int Main(string[] args)
    {
        try {
            if(args.Length==1 && args[0].StartsWith("--standin-"))return Standin(args[0].Substring(10));
            if(args[0].StartsWith("session"))return SessionUiChecks.Run(args[0],Path.GetFullPath(args[1]),Path.GetFullPath(args[2]));
            string mode=args[0],dll=Path.GetFullPath(args[1]),root=Path.GetFullPath(args[2]);Directory.CreateDirectory(root);
            Environment.SetEnvironmentVariable("GM_MODULE_NATIVE_LOG",Path.Combine(root,"native.txt"));
            Environment.SetEnvironmentVariable("GM_MODULE_CASE","normal");
            if(mode=="binding") {
                string registration=dll;var identity=GmModuleProvider.CaptureQualificationRegistration(()=>registration,GmModuleWorker.FixtureSha256);
                var route=GmModuleRoute.Named("EBCM");
                using(var api=new NativeGmModuleRegisteredApi(identity,route)) {
                    registration=Path.Combine(root,"changed.dll");uint unused;
                    Denied(()=>api.Open(out unused),"registration drift prevents native Open");
                    Check(!File.Exists(Path.Combine(root,"native.txt")),"no native call before valid registration");
                    registration=dll;uint device=0,channel=0,filter=0;Check(api.Open(out device)==0 && api.ConnectCan500k(device,out channel)==0,"qualified registration opens compiled fixture");
                    Check(api.StartExactFilter(channel,route.ResponseId,out filter)==0,"bound filter setup");
                    bool locked=false;try{using(var w=File.Open(dll,FileMode.Open,FileAccess.Write,FileShare.ReadWrite|FileShare.Delete)) {}}catch(IOException){locked=true;}Check(locked,"bound DLL cannot be modified");
                    registration=Path.Combine(root,"changed.dll");Denied(()=>api.WriteExact(channel,route.RequestFrame(),()=>true,CancellationToken.None),"registration drift prevents native write");
                    Check(api.NativeWriteEntries==0 && !File.ReadAllLines(Path.Combine(root,"native.txt")).Contains("WRITE_ENTER"),"pre-native observer and C entries both zero");
                    Check(api.StopFilter(channel,filter)==0 && api.Disconnect(channel)==0 && api.Close(device)==0,"changed registration does not prevent owned cleanup");
                }
            } else if(mode=="ui" || mode=="hostclose") {
                Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
                using(Form host=mode=="hostclose"?(Form)new MainForm():new GmModuleReviewForm()) {
                    host.Shown+=async (s,e)=> {
                        try {
                            var view=mode=="hostclose"?Field<GmModuleReviewForm>(host,"_moduleReview"):(GmModuleReviewForm)host;
                            if(mode=="ui") {
                                var result=await view.RunWorkerAsync(Supervisor("real",root),Request(dll));
                                Check(result.Reply!=null && !result.Quarantined,"real worker reply reaches actual WinForms");
                                Check(Field<TextBox>(view,"_detail").Text.Contains("0000054381B90200D3") && Field<Button>(view,"_save").Enabled,"worker raw bytes and export visible");
                                view.ExportReviewTo(Path.Combine(root,"worker-review.txt"));Check(File.ReadAllText(Path.Combine(root,"worker-review.txt")).Contains("Native cleanup: Succeeded"),"actual worker evidence export");
                                using(var bitmap=new Bitmap(host.Width,host.Height)){host.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(root,"worker-ui.png"));}
                                var denied=Request(dll);denied.Origin="Registered";denied.FixturePath="";denied.FixtureSha256="";
                                result=await view.RunWorkerAsync(Supervisor("real",root),denied);
                                Check(result.Reply==null && !Field<TextBox>(view,"_detail").Text.Contains("B90200D3") && !Field<Button>(view,"_save").Enabled,"refused physical start clears prior worker evidence");
                                exit=0;host.Close();
                            } else {
                                Field<TabControl>(host,"tabControl1").SelectedTab=Field<TabControl>(host,"tabControl1").TabPages["tabGmModuleEvidence"];view.CreateControl();
                                string ready=Path.Combine(root,"ready");Environment.SetEnvironmentVariable("GM_STANDIN_READY",ready);
                                var task=view.RunWorkerAsync(Supervisor("hang",root),Request(dll));await Ready(ready);
                                host.FormClosed+=(sender,closed)=> {try {Check(task.IsCompleted,"host closes only after worker task completes");var done=task.GetAwaiter().GetResult();
                                    Check(done.Quarantined && done.ChildExited,"forced child exit retains unverified-cleanup result");
                                    Check(File.Exists(Path.Combine(root,"provider.lease.dirty")),"forced close preserves durable marker");exit=0;
                                }catch(Exception error){Console.Error.WriteLine(error);exit=1;}};
                                Check(view.WorkerActive,"actual MainForm worker active");host.Close();
                                Check(!host.IsDisposed && view.WorkerActive,"actual MainForm Close deferred while child active");
                            }
                        }catch(Exception error){Console.Error.WriteLine(error);exit=1;host.Dispose();}
                    };
                    Application.Run(host);Check(exit==0,"actual Application.Run exited normally after worker disposition");
                }
            } else {
                var request=Request(dll);var cancel=new CancellationTokenSource();string ready=Path.Combine(root,"ready");Environment.SetEnvironmentVariable("GM_STANDIN_READY",ready);
                string runMode=mode=="normal" || mode=="physicaldenied"?"real":mode=="prefixout"?"flood":mode=="prefixerr"?"stderrflood":mode;
                if(mode=="physicaldenied"){request.Origin="Registered";request.FixturePath="";request.FixtureSha256="";}
                var task=Supervisor(runMode,root).RunAsync(request,cancel.Token);
                if(mode=="hang" || mode=="cooperative"){Ready(ready).GetAwaiter().GetResult();cancel.Cancel();}
                var result=task.GetAwaiter().GetResult();File.WriteAllText(Path.Combine(root,"parent-result.json"),JsonConvert.SerializeObject(result,Formatting.Indented));
                if(mode=="prefixout" || mode=="prefixerr") {
                    string saved=result.EvidencePath+(mode=="prefixerr"?".stages.txt":"");
                    int limit=mode=="prefixerr"?65536:262144;char expected=mode=="prefixerr"?'Y':'X';
                    Check(File.Exists(saved) && File.ReadAllText(saved)==new string(expected,limit),"exact bounded original prefix survives rejected worker");
                    Check(File.ReadAllText(saved+".truncated")=="Character limit="+limit,"truncation is explicit and separate from raw prefix");
                    Check(result.Reply==null && result.Quarantined && result.ChildExited && File.Exists(Path.Combine(root,"provider.lease.dirty")),"retained prefix never becomes accepted result or clean release");
                } else if(mode=="normal") {
                    Check(result.Reply!=null && result.Outcome=="SourceFormatComplete" && result.ChildExited,"actual product worker/protocol/exit accepted");
                    Check(result.Reply.RawFrames.Contains("0000054381B90200D3") && result.Reply.Trace.Contains("NativeUnload=Succeeded"),"native raw bytes and release cross process");
                    Check(!File.Exists(Path.Combine(root,"provider.lease.dirty")) && J2534ConnectionOwnership.CurrentOwner==null,"validated exit clears durable lease");
                } else if(mode=="physicaldenied") {
                    Check(!result.Quarantined && result.Reply==null && result.Outcome=="WorkerRefused","physical worker denied before launch");
                    Check(!File.Exists(Path.Combine(root,"native.txt")) && !File.Exists(Path.Combine(root,"provider.lease.dirty")),"physical denial has no native operation or dirty marker");
                } else if(mode=="cooperative") {
                    Check(result.Outcome=="Cancelled" && result.Reply!=null && !result.Quarantined,"cooperative Stop waits verified child exit");
                    Check(!File.Exists(Path.Combine(root,"provider.lease.dirty")),"clean Stop clears durable marker");
                } else {
                    Check(result.Quarantined && result.Reply==null && result.ChildExited,"bad/hung child cannot publish accepted evidence");
                    Check(File.Exists(Path.Combine(root,"provider.lease.dirty")) && J2534ConnectionOwnership.CurrentOwner!=null,"bad child preserves dirty lease and owner");
                    var next=Supervisor("real",root).RunAsync(Request(dll),CancellationToken.None).GetAwaiter().GetResult();Check(next.Reply==null,"restart refused after unverified cleanup");
                }
            }
            Console.WriteLine("PASS "+mode+" NEW checks="+checks+"; no real TOPDON/vehicle");return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}

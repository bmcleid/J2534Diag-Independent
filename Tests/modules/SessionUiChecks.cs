using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using J2534Diag;

static class SessionUiChecks
{
    static int checks;
    static T Field<T>(object o,string name){return (T)o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(o);}
    static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;Console.WriteLine("PASS "+label);}
    static void Confirm(GmModuleReviewForm form){foreach(string n in new[]{"_single","_closed","_engineOff","_consent"})Field<CheckBox>(form,n).Checked=true;}
    static async Task Wait(Func<bool> ready){var watch=Stopwatch.StartNew();while(!ready()){if(watch.ElapsedMilliseconds>10000)throw new TimeoutException("UI transition timeout");await Task.Delay(10);}}
    static int Qualification(string dll,string root,bool remaining=false,bool injectFailure=false)
    {
        string module=GmModuleQualification.Module;
        string[] raw=module=="BCM"?new[]{"000005418147652919000000","0000054181000000FF000000"}:new[]{"0000054381B90200D3","0000054381000000F3"};
        int result=1;Environment.SetEnvironmentVariable("GM_MODULE_NATIVE_LOG",Path.Combine(root,"native.txt"));
        Environment.SetEnvironmentVariable("GM_MODULE_CASE","timeoutdata");
        if(!remaining) {
        using(var defaults=new GmModuleReviewForm()) {
            Check(GmModuleQualification.Enabled && !GmModuleReadSession.PhysicalQualified,"candidate has separate qualification scope, no physical acceptance claim");
            Check(Field<ComboBox>(defaults,"_module").Items.Cast<string>().SequenceEqual(new[]{module}) && !Field<Button>(defaults,"_start").Enabled,"standalone candidate exposes only selected module and starts unarmed");
        }
        var controller=new GmModuleSessionController(()=>GmModuleProvider.Fixture(dll,GmModuleWorker.FixtureSha256),root,true);
        using(var form=new GmModuleReviewForm(controller,()=>new GmModuleWorkerSupervisor(typeof(BuildIdentity).Assembly.Location,"--gm-module-worker",root,5000,200))) {
            form.Shown+=async (sender,e)=> {
                try {
                    if(injectFailure){File.WriteAllText(Path.Combine(root,"negative-ui-phase-injected.txt"),"expected qualification harness guard probe");throw new InvalidOperationException("EXPECTED injected UI phase failure");}
                    Field<Button>(form,"_review").PerformClick();Check(!File.Exists(Path.Combine(root,"native.txt")),"candidate static review invokes no native export");
                    Confirm(form);Field<Button>(form,"_start").PerformClick();await Wait(()=>form.WorkerActive);await Wait(()=>!form.WorkerActive);
                    var plan=controller.PlanPath;Check(File.Exists(plan+".outcome.json") && Field<TextBox>(form,"_detail").Text.Contains(raw[0]),"qualification-compiled product worker returns saved exact selected-module evidence");
                    var stored=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(plan+".outcome.json"));
                    var reply=stored["Reply"];
                    Check((string)stored["Outcome"]=="SourceFormatComplete" && (bool)stored["ChildExited"] && !(bool)stored["Quarantined"] && (string)reply["Cleanup"]=="Succeeded","partial-timeout result correlates with clean worker disposition");
                    Check(reply["RawFrames"].Select(x=>(string)x).SequenceEqual(raw),"packaged path retains both original-format response payloads");
                    Check(reply["Trace"].Any(x=>((string)x).Contains("NativeRead status=9 count=2 timeout=100")) && reply["Trace"].Count(x=>((string)x).StartsWith("NativeRX slot="))==2,"packaged partial-timeout path retains all slot metadata");
                    string requestHex=BitConverter.ToString(GmModuleRoute.Named(module).RequestFrame()).Replace("-","");
                    Check(reply["Trace"].Where(x=>((string)x).StartsWith("NativeWrite ")).Select(x=>(string)x).SequenceEqual(new[]{"NativeWrite status=0 count=1 frame="+requestHex}),"selected module exact request reaches sole native write");
                    Check(!File.Exists(Path.Combine(root,"provider.lease.dirty")),"validated fake completion clears only its own cleanup marker");
                    form.ExportReviewTo(Path.Combine(root,"qualification-review.txt"));
                    Check(File.ReadAllText(Path.Combine(root,"qualification-review.txt")).Contains("NativeRX slot=1 status=9 protocol=5 flags=0 tx=0"),"export preserves partial-batch metadata");
                    Check(File.ReadAllLines(Path.Combine(root,"native.txt")).Count(x=>x=="WRITE_ENTER")==1,"qualified candidate enters exactly one native fake write");
                    Check(!Field<Button>(form,"_start").Enabled && !Field<CheckBox>(form,"_consent").Checked,"qualification consumes UI review and consent");
                    using(var bmp=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));bmp.Save(Path.Combine(root,"qualification-ui.png"));}
                    result=0;form.Close();
                }catch(Exception error){Console.Error.WriteLine(error);result=1;form.Dispose();}
            };
            Application.Run(form);
        }
        if(result!=0)return result; // A later startup success must never mask an earlier UI failure.
        }
        using(var product=Process.Start(new ProcessStartInfo(typeof(BuildIdentity).Assembly.Location) {UseShellExecute=false})) {
            try {
                if(!product.WaitForInputIdle(10000))throw new Exception("Candidate startup timeout");
                var observed=Stopwatch.StartNew();string title="";
                while(observed.ElapsedMilliseconds<5000) {
                    product.Refresh();if(product.HasExited)break;title=product.MainWindowTitle;
                    if(product.MainWindowHandle!=IntPtr.Zero && title.StartsWith(module+" qualification"))break;
                    System.Threading.Thread.Sleep(20);
                }
                File.WriteAllText(Path.Combine(root,"startup-observation.txt"),"Product="+typeof(BuildIdentity).Assembly.Location+"\r\nTitle="+title+"\r\nElapsedMs="+observed.ElapsedMilliseconds);
                Check(title.StartsWith(module+" qualification"),"actual no-argument executable opens standalone qualification UI");
                product.CloseMainWindow();Check(product.WaitForExit(5000) && product.ExitCode==0,"standalone offline startup/Close needs no provider/device");
                result=0;
            } finally {if(!product.HasExited){product.CloseMainWindow();if(!product.WaitForExit(2000)){product.Kill();product.WaitForExit(2000);}}}
        }
        Console.WriteLine("Qualification UI checks="+checks+"; fake only");return result;
    }
    internal static int Run(string mode,string dll,string root)
    {
        int exit=1;Directory.CreateDirectory(root);Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        if(mode=="sessionqualificationnegative")return Qualification(dll,root,false,true);
        if(mode=="sessionqualificationremaining")return Qualification(dll,root,true);
        if(mode=="sessionqualification")return Qualification(dll,root);
        if(mode=="sessionunknown") {
            string marker=Path.Combine(root,"provider.lease.dirty");File.WriteAllText(marker,"retain unknown-exit evidence");
            var unknownController=new GmModuleSessionController(()=>GmModuleProvider.Fixture(dll,GmModuleWorker.FixtureSha256),root,true);
            using(var unknown=new GmModuleReviewForm(unknownController,()=>{throw new Exception("No worker may start");})) {
                unknown.Shown+=(sender,eventArgs)=> {
                    try {
                        // Inject only the otherwise OS-dependent unknown-exit UI state.
                        // No child/native call is made in this focused presentation gate.
                        typeof(GmModuleReviewForm).GetField("_workerUncertain",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(unknown,true);
                        typeof(GmModuleReviewForm).GetMethod("RefreshControls",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(unknown,null);
                        Check(Field<Button>(unknown,"_recovery").Enabled && !Field<Button>(unknown,"_start").Enabled && !Field<Button>(unknown,"_review").Enabled,"unknown exit allows inspection while session controls remain blocked");
                        Field<Button>(unknown,"_recovery").PerformClick();
                        Check(Field<TextBox>(unknown,"_detail").Text.Contains(root) && Field<TextBox>(unknown,"_detail").Text.Contains("BLOCKED"),"unknown-exit recovery shows preserved evidence location and block");
                        Check(File.ReadAllText(marker)=="retain unknown-exit evidence","inspection does not erase unknown-exit marker");
                        unknown.Close();Check(!unknown.IsDisposed && unknown.WorkerActive,"recovery inspection cannot unlock Close or claim worker exit");exit=0;
                    }catch(Exception error){Console.Error.WriteLine(error);exit=1;}
                    finally {unknown.Dispose();}
                };
                Application.Run(unknown);
            }
            Console.WriteLine("Unknown-exit recovery checks="+checks+"; injected state only; no process/native operation");return exit;
        }
        using(var production=new GmModuleReviewForm()) {
            Check(!Field<Button>(production,"_start").Enabled && Field<Button>(production,"_review").Enabled,"production defaults static review only; live start blocked");
            Check(Field<ComboBox>(production,"_module").Items.Cast<string>().SequenceEqual(new[]{"EBCM","BCM","AFL"}),"only three reviewed snapshot targets exposed");
        }
        Func<GmModuleProvider> capture=()=>GmModuleProvider.Fixture(dll,GmModuleWorker.FixtureSha256);
        var controller=new GmModuleSessionController(capture,root,true);
        string ready=Path.Combine(root,"ready");Environment.SetEnvironmentVariable("GM_STANDIN_READY",ready);
        Func<GmModuleWorkerSupervisor> factory=()=>new GmModuleWorkerSupervisor(mode=="sessionnormal"?typeof(BuildIdentity).Assembly.Location:Assembly.GetExecutingAssembly().Location,
            mode=="sessionnormal"?"--gm-module-worker":"--standin-hang",root,5000,200);
        using(var form=new GmModuleReviewForm(controller,factory)) {
            form.FormClosed+=(s,e)=> {
                try {
                    Check(!form.WorkerActive,"form closes after worker/controller disposition");
                    Check(controller.PlanPath!=null && File.Exists(controller.PlanPath+".outcome.json"),"controller outcome persisted before close");
                    if(mode=="sessionclose")Check(File.Exists(Path.Combine(root,"provider.lease.dirty")),"close preserves blocked cleanup evidence");
                }catch(Exception error){Console.Error.WriteLine(error);exit=1;}
            };
            form.Shown+=async (s,e)=> {
                try {
                    Field<Button>(form,"_review").PerformClick();
                    Check(Field<TextBox>(form,"_detail").Text.Contains(GmModuleWorker.FixtureSha256) && !File.Exists(Path.Combine(root,"native.txt")),"actual static-review control displays identity with no native call");
                    Confirm(form);Check(Field<Button>(form,"_start").Enabled,"fresh review and explicit confirmations enable one fixture session");
                    if(mode=="sessionnormal") {
                        typeof(GmModuleSessionController).GetField("_reviewed",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(controller,DateTime.UtcNow.AddMinutes(-2));
                        typeof(GmModuleReviewForm).GetMethod("RefreshControls",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,null);
                        Check(!Field<Button>(form,"_start").Enabled,"expired review disables actual Start control");
                        Field<Button>(form,"_review").PerformClick();Confirm(form);
                        Field<ComboBox>(form,"_module").SelectedItem="BCM";
                        Check(!Field<Button>(form,"_start").Enabled && !Field<CheckBox>(form,"_consent").Checked,"target change consumes review and clears consent");
                        Field<ComboBox>(form,"_module").SelectedItem="EBCM";Field<Button>(form,"_review").PerformClick();Confirm(form);
                    }
                    Field<Button>(form,"_start").PerformClick();await Wait(()=>form.WorkerActive);
                    Check(!Field<Button>(form,"_review").Enabled && !Field<Button>(form,"_start").Enabled && !Field<ComboBox>(form,"_module").Enabled && Field<Button>(form,"_stop").Enabled,"controls hold review/target/start while worker active");
                    Check(Field<Label>(form,"_state").Text.StartsWith("IN PROGRESS"),"actual session shows active status");
                    if(mode!="sessionnormal") {
                        await Wait(()=>File.Exists(ready));
                        if(mode=="sessionclose") {
                            form.Close();Check(!form.IsDisposed && form.WorkerActive,"Close waits for controller-owned session cancellation");exit=0;return;
                        }
                        Field<Button>(form,"_stop").PerformClick();
                    }
                    await Wait(()=>!form.WorkerActive);
                    Check(File.Exists(controller.PlanPath) && File.Exists(controller.PlanPath+".outcome.json"),"actual Start retains plan and outcome files");
                    Check(!Field<Button>(form,"_start").Enabled && !Field<CheckBox>(form,"_consent").Checked && !controller.HasFreshReview,"completion consumes review and all session consent");
                    Check(Field<Label>(form,"_state").Text.StartsWith("WORKER ENDED"),"ended status follows worker disposition");
                    if(mode=="sessionnormal") {
                        Check(Field<TextBox>(form,"_detail").Text.Contains("0000054381B90200D3") && Field<Button>(form,"_save").Enabled,"new controls deliver actual pinned-worker raw report");
                        form.ExportReviewTo(Path.Combine(root,"session-review.txt"));
                        using(var bmp=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));bmp.Save(Path.Combine(root,"session-ui.png"));}
                    } else {
                        Field<Button>(form,"_recovery").PerformClick();
                        Check(File.Exists(Path.Combine(root,"provider.lease.dirty")) && Field<TextBox>(form,"_detail").Text.Contains("BLOCKED"),"recovery control inspects without clearing marker");
                        Field<Button>(form,"_review").PerformClick();Confirm(form);
                        Check(!Field<Button>(form,"_start").Enabled && Field<TextBox>(form,"_detail").Text.Contains("refused"),"blocked cleanup cannot be rearmed by reviewing again");
                    }
                    exit=0;form.Close();
                } catch(Exception error){Console.Error.WriteLine(error);exit=1;form.Dispose();}
            };
            Application.Run(form);
        }
        Console.WriteLine("Session UI checks="+checks+"; no real provider or vehicle");return exit;
    }
}

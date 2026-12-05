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
    internal static int Run(string mode,string dll,string root)
    {
        int exit=1;Directory.CreateDirectory(root);Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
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

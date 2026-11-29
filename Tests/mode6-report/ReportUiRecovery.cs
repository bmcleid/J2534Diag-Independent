using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using J2534Diag;
public static class ReportUiRecovery
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Get(object obj,string field)=>obj.GetType().GetField(field,Flags).GetValue(obj);
    static void Set(object obj,string field,object value)=>obj.GetType().GetField(field,Flags).SetValue(obj,value);
    static object Call(object obj,string method,params object[] args)=>obj.GetType().GetMethod(method,Flags).Invoke(obj,args);
    static int checks;
    static void Check(bool value,string text){checks++;if(!value)throw new Exception(text);Console.WriteLine("PASS "+text);}
    public static int Run(string directory)
    {
        Application.EnableVisualStyles();Control.CheckForIllegalCrossThreadCalls=true;
        // Setup only: prior43 model and16 UI successes reused. No model suite rerun.
        var fixture=Mode6ReportTests.Fixture();string sample=Path.Combine(directory,"Example-Synthetic-Mode06.mode6.json");Mode6ReportFile.Write(sample,fixture.CaptureReport());
        File.WriteAllBytes(Path.Combine(directory,"invalid-utf8.json"),new byte[]{255,254,255});
        using(var main=new MainForm())
        {
            main.Show();Application.DoEvents();var manager=(J2534Manager)Get(main,"j2534Manager");Check(manager.Devices.Count==0,"Provider inventory empty for scoped recovery");
            var misfire=(MisfireForm)Get(main,"misfireForm");Set(misfire,"_mode6Session",fixture);
            using(var review=new Mode6ReportReviewForm())
            {
                review.Show(main);Application.DoEvents();Call(review,"LoadReport",sample);
                var grid=(DataGridView)Get(review,"_grid");var details=(TextBox)Get(review,"_detail");
                int result=grid.Rows.Cast<DataGridViewRow>().First(r=>Convert.ToString(r.Cells["Event"].Value)=="Result" && Convert.ToString(r.Cells["Raw value"].Value)=="0").Index;
                grid.CurrentCell=grid.Rows[result].Cells[0];Application.DoEvents();
                Check(details.Text.Contains("46A2") && details.Text.Contains("Source record "+grid.Rows[result].Cells[0].Value),"Result selection immediately exposes matching raw payload");
                grid.CurrentCell=grid.Rows[0].Cells[0];Application.DoEvents();Check(details.Text.Contains("Source record 1") && !details.Text.Contains("46A2"),"Selection back to first request clears prior result detail");
                var find=(TextBox)Get(review,"_find");find.Text="nomatch-recovery";Application.DoEvents();Check(grid.Rows.Count==0 && details.Text=="","Current-cell change on empty filter clears details");
                find.Clear();Application.DoEvents();grid.CurrentCell=grid.Rows[result].Cells[0];Application.DoEvents();
                int count=grid.Rows.Count;string provenance=((TextBox)Get(review,"_provenance")).Text;
                bool rejected=false;try{Call(review,"LoadReport",Path.Combine(directory,"invalid-utf8.json"));}catch(TargetInvocationException){rejected=true;}
                Check(rejected && grid.Rows.Count==count && ((TextBox)Get(review,"_provenance")).Text==provenance && details.Text.Contains("46A2"),"Failed replacement retains loaded records, selection and provenance");
                using(var image=new Bitmap(review.Width,review.Height)){review.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));image.Save(Path.Combine(directory,"r32-saved-mode6-review.png"));}
                review.Close();Application.DoEvents();
            }
            var scalar=(SavedSessionReviewForm)Get(main,"_savedSessionReview");Call(scalar,"LoadReport",Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Example-Synthetic-Session.csv"));
            Check(((DataGridView)Get(scalar,"_grid")).Rows.Count==23,"Accepted-format scalar CSV remains compatible");
            int disconnects=0;Set(main,"_disconnectForClose",new Action(()=>disconnects++));Set(misfire,"_confirmMode6",new Func<DialogResult>(()=>DialogResult.Cancel));
            main.Close();Application.DoEvents();Check(!main.IsDisposed && disconnects==0,"Actual Close Cancel retains app/report before disconnect");
            Set(misfire,"_confirmMode6",new Func<DialogResult>(()=>DialogResult.Yes));Set(misfire,"_chooseMode6Path",new Func<string>(()=>null));
            main.Close();Application.DoEvents();Check(!main.IsDisposed && disconnects==0,"Close destination cancellation keeps connection path untouched");
            Set(misfire,"_chooseMode6Path",new Func<string>(()=>"synthetic"));Set(misfire,"_writeMode6",new Action<string,Mode6ReportDocument>((p,d)=>{throw new IOException("synthetic close save failure");}));
            main.Close();Application.DoEvents();Check(!main.IsDisposed && disconnects==0,"Close save failure retains report/app before disconnect");
            Check(manager.Api==null && manager.Device==null && manager.Channel==null && manager.NativeSession==null,"Provider handles remain zero");
            Set(misfire,"_confirmMode6",new Func<DialogResult>(()=>DialogResult.No));main.Close();Application.DoEvents();Check(main.IsDisposed,"Explicit discard permits clean offline close");
        }
        Console.WriteLine("PASS R32 scoped detail/remaining UI checks="+checks+"; reused43model+16priorUI; physical=False; providerHandles=0");return 0;
    }
}

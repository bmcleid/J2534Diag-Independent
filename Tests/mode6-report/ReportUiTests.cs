using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using J2534Diag;

public static class ReportUiTests
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Get(object obj,string field)=>obj.GetType().GetField(field,Flags).GetValue(obj);
    static void Set(object obj,string field,object value)=>obj.GetType().GetField(field,Flags).SetValue(obj,value);
    static object Call(object obj,string method,params object[] args)=>obj.GetType().GetMethod(method,Flags).Invoke(obj,args);
    static void Check(bool value,string text){Mode6ReportTests.Check(value,text);Console.WriteLine("PASS "+text);}
    static void SaveImage(Form form,string path){using(var image=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));image.Save(path);}}
    [STAThread] public static int Main(string[] args)
    {
        try
        {
            if(args.Length>1 && args[1]=="--resume-detail")return ReportUiRecovery.Run(args[0]);
            string directory=args[0];var sample=Mode6ReportTests.Run(directory);Application.EnableVisualStyles();Control.CheckForIllegalCrossThreadCalls=true;
            using(var main=new MainForm())
            {
                main.Show();Application.DoEvents();main.Size=new Size(1100,740);
                var manager=(J2534Manager)Get(main,"j2534Manager");Check(manager.Devices.Count==0,"Provider inventory empty");
                var misfire=(MisfireForm)Get(main,"misfireForm");var tabs=(TabControl)Get(main,"tabControl1");tabs.SelectedTab=tabs.TabPages["tabMisfireMonitor"];Application.DoEvents();
                var session=Mode6ReportTests.Fixture();Set(misfire,"_mode6Session",session);
                Set(misfire,"_confirmMode6",new Func<DialogResult>(()=>DialogResult.Cancel));
                Check(!(bool)Call(misfire,"ConfirmMode6ReportBeforeClose"),"Cancel retains unexported session");
                int writes=0;Set(misfire,"_chooseMode6Path",new Func<string>(()=>null));
                Set(misfire,"_writeMode6",new Action<string,Mode6ReportDocument>((p,d)=>writes++));
                var export=(Button)Get(misfire,"_exportMode6");export.PerformClick();Application.DoEvents();
                Check(writes==0 && (long)Get(misfire,"_savedMode6Revision")==0,"Destination cancellation writes nothing and retains unsaved evidence");
                Set(misfire,"_chooseMode6Path",new Func<string>(()=>Path.Combine(directory,"production-export.mode6.json")));
                Set(misfire,"_writeMode6",new Action<string,Mode6ReportDocument>((p,d)=>{throw new IOException("synthetic disk failure");}));
                Check(!(bool)Call(misfire,"ExportMode6Report") && ((Label)Get(misfire,"_status")).Text.Contains("evidence retained"),"Save failure visible and session retained");
                Check(ReferenceEquals(Get(misfire,"_mode6Session"),session) && (long)Get(misfire,"_savedMode6Revision")==0,"Failed export does not replace session or mark saved");
                Set(misfire,"_writeMode6",new Action<string,Mode6ReportDocument>(Mode6ReportFile.Write));export.PerformClick();Application.DoEvents();
                Check(Mode6ReportFile.Read(Path.Combine(directory,"production-export.mode6.json")).Document.Rows.Any(r=>r.Event=="Result" && r.RawValue==0),"Production button writes reopenable measured zero");
                Check((bool)Call(misfire,"ConfirmMode6ReportBeforeClose"),"Successful snapshot marks its revision exported");
                Set(misfire,"_writeMode6",new Action<string,Mode6ReportDocument>((p,d)=>{Mode6ReportFile.Write(p,d);session.Accept(0x7E8,new byte[]{0x46});}));
                export.PerformClick();Application.DoEvents();
                Check(!(bool)Call(misfire,"ConfirmMode6ReportBeforeClose"),"Updates arriving during save remain unexported");
                var open=(Button)Get(misfire,"_openMode6");var grid=(FlowLayoutPanel)Get(misfire,"flpMisfires");var bar=(FlowLayoutPanel)open.Parent;
                Check(open.Visible && export.Visible && bar.Bottom<=grid.Top,"New export/open controls visible above cards");
                main.Size=new Size(760,650);Application.DoEvents();Check(open.Visible && export.Visible && open.Right<=bar.ClientSize.Width && export.Right<=bar.ClientSize.Width && bar.Bottom<=grid.Top,"New toolbar wraps at narrow width");
                main.Size=new Size(1100,740);Application.DoEvents();SaveImage(main,Path.Combine(directory,"r32-export-controls.png"));
                // Real offline dialog is opened through the production button; a UI timer closes it without user input.
                bool dialogOpened=false;using(var timer=new System.Windows.Forms.Timer{Interval=100})
                {timer.Tick+=(sender,e)=>{foreach(Form child in Application.OpenForms.Cast<Form>().ToArray())if(child is Mode6ReportReviewForm){dialogOpened=true;child.Close();timer.Stop();}};timer.Start();open.PerformClick();}
                Check(dialogOpened,"Production Open button launches independent offline viewer");
                using(var review=new Mode6ReportReviewForm())
                {
                    review.Show(main);Application.DoEvents();Call(review,"LoadReport",Path.Combine(directory,"Example-Synthetic-Mode06.mode6.json"));
                    var rows=(DataGridView)Get(review,"_grid");var source=(ComboBox)Get(review,"_sources");var monitors=(ComboBox)Get(review,"_monitors");var find=(TextBox)Get(review,"_find");
                    Check(rows.Rows.Count==sample.Rows.Count && ((Label)Get(review,"_status")).Text.Contains("No ECU requests"),"Offline viewer opens all records in original order");
                    Check(((TextBox)Get(review,"_provenance")).Text.Contains("File SHA-256:") && ((TextBox)Get(review,"_provenance")).Text.Contains("not authenticated"),"Offline file provenance and identity limits visible");
                    source.SelectedItem="0x7E9";monitors.SelectedItem="0xA2";Application.DoEvents();
                    Check(rows.Rows.Count==2 && rows.Rows.Cast<DataGridViewRow>().All(r=>Convert.ToString(r.Cells["Source"].Value)=="0x7E9"),"Combined responder/monitor filter preserves source isolation");
                    find.Text="notadvertised";Application.DoEvents();Check(rows.Rows.Count==1 && Convert.ToString(rows.Rows[0].Cells["Event"].Value)=="Support","Search filters support state case-insensitively");
                    find.Text="no match 123";Application.DoEvents();Check(rows.Rows.Count==0 && ((TextBox)Get(review,"_detail")).Text=="","Empty match clears selected detail");
                    source.SelectedIndex=0;monitors.SelectedIndex=0;find.Text="";Application.DoEvents();
                    int resultIndex=rows.Rows.Cast<DataGridViewRow>().First(r=>Convert.ToString(r.Cells["Event"].Value)=="Result" && Convert.ToString(r.Cells["Raw value"].Value)=="0").Index;
                    rows.CurrentCell=rows.Rows[resultIndex].Cells[0];Application.DoEvents();
                    Check(((TextBox)Get(review,"_detail")).Text.Contains("460A") || ((TextBox)Get(review,"_detail")).Text.Contains("46A2"),"Selected record exposes original raw payload");
                    int count=rows.Rows.Count;string before=((TextBox)Get(review,"_provenance")).Text;
                    bool rejected=false;try{Call(review,"LoadReport",Path.Combine(directory,"invalid-utf8.json"));}catch(TargetInvocationException){rejected=true;}
                    Check(rejected && rows.Rows.Count==count && ((TextBox)Get(review,"_provenance")).Text==before,"Failed replacement retains loaded evidence and provenance");
                    SaveImage(review,Path.Combine(directory,"r32-saved-mode6-review.png"));review.Close();Application.DoEvents();
                }
                // Minimal compatibility: original scalar fixture opens in unchanged viewer; no old acceptance suite rerun.
                var scalar=(SavedSessionReviewForm)Get(main,"_savedSessionReview");Call(scalar,"LoadReport",Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Example-Synthetic-Session.csv"));
                Check(((DataGridView)Get(scalar,"_grid")).Rows.Count==23,"Existing scalar CSV viewer still opens accepted-format example");
                // Exercise actual MainForm close decision before disconnect, with injected no-hardware close action.
                int disconnects=0;Set(main,"_disconnectForClose",new Action(()=>disconnects++));
                Set(misfire,"_confirmMode6",new Func<DialogResult>(()=>DialogResult.Cancel));main.Close();Application.DoEvents();
                Check(!main.IsDisposed && disconnects==0,"Close Cancel retains application/report before disconnect");
                Set(misfire,"_confirmMode6",new Func<DialogResult>(()=>DialogResult.Yes));Set(misfire,"_chooseMode6Path",new Func<string>(()=>null));main.Close();Application.DoEvents();
                Check(!main.IsDisposed && disconnects==0,"Close save-destination Cancel retains connection path");
                Set(misfire,"_chooseMode6Path",new Func<string>(()=>"synthetic"));Set(misfire,"_writeMode6",new Action<string,Mode6ReportDocument>((p,d)=>{throw new IOException("synthetic close save failure");}));main.Close();Application.DoEvents();
                Check(!main.IsDisposed && disconnects==0,"Close save failure preserves app/report before disconnect");
                Check(manager.Api==null && manager.Device==null && manager.Channel==null && manager.NativeSession==null,"Zero provider handles after export/review/close-cancel paths");
                Set(misfire,"_confirmMode6",new Func<DialogResult>(()=>DialogResult.No));main.Close();Application.DoEvents();Check(main.IsDisposed,"Explicit discard permits clean offline close");
            }
            Console.WriteLine("PASS R32 focused report checks="+Mode6ReportTests.Checks+"; physical=False; providerHandles=0");return 0;
        }
        catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}

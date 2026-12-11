using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using J2534Diag;

static class ModuleUiTests
{
    static int checks,exit=1;
    static void Check(bool condition,string name) {if(!condition)throw new Exception(name);checks++;Console.WriteLine("PASS "+name);}
    static object Call(object target,string method,params object[] args) {return target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,args);}
    static T Field<T>(object target,string name) {return (T)target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);}
    [STAThread] static int Main(string[] args)
    {
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        using(var host=new Form {Text="Offline module evidence qualification",ClientSize=new Size(1040,700)})
        using(var review=new GmModuleReviewForm {TopLevel=false,FormBorderStyle=FormBorderStyle.None,Dock=DockStyle.Fill}) {
            host.Controls.Add(review);review.Show();
            host.Shown+=(s,e)=>host.BeginInvoke(new Action(()=> {
                try {
                    string evidence=Path.GetFullPath(args[0]);string output=Path.GetFullPath(args[1]);Directory.CreateDirectory(output);
                    var detail=Field<TextBox>(review,"_detail");var save=Field<Button>(review,"_save");
                    Check(!save.Enabled && detail.Text=="","initial empty review cannot export");
                    var bar=review.Controls.OfType<FlowLayoutPanel>().Single();
                    var physical=bar.Controls.OfType<Button>().Single(b=>b.Text.StartsWith("Live module"));
                    Check(!physical.Enabled,"physical module control disabled");
                    foreach(string module in new[]{"BCM","EBCM","AFL","Parking-brake"}) {
                        Call(review,"LoadEvidence",Path.Combine(evidence,module+".module.txt"));
                        Check(save.Enabled && detail.ReadOnly && detail.Text.Contains("SourceFormatComplete"),module+" opens in real WinForms review");
                    }
                    string source=Path.Combine(evidence,"EBCM.module.txt");Call(review,"LoadEvidence",source);
                    Check(detail.Text.Contains("B3902-00") && detail.Text.Contains("raw status=0xD3") && detail.Text.Contains("claim"),"EBCM raw DTC and provenance visible");
                    string exported=Path.Combine(output,"EBCM-review.txt");Call(review,"ExportReviewTo",exported);
                    Check(File.ReadAllText(exported)==detail.Text.Replace("\r\n","\n").Replace("\n",Environment.NewLine),"actual review export equals displayed report");
                    bool denied=false;try {Call(review,"ExportReviewTo",source);}catch(TargetInvocationException ex) {denied=ex.InnerException is IOException;}
                    Check(denied,"source overwrite refused");
                    string invalid=Path.Combine(output,"bad.module.txt");File.WriteAllText(invalid,"invalid");
                    try {Call(review,"LoadEvidence",invalid);}catch(TargetInvocationException ex) {if(!(ex.InnerException is InvalidDataException))throw;}
                    Check(!save.Enabled && detail.Text=="","failed load clears old evidence and export");
                    Call(review,"LoadEvidence",source);Check(save.Enabled && detail.Text.Contains("B3902-00"),"valid evidence reload after rejection");
                    Check(physical.Bounds.Right<=bar.ClientSize.Width,"disabled physical control within review bar");
                    using(var bitmap=new Bitmap(host.Width,host.Height)) {host.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(output,"module-review.png"));}
                    Console.WriteLine("PASS TOTAL "+checks+" actual WinForms checks; no J2534 manager/provider/device constructed");exit=0;
                } catch(Exception error) {Console.Error.WriteLine(error);}
                finally {host.Close();}
            }));
            Application.Run(host);
        }
        return exit;
    }
}

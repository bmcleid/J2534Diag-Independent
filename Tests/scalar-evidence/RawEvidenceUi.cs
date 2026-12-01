using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using J2534Diag;

public static class RawEvidenceUi
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Get(object obj,string field) { return obj.GetType().GetField(field,Flags).GetValue(obj); }
    static void Set(object obj,string field,object value) { obj.GetType().GetField(field,Flags).SetValue(obj,value); }
    static object Call(object obj,string name,params object[] args) { return obj.GetType().GetMethod(name,Flags|BindingFlags.Public).Invoke(obj,args); }
    static int checks;
    static void Check(bool value,string message) { checks++; if(!value)throw new Exception(message); }
    static byte[] Reply(byte pid,int raw)
    {
        var f=new byte[12];f[2]=7;f[3]=0xE8;f[4]=(byte)(pid==0x0C?4:3);f[5]=0x41;f[6]=pid;
        f[7]=(byte)(pid==0x0C?raw>>8:raw);if(pid==0x0C)f[8]=(byte)raw;f[11]=0xBB;return f;
    }
    [STAThread] public static int Main(string[] args)
    {
        try
        {
            if(args.Length==1)RawEvidenceModels.Run(args[0]);
            Application.EnableVisualStyles();Control.CheckForIllegalCrossThreadCalls=true;
            using(var main=new MainForm())
            {
                main.Show();Application.DoEvents();var manager=(J2534Manager)Get(main,"j2534Manager");
                Check(manager.Devices.Count==0,"No registered provider");
                var tabs=(TabControl)Get(main,"tabControl1");tabs.SelectedTab=tabs.TabPages["tabFuelTrim"];Application.DoEvents();
                var form=(FuelTrimForm)Get(main,"fuelTrimForm");((System.Windows.Forms.Timer)Get(form,"_freshnessTimer")).Stop();
                var report=(FuelTrimSessionReport)Get(form,"_sessionReport");report.Begin("offline synthetic queue evidence","",DateTime.UtcNow);
                long now=Stopwatch.Frequency*10;Set(form,"_timestamp",new Func<long>(()=>now));
                using(var cancellation=new CancellationTokenSource())
                {
                    Check(manager.ReceiveGate.TryAcquire("FUEL_TRIM"),"Logical ownership only");
                    Set(form,"_cts",cancellation);Set(form,"_ownsReceiveChannel",true);Set(form,"_displayGeneration",1);
                    foreach(byte pid in new byte[]{0x0C,6,7,8,9,0x11})
                    {
                        var frame=Reply(pid,pid==0x0C?2846:pid==0x11?54:131);
                        string hex=BitConverter.ToString(frame).Replace("-","");
                        Call(form,"QueueScalarSample",frame,0u,1);Array.Clear(frame,0,frame.Length);
                        Call(form,"FlushScalarSamples");Application.DoEvents();
                        string path=Path.Combine(args[0],"raw-ui.csv");Call(form,"ExportSessionTo",path);
                        var row=SavedSessionReport.Read(path).Rows.Last(r=>r.Cell(2)=="Observation");
                        Check(row.Cell(8)==pid.ToString("X2") && row.Cell(15).Contains("RawFrameHex="+hex+";RxStatus=0x00000000;"),"Production queue preserves original PID"+pid.ToString("X2"));
                    }
                    Call(form,"QueueScalarSample",Reply(6,128),0u,1);Call(form,"QueueScalarSample",Reply(6,144),0u,1);
                    Call(form,"FlushScalarSamples");Application.DoEvents();
                    Call(form,"ExportSessionTo",Path.Combine(args[0],"raw-ui.csv"));
                    var last=SavedSessionReport.Read(Path.Combine(args[0],"raw-ui.csv")).Rows.Last(r=>r.Cell(2)=="Observation");
                    Check(last.Cell(11)=="12.5" && last.Cell(15).Contains("RawFrameHex="+BitConverter.ToString(Reply(6,144)).Replace("-","")+";"),"Coalescing retains matching latest bytes/value");
                    Check(report.Counter(FuelTrimEvidenceCounter.CoalescedBeforeAcceptance)==1,"Coalesced earlier frame accounted");
                    Call(form,"QueueScalarSample",Reply(7,129),0u,1);Set(form,"_displayGeneration",2);
                    Call(form,"FlushScalarSamples");Application.DoEvents();
                    Check(report.AcceptedObservations==7,"Retired generation has no exported raw observation");
                    Call(form,"QueueScalarSample",Reply(0x0C,4000),0u,2);now+=Stopwatch.Frequency*3;
                    Call(form,"FlushScalarSamples");Application.DoEvents();form.StopListening();
                    Call(form,"ExportSessionTo",Path.Combine(args[0],"raw-ui.csv"));
                    var doc=SavedSessionReport.Read(Path.Combine(args[0],"raw-ui.csv"));
                    Check(doc.ObservationRows==8 && doc.Rows.Last(r=>r.Cell(2)=="Observation").Cell(12)=="Stale","Delayed observation retains raw evidence with stale state");
                    Check(doc.Rows.Where(r=>r.Cell(2)=="State").All(r=>r.Cell(11)=="" && !r.Cell(15).Contains("RawFrameHex=")),"State rows never invent response bytes or values");
                    Set(form,"_chooseUnsavedReportAction",new Func<DialogResult>(()=>DialogResult.No));
                }
                Check(manager.ReceiveGate.CurrentOwner==null && manager.Api==null && manager.Device==null && manager.Channel==null && manager.NativeSession==null,"No provider handles; logical ownership released");
                main.Close();Application.DoEvents();
            }
            Console.WriteLine("PASS raw evidence UI checks="+checks+"; providerHandles=0; physical=False");return 0;
        }
        catch(Exception error) { Console.Error.WriteLine(error);return 1; }
    }
}

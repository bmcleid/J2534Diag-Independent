using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using J2534Diag;
public static class SustainedUi
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Get(object obj,string field)=>obj.GetType().GetField(field,Flags).GetValue(obj);
    static void Set(object obj,string field,object value)=>obj.GetType().GetField(field,Flags).SetValue(obj,value);
    static object Call(object obj,string method,params object[] args)=>obj.GetType().GetMethod(method,Flags|BindingFlags.Public).Invoke(obj,args);
    static void Check(bool value,string text){ScalarModels.Check(value,text);Console.WriteLine("PASS "+text);}
    static readonly byte[] Pids={0x0C,6,7,8,9,0x11};
    static byte[] Reply(uint source,byte pid,int raw)
    {var f=new byte[12];f[2]=(byte)(source>>8);f[3]=(byte)source;f[4]=(byte)(pid==0x0C?4:3);f[5]=0x41;f[6]=pid;if(pid==0x0C){f[7]=(byte)(raw>>8);f[8]=(byte)raw;}else f[7]=(byte)raw;return f;}
    static string Key(long ticks,string source,byte pid)=>ticks+"|"+source+"|"+pid.ToString("X2");
    static void ClearCharts(FuelTrimForm form){Set(form,"trimGridBank1",new double?[10,10]);Set(form,"trimGridBank2",new double?[10,10]);}
    static bool Empty(double?[,] grid)=>grid.Cast<double?>().All(v=>!v.HasValue);
    [STAThread] public static int Main(string[] args)
    {
        try
        {
            ScalarModels.Run();Application.EnableVisualStyles();Control.CheckForIllegalCrossThreadCalls=true;string directory=args[0];Directory.CreateDirectory(directory);
            using(var main=new MainForm())
            {
                main.Show();Application.DoEvents();main.Size=new Size(1100,740);var manager=(J2534Manager)Get(main,"j2534Manager");Check(manager.Devices.Count==0,"Zero registered providers");
                var tabs=(TabControl)Get(main,"tabControl1");tabs.SelectedTab=tabs.TabPages["tabFuelTrim"];Application.DoEvents();var form=(FuelTrimForm)Get(main,"fuelTrimForm");
                ((System.Windows.Forms.Timer)Get(form,"_freshnessTimer")).Stop();long now=Stopwatch.Frequency*10;Set(form,"_timestamp",new Func<long>(()=>now));
                var report=(FuelTrimSessionReport)Get(form,"_sessionReport");report.Begin("offline sustained fixture; synthetic logical time","",DateTime.UtcNow);
                var samples=(FuelTrimSampleState)Get(form,"_samples");var cards=(ConcurrentDictionary<byte,PidDisplayControl>)Get(form,"_pidControls");
                var source=(ComboBox)Get(form,"_responseSource");var definitions=(List<ObdPid>)Get(form,"ObdPids");
                var expected=new Dictionary<string,double>();int coalesced=0;
                using(var cancellation=new CancellationTokenSource())
                {
                    Check(manager.ReceiveGate.TryAcquire("FUEL_TRIM"),"Acquire logical reader ownership without channel");Set(form,"_cts",cancellation);Set(form,"_ownsReceiveChannel",true);Set(form,"_displayGeneration",1);
                    for(int cycle=0;cycle<600;cycle++)
                    {
                        now=Stopwatch.Frequency*10+cycle*(Stopwatch.Frequency/2);
                        foreach(uint id in new uint[]{0x7E8,0x7E9})foreach(byte pid in Pids)
                        {
                            int raw=pid==0x0C?4*(1000+cycle%6*500):pid==0x11?(id==0x7E8?51:102):pid==6?(id==0x7E8?128+cycle%4*4:192):pid==7?132:pid==8?120:124;
                            Call(form,"QueueScalarSample",Reply(id,pid,raw),0u,1);
                            double value=pid==0x0C?1000+cycle%6*500:pid==0x11?(id==0x7E8?20:40):pid==6?(id==0x7E8?cycle%4*3.125:50):pid==7?3.125:pid==8?-6.25:-3.125;
                            expected[Key(now,"0x"+id.ToString("X3")+" / Mode01",pid)]=value;
                        }
                        if(cycle%60==0)
                        {
                            for(int k=1;k<=3;k++)Call(form,"QueueScalarSample",Reply(0x7E8,6,128+k),0u,1);
                            expected[Key(now,"0x7E8 / Mode01",6)]=2.34375;coalesced+=3;
                        }
                        Call(form,"FlushScalarSamples");Application.DoEvents();
                        if(cycle%100==99)
                        {
                            Check(cards[0x0C].ValueText==(1000+cycle%6*500).ToString(CultureInfo.InvariantCulture),"Sustained selected-source RPM cycle"+cycle);
                            double t,r,total;Check(samples.Snapshot("0x7E9 / Mode01",now).TryBank(1,out t,out r,out total)&&total==53.125,"Independent other-responder bank total cycle"+cycle);
                        }
                    }
                    Check(report.AcceptedObservations==7200 && report.Counter(FuelTrimEvidenceCounter.CoalescedBeforeAcceptance)==coalesced && coalesced==30,"7200 accepted observations/30 coalesced across five logical minutes");
                    Check(report.Counter(FuelTrimEvidenceCounter.EligibleScalarFrames)==7230 && report.Counter(FuelTrimEvidenceCounter.QueueCapacityDiscarded)==0,"Sustained eligibility/coalescing counters reconcile");
                    string file=Path.Combine(directory,"sustained.csv");Call(form,"ExportSessionTo",file);var document=SavedSessionReport.Read(file);var observations=document.Rows.Where(r=>r.Cell(2)=="Observation").ToArray();
                    Check(observations.Length==expected.Count && observations.Length==7200,"CSV retains each accepted source/PID observation once");
                    foreach(var row in observations)
                    {
                        long ticks=long.Parse(row.Cell(14),CultureInfo.InvariantCulture);byte pid=byte.Parse(row.Cell(8),NumberStyles.HexNumber,CultureInfo.InvariantCulture);double value=double.Parse(row.Cell(11),CultureInfo.InvariantCulture);
                        if(!expected.TryGetValue(Key(ticks,row.Cell(7),pid),out double wanted)||value!=wanted||row.Cell(12)!="Fresh"||row.Cell(13)!="0")throw new Exception("CSV mismatched source/value/arrival/freshness at "+row.SourceRecord);
                    }
                    Check(true,"All7200 CSV values, sources, arrival ticks and freshness match independent fixture");
                    Check(document.Rows.Where(r=>r.Cell(2)=="PidSummary").All(r=>r.Cell(15).Contains("AcceptedObservations=1200;")),"Six lifetime PID summaries match1200 each");
                    double latest=12.5;Check(((double?[,])Get(form,"trimGridBank1"))[2,7]==latest,"Backing chart retains exact selected-source trim sum");
                    // All six enabled prerequisites; disabling one must block only dependent NEW history.
                    foreach(byte disabled in Pids)
                    {
                        foreach(var d in definitions)d.Enabled=true;foreach(byte pid in Pids)samples.Update("0x7E8 / Mode01",pid,pid==0x0C?1000:pid==0x11?20:1,now);
                        cards[disabled].IsEnabled=false;ClearCharts(form);Call(form,"RefreshFuelDisplay",true);
                        bool one=((double?[,])Get(form,"trimGridBank1"))[2,2].HasValue,two=((double?[,])Get(form,"trimGridBank2"))[2,2].HasValue;
                        Check(cards[disabled].ValueText=="Disabled" && one==(disabled==8||disabled==9) && two==(disabled==6||disabled==7),"Disabled prerequisite blocks dependent history PID"+disabled.ToString("X2"));
                        cards[disabled].IsEnabled=true;
                    }
                    // Delayed UI acceptance: same queue decoder, independent host arrival/acceptance times.
                    foreach(var d in definitions)d.Enabled=true;ClearCharts(form);now+=Stopwatch.Frequency*3;Call(form,"QueueScalarSample",Reply(0x7E8,0x0C,4000),0u,1);
                    now+=Stopwatch.Frequency*2+1;Call(form,"FlushScalarSamples");Application.DoEvents();
                    Check(cards[0x0C].ValueText=="Unknown / stale" && Empty((double?[,])Get(form,"trimGridBank1")),"Delayed queue acceptance remains stale and creates no chart point");
                    string delayed=Path.Combine(directory,"delayed.csv");Call(form,"ExportSessionTo",delayed);var delayedDoc=SavedSessionReport.Read(delayed);
                    Check(delayedDoc.Rows.Last(r=>r.Cell(2)=="Observation").Cell(12)=="Stale","CSV marks delayed accepted observation stale");
                    // One source loses a trim while healthy channels continue; a new chart point must not use stale bank data.
                    foreach(byte pid in Pids)Call(form,"QueueScalarSample",Reply(0x7E8,pid,pid==0x0C?4000:pid==0x11?51:128),0u,1);
                    Call(form,"FlushScalarSamples");Application.DoEvents();long fresh=now;ClearCharts(form);
                    now=fresh+Stopwatch.Frequency*2;Call(form,"RefreshFuelDisplay",true);Check(((double?[,])Get(form,"trimGridBank1"))[2,2]==0,"Exact two-second boundary includes genuine zero");
                    ClearCharts(form);now++;Call(form,"QueueScalarSample",Reply(0x7E8,0x0C,6000),0u,1);Call(form,"FlushScalarSamples");Application.DoEvents();
                    Check(cards[0x0C].ValueText=="1500" && cards[6].ValueText=="Unknown / stale" && Empty((double?[,])Get(form,"trimGridBank1")),"Healthy RPM survives while missing trim prevents new chart data");
                    report.Refresh(now,DateTime.UtcNow);string partial=Path.Combine(directory,"partial.csv");Call(form,"ExportSessionTo",partial);
                    Check(SavedSessionReport.Read(partial).Rows.Any(r=>r.Cell(2)=="State" && r.Cell(8)=="06" && r.Cell(12)=="Stale"),"Partial-loss stale transition preserved in CSV");
                    // Existing generation guard with new sustained backlog, rather than the old standalone restart suite.
                    long count=report.AcceptedObservations;Call(form,"QueueScalarSample",Reply(0x7E8,6,140),0u,1);Set(form,"_displayGeneration",2);Call(form,"FlushScalarSamples");Application.DoEvents();
                    Check(report.AcceptedObservations==count && report.Counter(FuelTrimEvidenceCounter.InactiveOrGenerationDiscarded)>0,"Retired queued sample excluded after sustained session generation changes");
                    Call(form,"QueueScalarSample",Reply(0x7E8,6,144),0u,2);Call(form,"FlushScalarSamples");Application.DoEvents();Check(cards[6].ValueText=="12.5","Fresh generation resumes correct source/value");
                    source.SelectedItem="0x7E9 / Mode01";Call(form,"RefreshFuelDisplay",false);Check(cards[6].ValueText=="Unknown / stale","Source switch cannot revive other responder's expired cached readings");source.SelectedItem="0x7E8 / Mode01";
                    using(var image=new Bitmap(main.Width,main.Height)){main.DrawToBitmap(image,new Rectangle(Point.Empty,image.Size));image.Save(Path.Combine(directory,"r33-sustained-reviewed-ui.png"));}
                    form.StopListening();Check(manager.ReceiveGate.CurrentOwner==null,"Logical receive ownership released after focused session");
                    Set(form,"_chooseUnsavedReportAction",new Func<DialogResult>(()=>DialogResult.No));
                }
                Check(manager.Api==null && manager.Device==null && manager.Channel==null && manager.NativeSession==null,"Zero provider handles before/after focused production processing");main.Close();Application.DoEvents();
            }
            Console.WriteLine("PASS focused scalar checks="+ScalarModels.Checks+"; five logical minutes; no real-time throughput claim; providerHandles=0; physical=False");return 0;
        }
        catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}

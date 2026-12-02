using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;
using J2534Diag;

public static class TimingUi
{
    const BindingFlags Flags=BindingFlags.NonPublic|BindingFlags.Instance;
    static object Get(object o,string field){return o.GetType().GetField(field,Flags).GetValue(o);}
    static void Set(object o,string field,object value){o.GetType().GetField(field,Flags).SetValue(o,value);}
    static object Call(object o,string method,params object[] args){return o.GetType().GetMethod(method,Flags).Invoke(o,args);}
    static int checks;
    static void Check(bool ok,string message){checks++;if(!ok)throw new Exception(message);}
    [STAThread]public static int Main(string[] args)
    {
        try
        {
            Directory.CreateDirectory(args[1]);var fixture=JObject.Parse(File.ReadAllText(args[0]));
            foreach(string scenario in new[]{"normal","boundary","expired","guards","cancel"})TimingReplay.Run(fixture,scenario,true,args[1]);
            Application.EnableVisualStyles();Control.CheckForIllegalCrossThreadCalls=true;
            using(var main=new MainForm())
            {
                main.Show();Application.DoEvents();var manager=(J2534Manager)Get(main,"j2534Manager");
                Check(manager.Devices.Count==0,"No registered provider");
                var tabs=(TabControl)Get(main,"tabControl1");tabs.SelectedTab=tabs.TabPages["tabMisfireMonitor"];Application.DoEvents();
                var form=(MisfireForm)Get(main,"misfireForm");Call(form,"BeginMode6Session");
                var session=(Mode6DiscoverySession)Get(form,"_mode6Session");
                var engine=new TimingReplay.Engine(session,fixture,"normal");
                typeof(Mode6DiscoverySession).GetField("_milliseconds",Flags).SetValue(session,new Func<long>(()=>engine.Now));
                Set(form,"_sendMode6",new Action<byte[]>(f=>engine.Send(new Mode6Request(f[3]==0xDF?(uint?)null:0x7E8u,f[6]))));
                Set(form,"_waitMode6",new Func<int,CancellationToken,bool>(engine.Wait));
                Exception failure=null;int generation=(int)Get(form,"_activeGeneration");
                var worker=new Thread(()=>{try{Call(form,"RunMode6Polling",CancellationToken.None,generation);}catch(Exception e){failure=e;}});
                worker.Start();var watch=Stopwatch.StartNew();
                while(worker.IsAlive && watch.ElapsedMilliseconds<5000){Application.DoEvents();Thread.Sleep(1);}
                Check(worker.Join(100) && failure==null,"Actual production poller completes replay with UI marshaling: "+failure);Application.DoEvents();
                var cards=(Dictionary<int,PidDisplayControl>)Get(form,"_misfireControls");
                int[] history={3,0,7,0,4,0};int[] current={0,0,0,0,0,1};
                for(int i=0;i<6;i++)
                {
                    int mid=0xA2+i;
                    Check(cards[(mid<<8)|0x0B].ValueText==history[i].ToString(),"Original cylinder"+(i+1)+" EWMA reaches actual gauge");
                    Check(cards[(mid<<8)|0x0C].ValueText==current[i].ToString(),"Original cylinder"+(i+1)+" last/current reaches actual gauge");
                }
                Check(cards[0xA70C].AccessibleDescription.Contains("RawValue=1"),"Cylinder6 raw1 retained in actual UI details");
                string path=Path.Combine(args[1],"production-ui.mode6.json");Set(form,"_chooseMode6Path",new Func<string>(()=>path));
                Check((bool)Call(form,"ExportMode6Report"),"Actual report export succeeds");
                var document=Mode6ReportFile.Read(path).Document;
                Check(document.ExporterBuild=="R35" && document.Rows.Count(r=>r.Event=="Result")==12,"New exact product exports twelve accepted records");
                Check(!document.Rows.Any(r=>r.Event=="NoResponse"||r.Event=="IgnoredResponse"),"Replayed original late reply accepted without false timeout");
                foreach(var row in document.Rows.Where(r=>r.Event=="Result"))
                    Check(row.PayloadHex==(string)fixture["Results"][row.MonitorId.Value.ToString()],"Original payload unchanged in export");
                var old=session;int oldGeneration=(int)Get(form,"_generation");
                var queued=new Thread(()=>Call(form,"Post",oldGeneration,new Action(()=>cards[0xA70C].ValueText="obsolete")));
                queued.Start();Check(queued.Join(1000),"Old-generation callback queued");old.Stop();Call(form,"BeginMode6Session");Application.DoEvents();
                Check(cards[0xA70C].ValueText=="Undiscovered","Expanded result budget cannot revive retired generation");
                Check(!old.Accept(0x7E8,TimingReplay.Hex((string)fixture["Results"]["167"])),"Retired session refuses original A7 reply");
                Check(manager.Api==null && manager.Device==null && manager.Channel==null && manager.NativeSession==null,"Zero provider handles throughout production replay");
                main.Close();Application.DoEvents();
            }
            Console.WriteLine("PASS R35 model checks="+TimingReplay.Checks+"; UI/export checks="+checks+"; providerHandles=0; physical=False");return 0;
        }
        catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}

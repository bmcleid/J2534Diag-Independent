using System;
using System.Collections;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
public static class DisabledWitness
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Get(object obj,string name)=>obj.GetType().GetField(name,Flags).GetValue(obj);
    static void Set(object obj,string name,object value)=>obj.GetType().GetField(name,Flags).SetValue(obj,value);
    static object Call(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name,Flags|BindingFlags.Public).Invoke(obj,args);
    [STAThread] public static int Main(string[] args)
    {
        try
        {
            Application.EnableVisualStyles();var assembly=Assembly.LoadFrom(args[0]);
            using(var main=(Form)Activator.CreateInstance(assembly.GetType("J2534Diag.MainForm")))
            {
                main.Show();Application.DoEvents();var form=(Form)Get(main,"fuelTrimForm");((Timer)Get(form,"_freshnessTimer")).Stop();
                var manager=Get(main,"j2534Manager");if(((ICollection)manager.GetType().GetProperty("Devices").GetValue(manager)).Count!=0)throw new Exception("Provider present");
                var sources=(ComboBox)Get(form,"_responseSource");sources.Items.Add("0x7E8 / Mode01");sources.SelectedIndex=0;
                var definitions=((IEnumerable)Get(form,"ObdPids")).Cast<object>().ToArray();var samples=Get(form,"_samples");int affected=0;
                foreach(byte disabled in new byte[]{6,7,8,9,0x0C,0x11})
                {
                    foreach(var definition in definitions)definition.GetType().GetProperty("Enabled").SetValue(definition,true);
                    foreach(byte pid in new byte[]{6,7,8,9,0x0C,0x11})Call(samples,"Update","0x7E8 / Mode01",pid,pid==0x0C?1000.0:pid==0x11?20.0:pid==6?10.0:pid==7?5.0:pid==8?-3.0:-2.0,Stopwatch.GetTimestamp());
                    var target=definitions.First(d=>(byte)d.GetType().GetProperty("Pid").GetValue(d)==disabled);target.GetType().GetProperty("Enabled").SetValue(target,false);
                    Set(form,"trimGridBank1",new double?[10,10]);Set(form,"trimGridBank2",new double?[10,10]);Call(form,"RefreshFuelDisplay",true);
                    var one=(double?[,])Get(form,"trimGridBank1");var two=(double?[,])Get(form,"trimGridBank2");
                    bool bad1=disabled!=8&&disabled!=9&&one[2,2].HasValue,bad2=disabled!=6&&disabled!=7&&two[2,2].HasValue;
                    if(bad1)affected++;if(bad2)affected++;Console.WriteLine("DisabledPID="+disabled.ToString("X2")+"; bank1="+one[2,2]+"; bank2="+two[2,2]+"; inappropriateNewPoints="+((bad1?1:0)+(bad2?1:0)));
                }
                if(affected!=8)throw new Exception("Expected eight disabled-prerequisite history points; got "+affected);
                foreach(string field in new[]{"Api","Device","Channel","NativeSession"})if(manager.GetType().GetProperty(field).GetValue(manager)!=null)throw new Exception("Provider handle opened");
                Console.WriteLine("PASS exact R32 defect witness: eight new chart points used disabled cached prerequisites; providerHandles=0");main.Dispose();return 0;
            }
        }
        catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using J2534Diag;
public static class ScalarModels
{
    public static int Checks;
    public static void Check(bool ok,string message){Checks++;if(!ok)throw new Exception(message);}
    public static int Run()
    {
        var definitions=ObdPidMap.GetObdPids(false).ToDictionary(p=>p.Pid);
        foreach(byte pid in new byte[]{6,7,8,9})
        {
            Check(definitions[pid].Formula(new byte[]{0})==-100,"Trim zero byte lower endpoint");
            Check(definitions[pid].Formula(new byte[]{128})==0,"Trim byte128 measured zero");
            Check(definitions[pid].Formula(new byte[]{255})==99.21875,"Trim maximum endpoint");
        }
        Check(definitions[0x0C].Formula(new byte[]{0x0F,0xA0})==1000,"Independent standard RPM vector");
        Check(definitions[0x0C].Formula(new byte[]{255,255})==16383.75,"RPM upper endpoint");
        Check(definitions[0x11].Formula(new byte[]{51})==20 && definitions[0x11].Formula(new byte[]{255})==100,"Throttle standard vectors");
        var state=new FuelTrimSampleState(2000);var enabled=new HashSet<byte>(definitions.Keys);double throttle,rpm,total;
        foreach(var p in definitions)state.Update("A",p.Key,p.Key==0x0C?1000:p.Key==0x11?20:3.125,100);
        foreach(byte disabled in definitions.Keys)
        {
            enabled.Remove(disabled);
            bool one=state.Snapshot("A",100).TryBank(1,enabled,out throttle,out rpm,out total);
            bool two=state.Snapshot("A",100).TryBank(2,enabled,out throttle,out rpm,out total);
            Check(one==(disabled==8||disabled==9),"Bank1 enabled dependencies "+disabled);
            Check(two==(disabled==6||disabled==7),"Bank2 enabled dependencies "+disabled);
            enabled.Add(disabled);
        }
        Check(state.Snapshot("A",100).TryBank(1,enabled,out throttle,out rpm,out total) && total==6.25,"Re-enabled fresh history resumes");
        Check(!state.Snapshot("B",100).TryBank(1,enabled,out throttle,out rpm,out total),"Enabled dependency helper cannot mix sources");
        Check(state.Snapshot("A",2100).TryBank(1,enabled,out throttle,out rpm,out total) && !state.Snapshot("A",2101).TryBank(1,enabled,out throttle,out rpm,out total),"Enabled history retains exact freshness boundary");
        Console.WriteLine("PASS new scalar model checks="+Checks);return Checks;
    }
}

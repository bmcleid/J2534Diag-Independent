using System;
using System.IO;
using Newtonsoft.Json.Linq;
public static class ModelMain
{
    public static int Main(string[] args)
    {
        try
        {
            bool corrected=args[0]=="candidate";Directory.CreateDirectory(args[2]);
            var fixture=JObject.Parse(File.ReadAllText(args[1]));
            TimingReplay.Run(fixture,"normal",corrected,args[2]);
            if(corrected)foreach(string scenario in new[]{"boundary","expired","guards","cancel"})TimingReplay.Run(fixture,scenario,true,args[2]);
            Console.WriteLine("PASS "+(corrected?"R35 correction":"exact R34 baseline rejection witness")+" checks="+TimingReplay.Checks+"; original payloads; reconstructed logical timing; providerHandles=0; physical=False");return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}

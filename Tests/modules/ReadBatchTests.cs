using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using J2534Diag;

static class ReadBatchTests
{
    static int checks;
    static void Check(bool value,string text){if(!value)throw new Exception(text);checks++;Console.WriteLine("PASS "+text);}
    static ModuleNativeMessage Frame(string hex){byte[] raw=Enumerable.Range(0,hex.Length/2).Select(i=>Convert.ToByte(hex.Substring(i*2,2),16)).ToArray();var d=new byte[4128];Array.Copy(raw,d,raw.Length);return new ModuleNativeMessage {ProtocolID=5,DataSize=(uint)raw.Length,Data=d,Timestamp=1234};}
    static ModuleNativeMessage[] Batch(){var b=new ModuleNativeMessage[16];b[0]=Frame("0000054381B90200D3");b[1]=Frame("0000054381000000F3");return b;}
    static IList<GmModuleFrame> Read(ModuleNativeMessage[] b,uint status,uint count,int timeout,List<string> journal){return NativeGmModuleApi.ValidateReadBatch(status,count,16,timeout,b,journal.Add);}
    static void Refused(uint status,uint count,int timeout,Action<ModuleNativeMessage[]> change,string label)
    {
        var b=Batch();change(b);var trace=new List<string>();bool denied=false;try{Read(b,status,count,timeout,trace);}catch(InvalidDataException){denied=true;}
        Check(denied && trace.Any(x=>x.Contains("protocol=") && x.Contains("flags=") && x.Contains("timestamp=") && x.Contains("size=") && x.Contains("extra=")),label+"; metadata preserved");
    }
    public static int Main()
    {
        try {
            var trace=new List<string>();var frames=Read(Batch(),9,2,100,trace);var parser=new GmModuleReply(GmModuleRoute.Named("EBCM"));foreach(var f in frames)parser.Accept(f.Data,f.RxStatus);var result=parser.Snapshot();
            Check(result.Complete && result.Codes.Single().Code=="B3902-00" && result.Codes[0].RawStatus==0xD3,"partial timeout retains exact original-format payloads with synthetic valid metadata");
            Check(trace.Count==2 && trace.All(x=>x.Contains("status=9") && x.Contains("admission=pending")),"journal precedes acceptance and identifies timeout metadata");
            Check(Read(Batch(),0,2,100,new List<string>()).Count==2,"successful batch still passes refactored validator");
            Check(Read(Batch(),9,0,100,new List<string>()).Count==0 && Read(Batch(),16,0,0,new List<string>()).Count==0,"empty timeout/buffer-empty remain nonvalues");
            Refused(18,2,100,b=>{},"overflow with data rejected");Refused(16,2,100,b=>{},"buffer-empty with nonzero count rejected");Refused(7,2,100,b=>{},"other error with data rejected");
            Refused(9,2,0,b=>{},"zero-timeout partial status rejected");Refused(9,16,100,b=>{},"full count with timeout rejected");Refused(9,17,100,b=>{},"over-capacity count rejected without out-of-bounds access");
            Refused(9,2,100,b=>b[0].ProtocolID=6,"wrong protocol rejected");Refused(9,2,100,b=>b[0].RxStatus=2,"non-complete RX flags rejected");Refused(9,2,100,b=>b[0].TxFlags=1,"TX flags rejected");
            Refused(9,2,100,b=>b[0].ExtraDataIndex=1,"bad extra-data offset rejected");Refused(9,2,100,b=>b[0].DataSize=5000,"oversize payload rejected with bounded raw journal");Refused(9,2,100,b=>b[0].Data=null,"null data rejected safely");
            Refused(9,2,100,b=>b[0].Data=new byte[4],"short ABI buffer rejected");Refused(9,2,100,b=>b[1].ProtocolID=6,"invalid second frame rejects entire batch");
            var indicated=Batch();indicated[0].RxStatus=1;Check(Read(indicated,9,2,100,new List<string>()).Count==1,"timeout TX indication never becomes a value");
            var wrong=Batch();wrong[0].Data[3]=0x44;var p=new GmModuleReply(GmModuleRoute.Named("EBCM"));foreach(var f in Read(wrong,9,2,100,new List<string>()))p.Accept(f.Data,f.RxStatus);
            Check(!p.Snapshot().Complete && p.Snapshot().Outcome=="WrongResponder","timeout batch does not bypass responder parser");
            bool journalFailed=false;try{NativeGmModuleApi.ValidateReadBatch(9,2,16,100,Batch(),x=>{throw new IOException("journal unavailable");});}catch(IOException){journalFailed=true;}
            Check(journalFailed,"journal failure cannot publish frames");
            Console.WriteLine("PASS TOTAL "+checks+" focused read-batch checks; no native/provider/vehicle access");return 0;
        }catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}

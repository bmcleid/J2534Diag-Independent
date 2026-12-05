using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace J2534Diag
{
    // Deliberately stores raw frames, not trusted predecoded DTCs. All fields in
    // the source file are claims; the computed file hash only identifies bytes.
    public sealed class GmModuleEvidenceFile
    {
        public const string Header="J2534Diag.GmModuleEvidence/1";
        public string SourcePath { get; private set; }
        public string FileSha256 { get; private set; }
        public string Origin { get; private set; }
        public string RecordedVin { get; private set; }
        public string RecordedSource { get; private set; }
        public string RecordedSourceSha256 { get; private set; }
        public GmModuleResult Result { get; private set; }
        private static bool Hex(string s,int length) { return s.Length==length && s.All(Uri.IsHexDigit); }
        public static GmModuleEvidenceFile Read(string path)
        {
            byte[] bytes;
            using(var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)) {
                if(input.Length<1 || input.Length>65536) throw new InvalidDataException("Module evidence file exceeds bounds.");
                bytes=new byte[(int)input.Length];int offset=0;
                while(offset<bytes.Length) {int n=input.Read(bytes,offset,bytes.Length-offset);if(n==0)throw new EndOfStreamException();offset+=n;}
                if(input.ReadByte()!=-1)throw new InvalidDataException("Source changed during read.");
            }
            var utf8=new UTF8Encoding(false,true);
            string text=utf8.GetString(bytes);
            if(text.IndexOf('\0')>=0)throw new InvalidDataException("NUL in evidence.");
            string[] lines=text.Replace("\r\n","\n").Split('\n');
            if(lines.Last()=="") lines=lines.Take(lines.Length-1).ToArray();
            if(lines.Length<7 || lines.Length>134 || lines[0]!=Header || lines.Any(l=>l.Length>512))
                throw new InvalidDataException("Invalid module evidence format.");
            string origin=Field(lines[1],"Origin="),vin=Field(lines[2],"VIN="),
                source=Field(lines[3],"Source="),sha=Field(lines[4],"SourceSHA256="),module=Field(lines[5],"Module=");
            if(origin!="SavedEvidence" && origin!="Injected")throw new InvalidDataException("Invalid evidence origin.");
            if(vin!="3GYFNEE31CS519173" || !Hex(sha,64) || string.IsNullOrWhiteSpace(source))
                throw new InvalidDataException("Invalid vehicle/source claims.");
            GmModuleRoute route;
            try {route=GmModuleRoute.Named(module);} catch(InvalidOperationException e) {throw new InvalidDataException(e.Message,e);}
            var parser=new GmModuleReply(route);
            foreach(string line in lines.Skip(6)) {
                string[] parts=Field(line,"RX=").Split(';');
                if(parts.Length!=2 || parts[0].Length<10 || parts[0].Length>24 || parts[0].Length%2!=0 ||
                    !Hex(parts[0],parts[0].Length) || !Hex(parts[1],8))throw new InvalidDataException("Invalid raw frame.");
                byte[] frame=Enumerable.Range(0,parts[0].Length/2).Select(i=>byte.Parse(parts[0].Substring(i*2,2),NumberStyles.HexNumber)).ToArray();
                parser.Accept(frame,uint.Parse(parts[1],NumberStyles.HexNumber,CultureInfo.InvariantCulture));
            }
            string actual;using(var hash=SHA256.Create())actual=BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
            return new GmModuleEvidenceFile {SourcePath=Path.GetFullPath(path),FileSha256=actual,Origin=origin,
                RecordedVin=vin,RecordedSource=source,RecordedSourceSha256=sha.ToLowerInvariant(),Result=parser.Snapshot()};
        }
        private static string Field(string line,string prefix)
        {if(!line.StartsWith(prefix,StringComparison.Ordinal))throw new InvalidDataException("Missing "+prefix);return line.Substring(prefix.Length);}
        public string ReviewText()
        {
            var s=new StringBuilder();
            s.AppendLine("Saved GM module evidence — offline review");
            s.AppendLine("Evidence file: "+SourcePath);s.AppendLine("Evidence file SHA256: "+FileSha256);
            s.AppendLine("Recorded origin: "+Origin);s.AppendLine("Recorded VIN (claim): "+RecordedVin);
            s.AppendLine("Recorded source (claim): "+RecordedSource);s.AppendLine("Recorded source SHA256 (claim): "+RecordedSourceSha256);
            s.AppendLine("Module route label: "+Result.Module+"; outcome: "+Result.Outcome);
            s.AppendLine(Result.Meaning);
            s.AppendLine("Route labels come from prior SRX evidence; this file does not authenticate module identity or current vehicle condition.");
            foreach(var code in Result.Codes)s.AppendLine(code.Code+"; raw status=0x"+code.RawStatus.ToString("X2")+"; "+(Result.Complete?"historical row":"PARTIAL / UNVERIFIED row")+"; raw="+code.FrameHex);
            foreach(string raw in Result.RawFrames)s.AppendLine("Raw CAN header+payload: "+raw);
            return s.ToString();
        }
    }
}

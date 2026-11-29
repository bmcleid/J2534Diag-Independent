using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace J2534Diag
{
    public sealed class Mode6ReportRow
    {
        public int Sequence { get; set; }
        public string Utc { get; set; }
        public string Event { get; set; }
        public uint? Source { get; set; }
        public byte? MonitorId { get; set; }
        public byte? TestId { get; set; }
        public byte? ScalingId { get; set; }
        public uint? Bitmap { get; set; }
        public ushort? RawValue { get; set; }
        public ushort? RawMinimum { get; set; }
        public ushort? RawMaximum { get; set; }
        public string PayloadHex { get; set; } = "";
        public string Detail { get; set; } = "";
        public Mode6ReportRow Copy() => (Mode6ReportRow)MemberwiseClone();
        [JsonIgnore] public string SearchText => string.Join(" | ", Utc, Event, Source.HasValue ? "0x"+Source.Value.ToString("X") : "functional",
            MonitorId.HasValue ? "0x"+MonitorId.Value.ToString("X2") : "", TestId.HasValue ? "0x"+TestId.Value.ToString("X2") : "",
            ScalingId.HasValue ? "0x"+ScalingId.Value.ToString("X2") : "", Bitmap.HasValue ? Bitmap.Value.ToString("X8") : "",
            RawValue, RawMinimum, RawMaximum, PayloadHex, Detail);
    }
    public sealed class Mode6ReportDocument
    {
        public string Format { get; set; } = "J2534Diag.Mode06";
        public int SchemaVersion { get; set; } = 1;
        public string SessionId { get; set; }
        public string StartedUtc { get; set; }
        public string SnapshotUtc { get; set; }
        public string ExporterBuild { get; set; }
        public string ExporterCommit { get; set; }
        public string ExporterExeSha256 { get; set; }
        public string ConnectionContext { get; set; }
        public string Vin { get; set; }
        public bool ExtendedCan { get; set; }
        public string SessionStatus { get; set; }
        public long Revision { get; set; }
        public long DiscardedEvents { get; set; }
        public List<Mode6ReportRow> Rows { get; set; } = new List<Mode6ReportRow>();
    }
    // A file hash identifies the opened bytes. Exporter metadata is a recorded claim, not authentication.
    public sealed class Mode6ReportFile
    {
        public string SourcePath { get; private set; }
        public string SourceSha256 { get; private set; }
        public Mode6ReportDocument Document { get; private set; }
        public const int MaximumBytes = 8 * 1024 * 1024;
        public const int MaximumRows = 4096;
        private static readonly HashSet<string> Events = new HashSet<string>(new[]
            {"Request","Availability","Result","NegativeResponse","IgnoredResponse","NoResponse","Status","SendFailure","Support"});
        private static JsonSerializerSettings Settings => new JsonSerializerSettings
        { TypeNameHandling=TypeNameHandling.None, MissingMemberHandling=MissingMemberHandling.Error,
          DateParseHandling=DateParseHandling.None, MaxDepth=12 };
        private static void CheckTokens(JObject value,Type type)
        {
            foreach(var property in type.GetProperties().Where(p=>p.CanWrite))
            {
                var token=value[property.Name];if(token==null)throw new InvalidDataException("Missing report field: "+property.Name);
                Type scalar=Nullable.GetUnderlyingType(property.PropertyType)??property.PropertyType;
                if(token.Type==JTokenType.Null && Nullable.GetUnderlyingType(property.PropertyType)!=null)continue;
                if(scalar==typeof(string) && token.Type!=JTokenType.String || scalar==typeof(bool) && token.Type!=JTokenType.Boolean ||
                    (scalar==typeof(int)||scalar==typeof(long)||scalar==typeof(uint)||scalar==typeof(ushort)||scalar==typeof(byte)) && token.Type!=JTokenType.Integer)
                    throw new InvalidDataException("Invalid report field type: "+property.Name);
            }
        }
        private static bool Hex(string s,int length) => s!=null && s.Length==length && s.All(Uri.IsHexDigit);
        private static bool Utc(string s)
        { DateTime value;return DateTime.TryParseExact(s,"O",CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out value) && value.Kind==DateTimeKind.Utc; }
        public static void Validate(Mode6ReportDocument doc)
        {
            Guid id;
            if(doc==null || doc.Format!="J2534Diag.Mode06" || doc.SchemaVersion!=1 || !Guid.TryParse(doc.SessionId,out id) ||
                !Utc(doc.StartedUtc) || !Utc(doc.SnapshotUtc) || string.IsNullOrWhiteSpace(doc.ExporterBuild) || doc.ExporterBuild.Length>100 ||
                !(doc.ExporterCommit=="workspace" || Hex(doc.ExporterCommit,40)) || !Hex(doc.ExporterExeSha256,64) ||
                doc.ConnectionContext==null || doc.ConnectionContext.Length>500 || doc.Vin==null || doc.Vin.Length>100 ||
                doc.SessionStatus==null || doc.SessionStatus.Length>1024 || doc.Revision<0 || doc.DiscardedEvents<0 ||
                doc.Rows==null || doc.Rows.Count>MaximumRows) throw new InvalidDataException("Unsupported or invalid Mode06 report metadata.");
            int sequence=0;
            foreach(var row in doc.Rows)
            {
                if(row==null || row.Sequence!=++sequence || !Utc(row.Utc) || row.Event==null || !Events.Contains(row.Event) ||
                    row.PayloadHex==null || row.PayloadHex.Length>8190 || row.PayloadHex.Length%2!=0 || !row.PayloadHex.All(Uri.IsHexDigit) ||
                    row.Detail==null || row.Detail.Length>1024 ||
                    (row.Source.HasValue && (doc.ExtendedCan ? (row.Source.Value&0xFFFFFF00u)!=0x18DAF100u : row.Source.Value<0x7E8 || row.Source.Value>0x7EF)))
                    throw new InvalidDataException("Invalid Mode06 report row "+sequence+".");
                if(row.Event=="Availability" && (!row.Source.HasValue || !row.MonitorId.HasValue || (row.MonitorId.Value&31)!=0 || !row.Bitmap.HasValue))
                    throw new InvalidDataException("Incomplete availability evidence.");
                if(row.Event=="Availability")
                {
                    byte page;uint bits;var raw=Enumerable.Range(0,row.PayloadHex.Length/2).Select(i=>Convert.ToByte(row.PayloadHex.Substring(i*2,2),16)).ToArray();
                    if(!Mode6DiscoverySession.TryBitmap(raw,out page,out bits) || page!=row.MonitorId || bits!=row.Bitmap)
                        throw new InvalidDataException("Availability fields differ from raw payload.");
                }
                if(row.Event=="Result" && (!row.Source.HasValue || !row.MonitorId.HasValue || !row.TestId.HasValue || !row.ScalingId.HasValue ||
                    !row.RawValue.HasValue || !row.RawMinimum.HasValue || !row.RawMaximum.HasValue)) throw new InvalidDataException("Incomplete result evidence.");
                if(row.Event=="Result")
                {
                    var raw=Enumerable.Range(0,row.PayloadHex.Length/2).Select(i=>Convert.ToByte(row.PayloadHex.Substring(i*2,2),16)).ToArray();
                    List<Mode6Result> decoded;
                    if(!Mode6Response.TryRead(raw,out decoded) || !decoded.Any(r=>r.MonitorId==row.MonitorId && r.TestId==row.TestId &&
                        r.UnitsAndScalingId==row.ScalingId && r.RawValue==row.RawValue && r.RawMinimum==row.RawMinimum && r.RawMaximum==row.RawMaximum))
                        throw new InvalidDataException("Result fields differ from raw payload.");
                }
                if(row.Event=="Support" && (!row.Source.HasValue || !row.MonitorId.HasValue ||
                    !new[]{"Undiscovered","Advertised","NotAdvertised","Inconclusive"}.Contains(row.Detail))) throw new InvalidDataException("Invalid support state.");
            }
        }
        public static string Serialize(Mode6ReportDocument document)
        { Validate(document);var json=JsonConvert.SerializeObject(document,Formatting.Indented,Settings);if(Encoding.UTF8.GetByteCount(json)>MaximumBytes)throw new InvalidDataException("Report exceeds size limit.");return json; }
        public static Mode6ReportDocument Parse(string json)
        {
            if(json==null || Encoding.UTF8.GetByteCount(json)>MaximumBytes)throw new InvalidDataException("Report exceeds size limit.");
            try
            {
                using(var reader=new JsonTextReader(new StringReader(json)){DateParseHandling=DateParseHandling.None,MaxDepth=12})
                {
                    var root=JObject.Load(reader,new JsonLoadSettings{DuplicatePropertyNameHandling=DuplicatePropertyNameHandling.Error});
                    if(reader.Read())throw new InvalidDataException("Trailing report content.");
                    foreach(var property in typeof(Mode6ReportDocument).GetProperties())
                        if(root.Property(property.Name)==null)throw new InvalidDataException("Missing report field: "+property.Name);
                    CheckTokens(root,typeof(Mode6ReportDocument));
                    var rows=root["Rows"] as JArray;if(rows==null || rows.Count>MaximumRows)throw new InvalidDataException("Invalid report rows.");
                    foreach(var row in rows){var record=row as JObject;if(record==null)throw new InvalidDataException("Invalid report row.");CheckTokens(record,typeof(Mode6ReportRow));}
                    var doc=root.ToObject<Mode6ReportDocument>(JsonSerializer.Create(Settings));Validate(doc);return doc;
                }
            }
            catch(JsonException error){throw new InvalidDataException("Invalid Mode06 JSON report.",error);}
        }
        public static Mode6ReportFile Read(string path)
        {
            byte[] bytes;
            using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                if(stream.Length>MaximumBytes)throw new InvalidDataException("Report exceeds size limit.");
                using(var memory=new MemoryStream())
                { var buffer=new byte[8192];int count;while((count=stream.Read(buffer,0,buffer.Length))>0)
                  {if(memory.Length+count>MaximumBytes)throw new InvalidDataException("Report exceeds size limit.");memory.Write(buffer,0,count);}bytes=memory.ToArray();}
            }
            if(bytes.Length>MaximumBytes)throw new InvalidDataException("Report exceeds size limit.");
            string json=new UTF8Encoding(false,true).GetString(bytes);if(json.Length>0 && json[0]=='\uFEFF')json=json.Substring(1);
            var doc=Parse(json);string hash;
            using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
            return new Mode6ReportFile{SourcePath=Path.GetFullPath(path),SourceSha256=hash,Document=doc};
        }
        public static void Write(string path,Mode6ReportDocument document)
        {
            string text=Serialize(document);string destination=Path.GetFullPath(path);
            string temporary=Path.Combine(Path.GetDirectoryName(destination),".mode6-"+Guid.NewGuid().ToString("N")+".tmp");
            try
            {
                using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var writer=new StreamWriter(stream,new UTF8Encoding(false))){writer.Write(text);writer.Flush();stream.Flush(true);}
                if(File.Exists(destination))File.Replace(temporary,destination,null);else File.Move(temporary,destination);
            }
            finally{if(File.Exists(temporary))File.Delete(temporary);}
        }
    }
}

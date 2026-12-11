using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace J2534Diag
{
    public sealed class GmWorkerOutcome
    {
        public string Outcome {get;internal set;}
        public bool Quarantined {get;internal set;}
        public GmWorkerReply Reply {get;internal set;}
        public string Error {get;internal set;}
        public bool ChildExited {get;internal set;}
        public string DiagnosticText {get;internal set;}
        public string EvidencePath {get;internal set;}
    }
    public sealed class GmModuleWorkerSupervisor
    {
        private readonly string _executable,_arguments,_directory,_sha;
        private readonly int _deadlineMs,_stopMs;
        private Process _child;private FileStream _lease;private GmModuleWorkerJob _job;private int _used;
        public GmModuleWorkerSupervisor():this(typeof(BuildIdentity).Assembly.Location,"--gm-module-worker",null,30000,2000) {}
        internal GmModuleWorkerSupervisor(string executable,string arguments,string directory,int deadlineMs,int stopMs)
        {
            _executable=Path.GetFullPath(executable);_arguments=arguments;_directory=directory;
            if(deadlineMs<100 || deadlineMs>30000 || stopMs<50 || stopMs>2000)throw new ArgumentOutOfRangeException();
            _deadlineMs=deadlineMs;_stopMs=stopMs;
            using(var f=File.OpenRead(_executable))using(var h=SHA256.Create())_sha=BitConverter.ToString(h.ComputeHash(f));
        }
        public Task<GmWorkerOutcome> RunAsync(GmWorkerRequest request,CancellationToken cancellation)
        {return Task.Run(()=>Run(request,cancellation));}
        private GmWorkerOutcome Run(GmWorkerRequest supplied,CancellationToken cancellation)
        {
            bool owned=false,clean=false;string marker=null,evidence=null;
            Task<string> capturedOutput=null,capturedDiagnostics=null;
            try {
                if(Interlocked.Exchange(ref _used,1)!=0)throw new InvalidOperationException("Worker supervisor is one-shot.");
                // Clone through the strict wire format, so caller mutations cannot change an active plan.
                var request=GmModuleWorker.Parse<GmWorkerRequest>(JsonConvert.SerializeObject(supplied,GmModuleWorker.Settings));
                GmModuleWorker.ValidateRequest(request);cancellation.ThrowIfCancellationRequested();
                if(!J2534ConnectionOwnership.TryAcquire(this,"Supervised GM module worker"))throw new InvalidOperationException("Another scanner owns J2534.");
                owned=true;
                string root=_directory??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"J2534Diag","ModuleWorkers",request.Origin);
                Directory.CreateDirectory(root);string file=Path.Combine(root,"provider.lease");marker=file+".dirty";
                evidence=Path.Combine(root,request.Nonce+".worker-output.txt");
                _lease=new FileStream(file,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
                if(File.Exists(marker))throw new InvalidOperationException("Unverified previous worker cleanup; restart refused.");
                cancellation.ThrowIfCancellationRequested();
                if(request.Origin=="Registered" && GmModuleQualification.Enabled)GmModuleQualification.ConsumeAttempt(root);
                // Consent nonce is one-shot across supervisor instances/processes.
                // Failed attempts remain consumed; this is never removed by recovery UI.
                using(var used=new FileStream(Path.Combine(root,request.Nonce+".launch-used"),FileMode.CreateNew,FileAccess.Write,FileShare.Read))
                using(var receipt=new StreamWriter(used,new UTF8Encoding(false)))receipt.Write(DateTime.UtcNow.ToString("O"));
                using(var image=new FileStream(_executable,FileMode.Open,FileAccess.Read,FileShare.Read)) {
                    using(var h=SHA256.Create())if(BitConverter.ToString(h.ComputeHash(image))!=_sha)throw new InvalidDataException("Worker executable changed.");
                    File.WriteAllText(marker,request.Nonce+"\n"+DateTime.UtcNow.ToString("O"));
                    var start=new ProcessStartInfo(_executable,_arguments) {UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,
                        RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=new UTF8Encoding(false,true),StandardErrorEncoding=new UTF8Encoding(false,true)};
                    _child=new Process {StartInfo=start};_child.Start();
                    _job=GmModuleWorkerJob.Attach(_child); // Must succeed BEFORE any request/permission is delivered.
                    var stdout=ReadBoundedAsync(_child.StandardOutput,262144,evidence);var stderr=ReadBoundedAsync(_child.StandardError,65536,evidence+".stages.txt");
                    capturedOutput=stdout;capturedDiagnostics=stderr;
                    cancellation.ThrowIfCancellationRequested();GmModuleWorker.ValidateRequest(request);
                    _child.StandardInput.WriteLine(JsonConvert.SerializeObject(request,GmModuleWorker.Settings));_child.StandardInput.Flush();
                    var elapsed=Stopwatch.StartNew();long stopAt=-1;
                    while(!_child.WaitForExit(20)) {
                        if(stdout.IsFaulted || stderr.IsFaulted)throw new InvalidDataException("Worker output exceeded/violated bounds.");
                        if(stopAt<0 && cancellation.IsCancellationRequested) {
                            stopAt=elapsed.ElapsedMilliseconds;
                            try {_child.StandardInput.WriteLine("cancel:"+request.Nonce);_child.StandardInput.Flush();}catch(IOException) {}
                        }
                        if(elapsed.ElapsedMilliseconds>=_deadlineMs || stopAt>=0 && elapsed.ElapsedMilliseconds-stopAt>=_stopMs)
                            throw new TimeoutException("Worker did not finish within its supervision/Stop bound.");
                    }
                    _job.Dispose();_job=null;
                    if(!Task.WaitAll(new Task[]{stdout,stderr},2000))throw new TimeoutException("Worker streams did not close.");
                    File.WriteAllText(evidence,stdout.Result,new UTF8Encoding(false));
                    File.WriteAllText(evidence+".stages.txt",stderr.Result,new UTF8Encoding(false));
                    if(_child.ExitCode!=0)throw new InvalidDataException("Worker exit "+_child.ExitCode+": "+stderr.Result);
                    var reply=GmModuleWorker.Parse<GmWorkerReply>(stdout.Result.Trim());GmModuleWorker.ValidateReply(request,reply,_child.Id);
                    File.Delete(marker);clean=true;
                    return new GmWorkerOutcome {Outcome=reply.Outcome,Reply=reply,Error="",DiagnosticText=stderr.Result,EvidencePath=evidence,Quarantined=false,ChildExited=true};
                }
            } catch(Exception e) {
                // Killing a blocked worker is NOT proof of vendor/native cleanup.
                try {if(_child!=null && !_child.HasExited){_child.Kill();_child.WaitForExit(1000);}}catch {}
                bool dirty=marker!=null && File.Exists(marker);
                clean=!dirty;
                try {
                    if(evidence!=null && capturedOutput!=null && capturedOutput.Wait(500) && !capturedOutput.IsFaulted)
                        File.WriteAllText(evidence,capturedOutput.Result,new UTF8Encoding(false));
                    if(evidence!=null && capturedDiagnostics!=null && capturedDiagnostics.Wait(500) && !capturedDiagnostics.IsFaulted)
                        File.WriteAllText(evidence+".stages.txt",capturedDiagnostics.Result,new UTF8Encoding(false));
                } catch { /* Incomplete output is never promoted to a verified report. */ }
                bool exited=false;try {exited=_child==null || _child.HasExited;}catch {}
                return new GmWorkerOutcome {Outcome=dirty?"WorkerCleanupUnverified":"WorkerRefused",Quarantined=dirty,Error=e.GetType().Name+": "+e.Message,ChildExited=exited,EvidencePath=evidence};
            } finally {
                if(_job!=null){try {_job.Dispose();_job=null;}catch { /* Keep unclosed containment handle with quarantined owner. */ }}
                if(clean || !owned) {
                    if(_child!=null)_child.Dispose();if(_lease!=null){_lease.Dispose();_lease=null;}
                    if(owned)J2534ConnectionOwnership.Release(this);
                }
                // Dirty worker retains this object via J2534ConnectionOwnership,
                // file lease and durable marker. No automatic bypass/recovery.
            }
        }
        private static async Task<string> ReadBoundedAsync(StreamReader reader,int maximum,string evidence)
        {
            var text=new StringBuilder();var buffer=new char[2048];int n;
            // Persist only a bounded original prefix as it arrives. A faulted read
            // must not erase the evidence that caused rejection/quarantine.
            using(var saved=new StreamWriter(evidence,false,new UTF8Encoding(false))) {
                saved.AutoFlush=true;
                while((n=await reader.ReadAsync(buffer,0,buffer.Length).ConfigureAwait(false))!=0) {
                    int retained=Math.Min(n,maximum-text.Length);
                    if(retained>0) {text.Append(buffer,0,retained);saved.Write(buffer,0,retained);}
                    if(retained!=n) {
                        File.WriteAllText(evidence+".truncated","Character limit="+maximum.ToString(System.Globalization.CultureInfo.InvariantCulture));
                        throw new InvalidDataException("Worker stream exceeds bound; original prefix retained.");
                    }
                }
            }
            return text.ToString();
        }
    }
}

using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;

namespace J2534Diag
{
    public sealed class GmModuleReviewForm : Form
    {
        private readonly TextBox _detail=new TextBox {Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false};
        private readonly Button _save=new Button {Text="Export review...",AutoSize=true,Enabled=false};
        private GmModuleEvidenceFile _file;
        private readonly Button _stop=new Button {Text="Stop worker",AutoSize=true,Enabled=false};
        private readonly Button _open=new Button {Text="Open module evidence...",AutoSize=true};
        private CancellationTokenSource _workerCancellation;
        private Task<GmWorkerOutcome> _workerTask;
        private bool _closeAfterWorker;
        private string _workerText;
        private Action _hostClose;
        private bool _workerUncertain;
        internal bool WorkerActive {get {return _workerTask!=null || _workerUncertain;}}
        internal void StopForHostClose(Action close)
        {_hostClose=close;_workerCancellation?.Cancel();}
        public GmModuleReviewForm()
        {
            Text="GM module evidence — offline";
            var bar=new FlowLayoutPanel {Dock=DockStyle.Top,AutoSize=true};
            var physical=new Button {Text="Live module reads — not qualified",AutoSize=true,Enabled=false};
            var notice=new Label {Dock=DockStyle.Top,AutoSize=true,Text="Offline BCM / EBCM / AFL / parking-brake evidence. AWD and other module readers are not implemented. No vehicle communication."};
            bar.Controls.Add(_open);bar.Controls.Add(_save);bar.Controls.Add(_stop);bar.Controls.Add(physical);
            Controls.Add(_detail);Controls.Add(notice);Controls.Add(bar);
            _open.Click+=(s,e)=> {using(var dialog=new OpenFileDialog {Filter="Module evidence (*.module.txt)|*.module.txt"}) {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                try {LoadEvidence(dialog.FileName);} catch(Exception error) {ClearEvidence();MessageBox.Show(this,error.Message,"Evidence rejected",MessageBoxButtons.OK,MessageBoxIcon.Error);}
            }};
            _save.Click+=(s,e)=> {if(_file==null && _workerText==null)return;using(var dialog=new SaveFileDialog {Filter="Review text (*.txt)|*.txt",DefaultExt="txt"}) {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                try {
                    ExportReviewTo(dialog.FileName);
                } catch(Exception error) {MessageBox.Show(this,error.Message,"Export failed",MessageBoxButtons.OK,MessageBoxIcon.Error);}
            }};
            _stop.Click+=(s,e)=>_workerCancellation?.Cancel();
            FormClosing+=(s,e)=> {if(WorkerActive){e.Cancel=true;_closeAfterWorker=true;_workerCancellation?.Cancel();}};
        }
        internal void LoadEvidence(string path)
        {
            if(WorkerActive)throw new InvalidOperationException("Stop and resolve the module worker before changing evidence.");
            ClearEvidence();
            var file=GmModuleEvidenceFile.Read(path);
            _detail.Text=file.ReviewText();_file=file;_save.Enabled=true;
        }
        private void ClearEvidence() {_file=null;_workerText=null;_save.Enabled=false;_detail.Clear();}
        internal void ExportReviewTo(string path)
        {
            if(_file==null && _workerText==null)throw new InvalidOperationException("Open evidence before exporting.");
            if(_file!=null && string.Equals(Path.GetFullPath(path),_file.SourcePath,StringComparison.OrdinalIgnoreCase))
                throw new IOException("Choose a different file to preserve the original evidence.");
            File.WriteAllText(path,_file!=null?_file.ReviewText():_workerText,new UTF8Encoding(false));
        }
        // Production live button remains disabled. This is the same awaited
        // controller path qualified with the pinned child/compiled fixture.
        internal async Task<GmWorkerOutcome> RunWorkerAsync(GmModuleWorkerSupervisor supervisor,GmWorkerRequest request)
        {
            if(!IsHandleCreated || InvokeRequired)throw new InvalidOperationException("Start from the owning UI thread.");
            if(WorkerActive)throw new InvalidOperationException("A module worker is active or its exit remains unverified.");
            ClearEvidence();_open.Enabled=false;_stop.Enabled=true;_workerCancellation=new CancellationTokenSource();
            bool canClose=false;
            try {
                _workerTask=supervisor.RunAsync(request,_workerCancellation.Token);
                var outcome=await _workerTask;
                canClose=outcome.ChildExited;
                _workerUncertain=!outcome.ChildExited;
                if(outcome.Reply!=null && !outcome.Quarantined) {
                    var r=outcome.Reply;var text=new StringBuilder();
                    text.AppendLine("GM module worker evidence — "+r.Origin+" (not vehicle qualification)");
                    text.AppendLine("Module: "+r.Module+" | Build: "+r.SourceCommit+" | Worker PID: "+r.ProcessId);
                    text.AppendLine("Outcome: "+r.Outcome+" | Native cleanup: "+r.Cleanup);
                    text.AppendLine("Raw status meanings unverified; empty mask12 is not fault-free.");
                    foreach(string frame in r.RawFrames)text.AppendLine("Historical raw CAN: "+frame);
                    foreach(string trace in r.Trace)text.AppendLine(trace);
                    _workerText=text.ToString();_detail.Text=_workerText;_save.Enabled=true;
                } else {_detail.Text="Module worker: "+outcome.Outcome+"\r\n"+outcome.Error;_save.Enabled=false;}
                return outcome;
            } catch(Exception error) {
                _workerUncertain=true;_detail.Text="Module worker outcome unverified: "+error.Message;_save.Enabled=false;
                return new GmWorkerOutcome {Outcome="WorkerCleanupUnverified",Quarantined=true,ChildExited=false,Error=error.Message};
            } finally {
                _workerTask=null;_workerCancellation.Dispose();_workerCancellation=null;_stop.Enabled=false;_open.Enabled=true;
                if(canClose && _hostClose!=null){var close=_hostClose;_hostClose=null;BeginInvoke(close);}
                else if(canClose && _closeAfterWorker)Close();
            }
        }
    }
}

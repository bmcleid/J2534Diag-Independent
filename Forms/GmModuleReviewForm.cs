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
        private readonly GmModuleSessionController _controller;
        private readonly Func<GmModuleWorkerSupervisor> _supervisor;
        private readonly Button _review=new Button {Text="Review registered provider",AutoSize=true};
        private readonly Button _start=new Button {Text="Start one snapshot",AutoSize=true,Enabled=false};
        private readonly Button _recovery=new Button {Text="Review recovery state",AutoSize=true};
        private readonly ComboBox _module=new ComboBox {DropDownStyle=ComboBoxStyle.DropDownList,Width=110};
        private readonly CheckBox _single=new CheckBox {Text="Exactly one intended RLink adapter",AutoSize=true};
        private readonly CheckBox _closed=new CheckBox {Text="Other diagnostic apps closed",AutoSize=true};
        private readonly CheckBox _engineOff=new CheckBox {Text="PARK, ignition RUN, engine OFF",AutoSize=true};
        private readonly CheckBox _consent=new CheckBox {Text="Allow one selected read-only snapshot and provider/device access",AutoSize=true};
        private readonly Label _state=new Label {AutoSize=true,MaximumSize=new System.Drawing.Size(950,0)};
        private readonly System.Windows.Forms.Timer _freshness=new System.Windows.Forms.Timer {Interval=1000};
        public GmModuleReviewForm():this(new GmModuleSessionController(),()=>new GmModuleWorkerSupervisor()) {}
        internal GmModuleReviewForm(GmModuleSessionController controller,Func<GmModuleWorkerSupervisor> supervisor)
        {
            _controller=controller;_supervisor=supervisor;
            Width=1000;Height=650;
            Text=GmModuleQualification.Enabled?GmModuleQualification.Module+" qualification — "+BuildIdentity.Description:"GM module evidence — offline";
            var bar=new FlowLayoutPanel {Dock=DockStyle.Top,AutoSize=true};
            var notice=new Label {Dock=DockStyle.Top,AutoSize=true,Text="Saved module review and bounded EBCM / BCM / AFL snapshots. Live physical release remains blocked. AWD / module identity / interpreted live data are not implemented."};
            if(GmModuleQualification.Enabled)notice.Text=GmModuleQualification.Module+" QUALIFICATION ONLY — one read-only A9 mask12 snapshot; no polling/retry. This build is not physically qualified. Review provider first.";
            bar.Controls.AddRange(new Control[]{_open,_save,_review,_module,_start,_stop,_recovery});
            var consentBar=new FlowLayoutPanel {Dock=DockStyle.Top,AutoSize=true,FlowDirection=FlowDirection.TopDown,WrapContents=false};
            consentBar.Controls.AddRange(new Control[]{_single,_closed,_engineOff,_consent,_state});
            _module.Items.AddRange(GmModuleQualification.Enabled?new object[]{GmModuleQualification.Module}:new object[]{"EBCM","BCM","AFL"});_module.SelectedIndex=0;
            Controls.Add(_detail);Controls.Add(consentBar);Controls.Add(notice);Controls.Add(bar);
            _review.Click+=(s,e)=>ReviewProvider();
            _module.SelectedIndexChanged+=(s,e)=> {_controller.Invalidate();ClearConfirmations();RefreshControls();};
            foreach(var box in new[]{_single,_closed,_engineOff,_consent})box.CheckedChanged+=(s,e)=>RefreshControls();
            _recovery.Click+=(s,e)=> {if(_workerTask==null){ClearEvidence();_controller.Invalidate();ClearConfirmations();_detail.Text=_controller.RecoveryText();RefreshControls();}};
            _start.Click+=async (s,e)=>await StartSessionAsync();
            _freshness.Tick+=(s,e)=>RefreshControls();_freshness.Start();
            Disposed+=(s,e)=>_freshness.Dispose();
            _state.Text=GmModuleQualification.Enabled?"Qualification candidate: review opens no device; Start requires all confirmations.":"Physical module reads are not released. Static review opens no device.";
            RefreshControls();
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
        private void ClearConfirmations() {_single.Checked=false;_closed.Checked=false;_engineOff.Checked=false;_consent.Checked=false;}
        private void RefreshControls()
        {
            bool idle=!WorkerActive;
            _review.Enabled=idle;_module.Enabled=idle;_recovery.Enabled=_workerTask==null;
            foreach(var box in new[]{_single,_closed,_engineOff,_consent})box.Enabled=idle;
            _start.Enabled=idle && _controller.CanStart && _single.Checked && _closed.Checked && _engineOff.Checked && _consent.Checked;

        }
        private void ReviewProvider()
        {
            ClearEvidence();ClearConfirmations();
            try {_detail.Text=_controller.Review();_state.Text=_controller.ReleaseAllowed?"Provider reviewed; no device opened. Confirm one session.":"Static review complete; physical module reads are not released.";}
            catch(Exception error){_detail.Text="Provider review refused: "+error.Message;_state.Text="Review failed; Start blocked.";}
            RefreshControls();
        }
        private async Task StartSessionAsync()
        {
            if(WorkerActive)return;
            bool begun=false;
            try {
                var request=_controller.Begin((string)_module.SelectedItem,_consent.Checked,_single.Checked,_closed.Checked,_engineOff.Checked);
                begun=true;ClearConfirmations();
                // The existing worker owns every native operation and cancellation.
                await RunWorkerAsync(_supervisor(),request,true);
            } catch(Exception error) {
                if(begun){try{_controller.Complete(new GmWorkerOutcome {Outcome="WorkerRefused",ChildExited=true,Error=error.Message});}catch{}}
                _controller.Invalidate();ClearConfirmations();ClearEvidence();_detail.Text="Session refused: "+error.Message;
                _state.Text="Session refused; fresh review required.";
            }
            RefreshControls();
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
        // Physical release is checked in both controller and child. Internal
        // qualification uses the same controls with the pinned fixture only.
        internal async Task<GmWorkerOutcome> RunWorkerAsync(GmModuleWorkerSupervisor supervisor,GmWorkerRequest request,bool controlled=false)
        {
            if(!IsHandleCreated || InvokeRequired)throw new InvalidOperationException("Start from the owning UI thread.");
            if(WorkerActive)throw new InvalidOperationException("A module worker is active or its exit remains unverified.");
            ClearEvidence();_open.Enabled=false;_stop.Enabled=true;_workerCancellation=new CancellationTokenSource();
            bool canClose=false;GmWorkerOutcome final=null;
            _state.Text="IN PROGRESS — awaiting worker and cleanup disposition.";
            RefreshControls();
            try {
                _workerTask=supervisor.RunAsync(request,_workerCancellation.Token);RefreshControls();
                var outcome=await _workerTask;final=outcome;
                canClose=outcome.ChildExited;
                _workerUncertain=!outcome.ChildExited;
                if(controlled) {
                    try {_controller.Complete(outcome);}catch(Exception error){outcome.Quarantined=true;outcome.Reply=null;outcome.Error+=" Evidence persistence failed: "+error.Message;}
                    controlled=false;
                }
                _state.Text=outcome.ChildExited?"WORKER ENDED — "+outcome.Outcome+"; actual device release unverified.":"UNRESOLVED — worker exit unverified; restart blocked.";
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
                _state.Text="UNRESOLVED — worker outcome unverified; restart blocked.";
                final=new GmWorkerOutcome {Outcome="WorkerCleanupUnverified",Quarantined=true,ChildExited=false,Error=error.Message};return final;
            } finally {
                if(controlled){try{_controller.Complete(final);}catch{_workerUncertain=true;}}
                _workerTask=null;_workerCancellation.Dispose();_workerCancellation=null;_stop.Enabled=false;_open.Enabled=true;
                ClearConfirmations();RefreshControls();
                if(canClose && _hostClose!=null){var close=_hostClose;_hostClose=null;BeginInvoke(close);}
                else if(canClose && _closeAfterWorker)Close();
            }
        }
    }
}

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.Remoting.Channels;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using SAE.J2534;

namespace J2534Diag
{
    public partial class FuelTrimForm : Form
    {
        public struct MSG
        {
            public string id;
            public string data;
        }
        private J2534Manager j2534Manager;

        private bool useImperialUnits = true; // Set to true for imperial, false for metric
        private ConcurrentDictionary<byte, PidDisplayControl> _pidControls = new ConcurrentDictionary<byte, PidDisplayControl>();
        readonly List<ObdPid> ObdPids;
        readonly List<UdsPid> UdsPids;
        private readonly Dictionary<byte, UdsPid> _udsPidsByDidLowByte;

        private const string ReceiveOwner = "FUEL_TRIM";
        private bool _ownsReceiveChannel;
        private Thread _monitorThread;
        private Thread _pollingThread;
        private CancellationTokenSource _cts;
        private FuelTrimPollingGate _pollReplyGate;
        private const int ThrottleBins = 10;
        private const int RpmBins = 10;
        private const int cellHeight = 40; // or any value you prefer

        private double?[,] trimGridBank1 = new double?[ThrottleBins, RpmBins];
        private double?[,] trimGridBank2 = new double?[ThrottleBins, RpmBins];

        private readonly FuelTrimSampleState _samples = new FuelTrimSampleState(Stopwatch.Frequency * 2);
        private readonly ComboBox _responseSource = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, Width = 285
        };
        private System.Windows.Forms.Timer _freshnessTimer;
        private int _displayGeneration;
        private readonly object _sampleQueueLock = new object();
        private readonly Dictionary<string, Tuple<FuelTrimInput, long, int>> _pendingSamples =
            new Dictionary<string, Tuple<FuelTrimInput, long, int>>();
        private bool _sampleRefreshQueued;
        private readonly FuelTrimSessionReport _sessionReport = new FuelTrimSessionReport(Stopwatch.Frequency);
        private readonly Button _exportButton = new Button { Text = "Export session…", AutoSize = true };
        private readonly Label _sessionHealth = new Label { Text = "Session: Idle", AutoSize = true, ForeColor = Color.DarkBlue };
        private Action<string> _disconnectReporter;
        private Func<DialogResult> _chooseUnsavedReportAction;
        private Func<bool> _saveUnsavedReport;
        private Action _beforeCloseExport;
        private bool _layoutBusy;
        private Func<long> _timestamp = Stopwatch.GetTimestamp; // Same monotonic clock in production; deterministic offline seam.
        public bool BatchMode { get; private set; } = false;

        public FuelTrimForm(J2534Manager j2534Manager)
        {
            InitializeComponent();

            Text = "Fuel Trims — " + BuildIdentity.Description;
            SetupGrids();

            ObdPids = ObdPidMap.GetObdPids(useImperialUnits);
            UdsPids = UdsPidMap.GetUdsPids(useImperialUnits);
            _udsPidsByDidLowByte = UdsPids.ToDictionary(pid => pid.DidLowByte);
            SetupPidDisplayControls();
            flpActions.Controls.Add(new Label { Text = "Response source:", AutoSize = true });
            flpActions.Controls.Add(_responseSource);
            flpActions.Controls.Add(new Label
            {
                Text = "Mode 01 polling only. 2 s freshness (app policy). Grids show observed history; address is not ECU identity.",
                AutoSize = true
            });
            flpActions.Controls.Add(_exportButton);
            _exportButton.Click += (sender, args) => ExportSession();
            _chooseUnsavedReportAction = () => MessageBox.Show(this,
                _sessionReport.ObservationsSinceExport + " new observations since the last successful export.\n" +
                "The report has unsaved changes or the current connection must close.\n" +
                "Save the current bounded session report before closing?\nYes: choose a file, disconnect, then save. No: disconnect without saving. Cancel: keep open.",
                "Session report", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            _saveUnsavedReport = ExportSession;
            flpActions.Controls.Add(new Label { Text = BuildIdentity.Description, AutoSize = true });
            flpActions.Controls.Add(_sessionHealth);
            SizeChanged += (sender, args) => LayoutFuelPanels();
            pnlGrids.SizeChanged += (sender, args) => LayoutFuelPanels();
            lblBank1.Text = "Bank 1 observed history";
            lblBank2.Text = "Bank 2 observed history";
            _responseSource.SelectedIndexChanged += (sender, args) =>
            {
                _sessionReport.SelectSource(_responseSource.SelectedItem as string, DateTime.UtcNow);
                trimGridBank1 = new double?[ThrottleBins, RpmBins];
                trimGridBank2 = new double?[ThrottleBins, RpmBins];
                RefreshFuelDisplay(false);
            };
            _freshnessTimer = new System.Windows.Forms.Timer(components) { Interval = 250 };
            _freshnessTimer.Tick += (sender, args) =>
            {
                if (_cts != null && _cts.IsCancellationRequested)
                {
                    _sessionReport.Stop(_timestamp(), DateTime.UtcNow, _sessionReport.SessionState);
                    _samples.Clear();
                }
                _sessionReport.Refresh(_timestamp(), DateTime.UtcNow);
                UpdateSessionHealth();
                RefreshFuelDisplay(false);
            };
            _freshnessTimer.Start();
            RefreshFuelDisplay(false);

            // Start everything after the form is loaded
            this.Load += Form1_Load;
            this.FormClosing += Form1_FormClosing;
            this.j2534Manager = j2534Manager;
            _disconnectReporter = outcome => _sessionReport.Event("Disconnect", outcome, DateTime.UtcNow);
            j2534Manager.DisconnectOutcomeChanged += _disconnectReporter;
            UpdateSessionHealth();
            LayoutFuelPanels();
        }

        private void UpdateSessionHealth()
        {
            string text = _sessionReport.HealthText();
            if (_sessionHealth.Text == text) return;
            _sessionHealth.Text = text;
            LayoutFuelPanels();
        }
        private void DiscardPendingSamples(FuelTrimEvidenceCounter counter)
        {
            lock (_sampleQueueLock)
            {
                _sessionReport.Account(counter, _pendingSamples.Count);
                _pendingSamples.Clear(); _sampleRefreshQueued = false;
            }
        }

        private void LayoutFuelPanels()
        {
            if (_layoutBusy || ClientSize.Width <= 12) return;
            _layoutBusy = true;
            try
            {
                int availableWidth = Math.Max(1, ClientSize.Width - 12);
                int rows = Math.Max(1, (int)Math.Ceiling(6 * 146.0 / availableWidth));
                int gaugeHeight = Math.Min(264, rows * 128 + 8);
                flpPids.SetBounds(6, 6, availableWidth, gaugeHeight);
                _sessionHealth.MaximumSize = new Size(Math.Max(1, availableWidth - 12), 0);
                int actionHeight = Math.Max(36, flpActions.GetPreferredSize(new Size(availableWidth, 0)).Height);
                flpActions.SetBounds(6, flpPids.Bottom + 4, availableWidth, actionHeight);
                pnlGrids.SetBounds(6, flpActions.Bottom + 6, availableWidth,
                    Math.Max(80, ClientSize.Height - flpActions.Bottom - 12));
                bool stacked = pnlGrids.ClientSize.Width < 1000;
                int width = Math.Max(320, stacked ? pnlGrids.ClientSize.Width - 28 : (pnlGrids.ClientSize.Width - 32) / 2);
                int height = Math.Max(180, Math.Min(424, pnlGrids.ClientSize.Height - 30));
                int secondX = stacked ? 0 : width + 12, secondY = stacked ? height + 34 : 0;
                Point scroll = pnlGrids.AutoScrollPosition;
                lblBank1.Location = new Point(scroll.X, scroll.Y);
                dgvTrimGridBank1.Location = new Point(scroll.X, scroll.Y + 22);
                lblBank2.Location = new Point(scroll.X + secondX, scroll.Y + secondY);
                dgvTrimGridBank2.Location = new Point(scroll.X + secondX, scroll.Y + secondY + 22);
                foreach (var grid in new[] { dgvTrimGridBank1, dgvTrimGridBank2 })
                {
                    grid.Size = new Size(width, height);
                    grid.ScrollBars = ScrollBars.Both;
                    grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                }
                pnlGrids.AutoScrollMinSize = new Size(width, secondY + height + 24);
            }
            finally { _layoutBusy = false; }
        }

        private bool ExportSession()
        {
            using (var dialog = new SaveFileDialog { Filter = "Session CSV (*.csv)|*.csv", DefaultExt = "csv",
                FileName = "J2534Diag-" + BuildIdentity.Release + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return false;
                try { ExportSessionTo(dialog.FileName); return true; }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Session export failed: " + ex.Message, "Export", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
        }
        internal bool ConfirmReportBeforeClose()
        {
            return ConfirmReportForApplicationClose(null, false);
        }
        internal bool ConfirmReportForApplicationClose(Action disconnect, bool connectionRetained)
        {
            if (!_sessionReport.HasUnexportedChanges && !connectionRetained) return true;
            DialogResult decision = _chooseUnsavedReportAction();
            if (decision == DialogResult.No) { disconnect?.Invoke(); return true; }
            if (decision != DialogResult.Yes) return false;
            // The actual Save dialog comes first. Cancel must not disconnect.
            // ExportSessionTo runs this hook only after a destination is chosen,
            // before capturing the final disconnect events and metadata.
            Action previous = _beforeCloseExport;
            _beforeCloseExport = disconnect;
            try { return _saveUnsavedReport() && !_sessionReport.HasUnexportedChanges; }
            finally { _beforeCloseExport = previous; }
        }
        internal void ExportSessionTo(string path)
        {
            _beforeCloseExport?.Invoke();
            _sessionReport.Refresh(_timestamp(), DateTime.UtcNow);
            _sessionReport.Export(path, BuildIdentity.Description + " / " + BuildIdentity.SourceCommit,
                BuildIdentity.ExecutableSha256(), j2534Manager.LastDisconnectOutcome);
            UpdateSessionHealth();
        }

        private void SetupPidDisplayControls()
        {
            foreach (var pid in ObdPids)
            {
                var pidControl = new PidDisplayControl
                {
                    PidName = pid.Name,
                    Unit = pid.Unit,
                    IsEnabled = pid.Enabled
                };
                pidControl.IsEnabledChanged += (s, e) => pid.Enabled = pidControl.IsEnabled;
                flpPids.Controls.Add(pidControl);
                _pidControls[pid.Pid] = pidControl; // Add this line
            }
        }

        private void SetupGrids()
        {
            // dgvTrimGridBank1
            dgvTrimGridBank1.CellFormatting += TrimGrid_CellFormatting;
            dgvTrimGridBank1.CellPainting += TrimGrid_CellPainting;
            dgvTrimGridBank1.RowTemplate.Height = cellHeight;

            //dgvTrimGridBank2
            dgvTrimGridBank2.CellFormatting += TrimGrid_CellFormatting;
            dgvTrimGridBank2.CellPainting += TrimGrid_CellPainting;
            dgvTrimGridBank2.RowTemplate.Height = cellHeight;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }

        private void SendSessionRequest(params byte[] data)
        {
            var request = new byte[12];
            int len = Math.Min(data.Length, 12);
            Array.Copy(data, request, len);
            // The rest of request[] is already 0x00 by default
            j2534Manager.SendDiagnosticMessage(request);
            Thread.Sleep(10); // Give some time for the request to be sent
        }

        private void btnClearFuelTrims_Click(object sender, EventArgs e)
        {
            _sessionReport.ChartsCleared(DateTime.UtcNow);
            trimGridBank1 = new double?[ThrottleBins, RpmBins];
            trimGridBank2 = new double?[ThrottleBins, RpmBins];
            UpdateTrimGridDisplay();
            //This attempt wasgetting 7F failure
            //var clearFuelTrims = new byte[12];
            //clearFuelTrims[0] = 0x14;
            //clearFuelTrims[1] = 0xDA;
            //clearFuelTrims[2] = 0x11;
            //clearFuelTrims[3] = 0xF1;

            ////clearFuelTrims[0] = 0x18;
            ////clearFuelTrims[1] = 0xDB;
            ////clearFuelTrims[2] = 0x33;
            ////clearFuelTrims[3] = 0xF1;

            //clearFuelTrims[4] = 0x03;    // Length: 3 bytes follow (service + 2 bytes RID)
            //clearFuelTrims[5] = 0x31;    // Service: RoutineControl
            //clearFuelTrims[6] = 0x01;    // Subfunction: StartRoutine
            //clearFuelTrims[7] = 0xFF;    // Routine Identifier High byte
            //clearFuelTrims[8] = 0x00;    // Routine Identifier Low byte
            //                             // clearFuelTrims[9]..[11] remain 0x00

            //j2534Manager.Channel.SendMessage(clearFuelTrims);
        }


        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Signal threads to stop
            StopListening();
        }

        private void StartApiAndThreads()
        {
            // Defense in depth: this page sends OBD/UDS requests.
            if (j2534Manager.CaptureOnlyMode) return;
            if (j2534Manager.Channel == null || j2534Manager.Channel.IsDisposed) return;
            if (!j2534Manager.ReceiveGate.TryAcquire(ReceiveOwner))
            {
                Debug.WriteLine("Fuel trim cannot start; receiver owned by " + j2534Manager.ReceiveGate.CurrentOwner);
                return;
            }
            DiscardPendingSamples(FuelTrimEvidenceCounter.InactiveOrGenerationDiscarded);
            _sessionReport.Begin(j2534Manager.CaptureOnlyMode ? "Capture-only" :
                "Managed active diagnostics / " + j2534Manager.BitMode + " / FuelTrims Mode01", j2534Manager.Vin, DateTime.UtcNow);
            _samples.Clear();
            _responseSource.Items.Clear();
            trimGridBank1 = new double?[ThrottleBins, RpmBins];
            trimGridBank2 = new double?[ThrottleBins, RpmBins];
            int generation = Interlocked.Increment(ref _displayGeneration);
            RefreshFuelDisplay(false);
            _ownsReceiveChannel = true;
            UpdateSessionHealth();
            _cts = new CancellationTokenSource();
            var sessionCancellation = _cts;
            _pollReplyGate = new FuelTrimPollingGate();
            var sessionPollGate = _pollReplyGate;

            try
            {

                // Set up filters, etc.
                MessageFilter passFilter = j2534Manager.BitMode == BitType.BITS_11 ? new MessageFilter()
                {
                    FilterType = Filter.PASS_FILTER,
                    Mask = new byte[] { 0xF0, 0xFF, 0xFF, 0x00 },
                    Pattern = new byte[] { 0x00, 0x00, 0x07, 0xD0 },
                    FlowControl = new byte[] { 0x00, 0x00, 0x07, 0xE0 },
                    TxFlags = TxFlag.NONE
                } : new MessageFilter()
                {
                    FilterType = Filter.PASS_FILTER,
                    Mask = new byte[] { 0xFF, 0xFF, 0xFF, 0x00 },
                    Pattern = new byte[] { 0x18, 0xDA, 0xF1, 0x00 },
                    FlowControl = new byte[] { 0x00, 0x00, 0x00, 0x00 },
                    TxFlags = TxFlag.CAN_29BIT_ID
                };

                j2534Manager.Channel.DefaultTxFlag = j2534Manager.BitMode == BitType.BITS_11 ? TxFlag.NONE : TxFlag.CAN_29BIT_ID;
                j2534Manager.Channel.ClearMsgFilters();
                j2534Manager.Channel.StartMsgFilter(passFilter);

                //Start background CAN monitor
                _monitorThread = new Thread(() => ChannelLifecyclePolicy.RunCoupledWorker(sessionCancellation, () =>
                {
                    while (!sessionCancellation.IsCancellationRequested && j2534Manager.Channel != null && !j2534Manager.Channel.IsDisposed)
                    {
                        try
                        {
                            var resp = j2534Manager?.Channel?.GetMessages(200, 2);
                            //Debug.WriteLine($"Received {resp.Messages.Length} messages at {DateTime.Now:HH:mm:ss.fff}");
                            foreach (var msg in resp.Messages)
                            {
                                if (sessionCancellation.IsCancellationRequested || j2534Manager.Channel == null || j2534Manager.Channel.IsDisposed)
                                {
                                    return;
                                }
                                // Process immediately
                                QueueScalarSample(msg.Data, unchecked((uint)msg.RxStatus), generation);
                            }
                        }
                        catch (Exception ex)
                        {
                            _sessionReport.SetStatus("Driver error", ex.Message, DateTime.UtcNow);
                            _sessionReport.Event("ReceiveError", ex.GetType().Name + ": " + ex.Message, DateTime.UtcNow);
                            return;
                        }
                        Thread.Sleep(1);
                    }
                }, ex => { _sessionReport.SetStatus("Driver error", ex.Message, DateTime.UtcNow);
                    _sessionReport.Event("WorkerError", ex.ToString(), DateTime.UtcNow); Debug.WriteLine(ex); }))
                { IsBackground = true };
                _monitorThread.Start();

                // One pending PID, bounded reply wait and cooperative quiet stop.
                _pollingThread = new Thread(() => ChannelLifecyclePolicy.RunCoupledWorker(sessionCancellation, () =>
                {
                    sessionPollGate.Run(
                        () => ObdPids.Where(p => p.Enabled).Select(p => p.Pid).ToArray(),
                        pid =>
                        {
                            if (sessionCancellation.IsCancellationRequested ||
                                j2534Manager.Channel == null || j2534Manager.Channel.IsDisposed) return;
                            var definition = ObdPids.First(p => p.Pid == pid);
                            j2534Manager.SendDiagnosticMessage(
                                BuildObdPidRequest(definition, j2534Manager.BitMode));
                        },
                        sessionCancellation.Token);
                    string outcome = sessionPollGate.LastStopReason;
                    _sessionReport.SetStatus(outcome == "Cancelled" ? "Stopped" : outcome, outcome, DateTime.UtcNow);
                }, ex => { _sessionReport.SetStatus("Driver error", ex.Message, DateTime.UtcNow);
                    _sessionReport.Event("WorkerError", ex.ToString(), DateTime.UtcNow); Debug.WriteLine(ex); }))
                { IsBackground = true };
                _pollingThread.Start();
            }
            catch (J2534Exception ex)
            {
                Debug.WriteLine($"Error starting API and threads: {ex.Message}");
                _sessionReport.SetStatus("Driver error", ex.Message, DateTime.UtcNow);
                _sessionReport.Event("StartupError", ex.Message, DateTime.UtcNow);
                StopListening();
            }
        }

        private void QueueScalarSample(byte[] data, uint rxStatus, int generation)
        {
            FuelTrimInput input;
            if (!FuelTrimScalarFrame.TryRead(data, rxStatus, out input))
            {
                _sessionReport.Account(FuelTrimEvidenceCounter.NonScalarOrInvalidIgnored);
                return;
            }
            _sessionReport.Account(FuelTrimEvidenceCounter.EligibleScalarFrames);
            // A retired callback must not acknowledge a new session's pending PID.
            if (generation != Volatile.Read(ref _displayGeneration) || !_ownsReceiveChannel ||
                _cts == null || _cts.IsCancellationRequested)
            {
                _sessionReport.Account(FuelTrimEvidenceCounter.InactiveOrGenerationDiscarded);
                return;
            }
            if (input.Protocol == "Mode01") _pollReplyGate?.Observe(input.Pid);
            long received = _timestamp();
            if (!IsHandleCreated || IsDisposed || Disposing)
            {
                _sessionReport.Account(FuelTrimEvidenceCounter.UnavailableUiDiscarded);
                return;
            }
            lock (_sampleQueueLock)
            {
                // Stop may retire the generation while this callback waits for the queue lock.
                // Recheck inside the same lock used to drain retired pending entries.
                if (generation != Volatile.Read(ref _displayGeneration) || !_ownsReceiveChannel ||
                    _cts == null || _cts.IsCancellationRequested)
                {
                    _sessionReport.Account(FuelTrimEvidenceCounter.InactiveOrGenerationDiscarded);
                    return;
                }
                string key = input.SourceKey + "/" + input.Pid;
                if (!_pendingSamples.ContainsKey(key) && _pendingSamples.Count >= 96)
                {
                    _sessionReport.Account(FuelTrimEvidenceCounter.QueueCapacityDiscarded);
                    return;
                }
                if (_pendingSamples.ContainsKey(key)) _sessionReport.Account(FuelTrimEvidenceCounter.CoalescedBeforeAcceptance);
                _pendingSamples[key] = Tuple.Create(input, received, generation);
                if (_sampleRefreshQueued) return;
                _sampleRefreshQueued = true;
            }
            try { BeginInvoke(new Action(FlushScalarSamples)); }
            catch (InvalidOperationException) { DiscardPendingSamples(FuelTrimEvidenceCounter.UnavailableUiDiscarded); }
        }

        private void FlushScalarSamples()
        {
            List<Tuple<FuelTrimInput, long, int>> pending;
            lock (_sampleQueueLock)
            {
                pending = _pendingSamples.Values.ToList();
                _pendingSamples.Clear();
                _sampleRefreshQueued = false;
            }
            if (IsDisposed || Disposing || !_ownsReceiveChannel ||
                _cts == null || _cts.IsCancellationRequested)
            {
                _sessionReport.Account(FuelTrimEvidenceCounter.InactiveOrGenerationDiscarded, pending.Count);
                return;
            }
            bool accepted = false;
            foreach (var queued in pending)
            {
                if (queued.Item3 != _displayGeneration)
                { _sessionReport.Account(FuelTrimEvidenceCounter.InactiveOrGenerationDiscarded); continue; }
                FuelTrimInput input = queued.Item1;
                double value;
                if (input.Protocol == "Mode01")
                {
                    var definition = ObdPids.FirstOrDefault(p => p.Pid == input.Pid);
                    if (definition == null)
                    { _sessionReport.Account(FuelTrimEvidenceCounter.DecodeOrStateRejected); continue; }
                    value = definition.Formula(input.Data);
                }
                else
                {
                    UdsPid definition;
                    if (!_udsPidsByDidLowByte.TryGetValue(input.Pid, out definition))
                    { _sessionReport.Account(FuelTrimEvidenceCounter.DecodeOrStateRejected); continue; }
                    value = definition.Formula(input.Data);
                }
                if (!_samples.Update(input.SourceKey, input.Pid, value, queued.Item2))
                { _sessionReport.Account(FuelTrimEvidenceCounter.DecodeOrStateRejected); continue; }
                if (!_sessionReport.Observe(input.SourceKey, input.Pid, value, queued.Item2, DateTime.UtcNow, _timestamp(), input))
                    _sessionReport.Account(FuelTrimEvidenceCounter.ReportObservationRejected);
                if (!_responseSource.Items.Contains(input.SourceKey))
                {
                    _responseSource.Items.Add(input.SourceKey);
                    if (_responseSource.SelectedIndex < 0) _responseSource.SelectedIndex = 0;
                }
                accepted = true;
            }
            RefreshFuelDisplay(accepted);
        }

        byte[] BuildObdPidRequest(ObdPid pid, BitType bitMode)
        {
            // 4 bytes ArbId, 1 byte Sid, 1 byte Mode, 1 byte Pid, pad with 0x00 to 12 bytes
            var request = new byte[12];
            if(bitMode == BitType.BITS_11)
            {
                Array.Copy(pid.ArbId, 0, request, 0, 4);
            }
            else
            {
                request[0] = 0x18;
                request[1] = 0xDB;
                request[2] = 0x33;
                request[3] = 0xF1;
            }
            request[4] = pid.Sid;
            request[5] = pid.Mode;
            request[6] = pid.Pid;
            // The rest (request[7]..request[11]) are already 0x00 by default
            return request;
        }

        private void RefreshFuelDisplay(bool recordHistory)
        {
            var snapshot = _samples.Snapshot(_responseSource.SelectedItem as string, _timestamp());
            foreach (var definition in ObdPids)
            {
                PidDisplayControl control;
                if (_pidControls.TryGetValue(definition.Pid, out control))
                {
                    double? value = snapshot.Value(definition.Pid);
                    control.ValueText = !definition.Enabled ? "Disabled" : value.HasValue
                        ? value.Value.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)
                        : "Unknown / stale";
                }
            }
            if (recordHistory)
            {
                var enabled = new HashSet<byte>(ObdPids.Where(p => p.Enabled).Select(p => p.Pid));
                for (int bank = 1; bank <= 2; bank++)
                {
                    double throttle, rpm, total;
                    if (!snapshot.TryBank(bank, enabled, out throttle, out rpm, out total)) continue;
                    int tBin = Math.Min((int)(throttle / 10.0), ThrottleBins - 1);
                    int rBin = Math.Min((int)(rpm / 500.0), RpmBins - 1);
                    (bank == 1 ? trimGridBank1 : trimGridBank2)[tBin, rBin] = total;
                }
            }
            UpdateTrimGridDisplay();
        }

        private void UpdateTrimGridDisplay()
        {
            UpdateSingleTrimGridDisplay(dgvTrimGridBank1, trimGridBank1, "Bank 1");
            UpdateSingleTrimGridDisplay(dgvTrimGridBank2, trimGridBank2, "Bank 2");
        }

        private void UpdateSingleTrimGridDisplay(DataGridView dgv, double?[,] grid, string bankLabel)
        {
            if (dgv.InvokeRequired)
            {
                dgv.Invoke(new Action(() => UpdateSingleTrimGridDisplay(dgv, grid, bankLabel)));
                return;
            }

            dgv.SuspendLayout();

            int cellHeight = 40;
            int cellWidth = (int)(cellHeight);

            // Setup columns if not already done
            if (dgv.ColumnCount != RpmBins)
            {
                dgv.Columns.Clear();
                for (int r = 0; r < RpmBins; r++)
                {
                    int rpmStart = r * 500;
                    int rpmEnd = (r + 1) * 500;
                    dgv.Columns.Add($"rpm{r}", $"{rpmStart}");
                    dgv.Columns[r].Width = cellWidth;
                }
            }

            // Setup rows if not already done
            if (dgv.RowCount != ThrottleBins)
            {
                dgv.Rows.Clear();
                for (int t = 0; t < ThrottleBins; t++)
                {
                    int binIdx = ThrottleBins - 1 - t; // Flip: 0=100%, 9=0%
                    int tpStart = binIdx * 10;
                    int tpEnd = (binIdx + 1) * 10;
                    dgv.Rows.Add();
                    dgv.Rows[t].HeaderCell.Value = $"{tpStart}%";
                }
            }

            dgv.RowTemplate.Height = cellHeight;

            // Fill grid (flip Y)
            for (int t = 0; t < ThrottleBins; t++)
            {
                int binIdx = ThrottleBins - 1 - t; // Flip: 0=100%, 9=0%
                for (int r = 0; r < RpmBins; r++)
                {
                    double? dbl = grid[binIdx, r];
                    int? val = dbl.HasValue ? (int?)dbl : null;

                    if (val.HasValue && val < -99) val = null;
                    if (val.HasValue && val > 99) val = null;

                    dgv.Rows[t].Cells[r].Value = $"{val}";
                    ;
                }
            }

            dgv.ResumeLayout();
        }
        private void TrimGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            var dgv = sender as DataGridView;
            if (dgv == null) return;

            // Only color data cells, not headers
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            var value = dgv.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;
            if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
                return;

            if (double.TryParse(value.ToString(), out double trim))
            {
                // Good: -5% to +5% (green)
                if (trim >= -8 && trim <= 8)
                {
                    e.CellStyle.BackColor = Color.FromArgb(60, 200, 60); // Green
                    e.CellStyle.ForeColor = Color.Black;
                }
                // Marginal: -10% to -5% or 5% to 10% (yellow)
                else if ((trim >= -13 && trim < -8) || (trim > 8 && trim <= 13))
                {
                    e.CellStyle.BackColor = Color.FromArgb(255, 220, 60); // Yellow
                    e.CellStyle.ForeColor = Color.Black;
                }
                // Bad: < -10% or > 10% (red)
                else
                {
                    e.CellStyle.BackColor = Color.FromArgb(220, 60, 60); // Red
                    e.CellStyle.ForeColor = Color.White;
                }
            }
        }

        private void TrimGrid_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            var dgv = sender as DataGridView;
            if (dgv == null) return;

            // Only paint data cells, not headers
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            // Paint everything as normal
            e.Paint(e.ClipBounds, DataGridViewPaintParts.All & ~DataGridViewPaintParts.Focus);

            // If this cell is selected, draw a blue border
            if (dgv.CurrentCell != null && e.RowIndex == dgv.CurrentCell.RowIndex && e.ColumnIndex == dgv.CurrentCell.ColumnIndex)
            {
                dgv.CurrentCell.Selected = false;
                dgv.CurrentCell.Style.SelectionBackColor = Color.FromArgb(0, 10, 10, 10);
            }

            e.Handled = true;
        }
        public void StartListening()
        {
            if (j2534Manager.CaptureOnlyMode) return;
            if (_ownsReceiveChannel)
            {
                if (_cts != null && !_cts.IsCancellationRequested &&
                    _monitorThread != null && _monitorThread.IsAlive &&
                    _pollingThread != null && _pollingThread.IsAlive) return;
                // Retire both workers and filters before replacing any session field.
                StopListening();
                if (_ownsReceiveChannel) return;
            }
            StartApiAndThreads();
        }

        public void StopListening()
        {
            if (!_ownsReceiveChannel) return;
            _sessionReport.Stop(_timestamp(), DateTime.UtcNow, "StopListening requested");
            Interlocked.Increment(ref _displayGeneration);
            DiscardPendingSamples(FuelTrimEvidenceCounter.InactiveOrGenerationDiscarded);
            _samples.Clear();
            RefreshFuelDisplay(false);
            _cts?.Cancel();
            // Do not release the exclusive reader until both worker threads exit.
            bool pollingStopped = ChannelLifecyclePolicy.RequestStopAndWait(_pollingThread, _cts, 3000);
            bool monitorStopped = ChannelLifecyclePolicy.RequestStopAndWait(_monitorThread, _cts, 3000);
            if (!pollingStopped || !monitorStopped)
            {
                _sessionReport.SetStatus("Cleanup pending", "Worker did not exit", DateTime.UtcNow);
                UpdateSessionHealth();
                _sessionReport.Event("StopPending", "Worker did not exit; receive ownership retained", DateTime.UtcNow);
                Debug.WriteLine("Fuel trim receive shutdown pending; retaining channel ownership.");
                return;
            }
            _pollingThread = null;
            _monitorThread = null;
            try
            {
                if (j2534Manager.Channel != null && !j2534Manager.Channel.IsDisposed)
                    j2534Manager.Channel.ClearMsgFilters();
            }
            catch (Exception ex)
            {
                _sessionReport.SetStatus("Cleanup pending", ex.Message, DateTime.UtcNow);
                UpdateSessionHealth();
                _sessionReport.Event("CleanupError", ex.ToString(), DateTime.UtcNow);
                Debug.WriteLine("Fuel trim filter cleanup failed: " + ex);
                return;
            }
            _pollReplyGate?.Dispose();
            _pollReplyGate = null;
            _cts?.Dispose();
            _cts = null;
            _ownsReceiveChannel = false;
            j2534Manager.ReceiveGate.Release(ReceiveOwner);
            _sessionReport.Event("StopCompleted", "Workers joined; filters cleared; receive ownership released", DateTime.UtcNow);
            UpdateSessionHealth();
        }
    }
}

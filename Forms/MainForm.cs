// MainForm.cs
using System;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.Remoting.Channels;
using System.Text;
using System.Windows.Forms;
using SAE.J2534;

namespace J2534Diag
{
    public partial class MainForm : Form
    {
        private J2534Manager j2534Manager;
        private VehicleTabForm vehicleTabForm;
        private FuelTrimForm fuelTrimForm;
        private CanListenerForm canListenerForm;
        private MisfireForm misfireForm;
        private SavedSessionReviewForm _savedSessionReview;
        private GmModuleReviewForm _moduleReview;
        private Action _disconnectForClose;
        private Action<Exception> _reportCloseFailure;

        public MainForm()
        {
            InitializeComponent();
            _disconnectForClose = () =>
            {
                try
                {
                    if (j2534Manager?.HasConnectionOrSelection == true) j2534Manager.Disconnect();
                }
                finally { vehicleTabForm?.RefreshConnectionControls(); }
            };
            _reportCloseFailure = ex => MessageBox.Show(
                "The connection could not close safely. The application and report remain open.\n" + ex.Message,
                "Close incomplete", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Text = "J2534Diag " + BuildIdentity.Description;
            MinimumSize = new System.Drawing.Size(680, 500);
            var savedTab = new TabPage("Saved session") { Name = "tabSavedSession" };
            tabControl1.TabPages.Add(savedTab);
            _savedSessionReview = new SavedSessionReviewForm { TopLevel = false, Dock = DockStyle.Fill,
                FormBorderStyle = FormBorderStyle.None };
            savedTab.Controls.Add(_savedSessionReview);
            _savedSessionReview.Show();
            var moduleTab=new TabPage("GM module evidence") {Name="tabGmModuleEvidence"};
            _moduleReview=new GmModuleReviewForm {TopLevel=false,Dock=DockStyle.Fill,FormBorderStyle=FormBorderStyle.None};
            moduleTab.Controls.Add(_moduleReview);tabControl1.TabPages.Add(moduleTab);_moduleReview.Show();
        }

        public void UpdateSelectedVehicle(bool connected, string vin)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => UpdateSelectedVehicle(connected, vin)));
                return;
            }

            if (!connected)
            {
                selectedVehicleControl.SetVehicle(false, "", "");
                return;
            }

            if (string.IsNullOrEmpty(vin))
            {
                selectedVehicleControl.SetVehicle(true, "",
                    j2534Manager?.CaptureOnlyMode == true
                        ? "Capture-only: VIN intentionally not requested"
                        : "VIN unavailable");
                return;
            }

            var sb = new StringBuilder();

            var vehicle = VinDecoder.DecodeVin(vin);
            var space = " ";

            var sbEngine = new StringBuilder();
            if (!string.IsNullOrEmpty(vehicle.EngineCylinders))
            {
                sbEngine.Append(vehicle.EngineCylinders).Append(" Cyl, ");
            }

            if (!string.IsNullOrEmpty(vehicle.DisplacementL))
            {
                sbEngine.Append(vehicle.DisplacementL).Append(" L, ");
            }

            if (!string.IsNullOrEmpty(vehicle.EngineHP))
            {
                sbEngine.Append(vehicle.EngineHP).Append(" HP, ");
            }


            if (!string.IsNullOrEmpty(vehicle.ModelYear))
            {
                sb.Append(vehicle.ModelYear).Append(space);
            }

            if (!string.IsNullOrEmpty(vehicle.Make))
            {
                sb.Append(vehicle.Make).Append(space);
            }

            if (!string.IsNullOrEmpty(vehicle.Model))
            {
                sb.Append(vehicle.Model).Append(space);
            }

            if (!string.IsNullOrEmpty(vehicle.Series))
            {
                sb.Append(vehicle.Series).Append(space);
            }

            if (sbEngine.Length > 0)
            {
                sb.Append(" (").Append(sbEngine.ToString().TrimEnd(new char[] { ',', ' '})).Append(")");
            }

            selectedVehicleControl.SetVehicle(connected, vin, sb.ToString());
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            try
            {
                j2534Manager = new J2534Manager(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize J2534 Manager: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                vehicleTabForm = new VehicleTabForm(this, j2534Manager) { TopLevel = false, Dock = DockStyle.Fill, FormBorderStyle = FormBorderStyle.None };
                fuelTrimForm = new FuelTrimForm(j2534Manager) { TopLevel = false, Dock = DockStyle.Fill, FormBorderStyle = FormBorderStyle.None };
                canListenerForm = new CanListenerForm(j2534Manager) { TopLevel = false, Dock = DockStyle.Fill, FormBorderStyle = FormBorderStyle.None };
                misfireForm = new MisfireForm(j2534Manager) { TopLevel = false, Dock = DockStyle.Fill, FormBorderStyle = FormBorderStyle.None };
                tabControl1.TabPages["tabVehicle"].Controls.Add(vehicleTabForm);
                tabControl1.TabPages["tabFuelTrim"].Controls.Add(fuelTrimForm);
                tabControl1.TabPages["tabCanListener"].Controls.Add(canListenerForm);
                tabControl1.TabPages["tabMisfireMonitor"].Controls.Add(misfireForm);

                vehicleTabForm.Show();
                fuelTrimForm.Show();
                canListenerForm.Show();
                misfireForm.Show();
                // Intercept navigation BEFORE the selected page changes.
                // A blocked CAN receive/write shutdown must retain its visible tab.
                tabControl1.Selecting += TabControl_SelectingWithCaptureGuard;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize Program: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if(_moduleReview!=null && _moduleReview.WorkerActive) {
                e.Cancel=true;_moduleReview.StopForHostClose(()=>{if(!IsDisposed)Close();});return;
            }
            // Stop in-process readers before disposing the shared J2534 channel.
            // A blocked driver read retains ownership; keep the application open
            // rather than unloading the driver beneath an active worker.
            if (canListenerForm != null && !canListenerForm.PrepareToClose())
            {
                e.Cancel = true;
                return;
            }
            fuelTrimForm?.StopListening();
            misfireForm?.StopListening();
            if (j2534Manager?.ReceiveGate.CurrentOwner != null)
            {
                e.Cancel = true;
                _reportCloseFailure(new InvalidOperationException(
                    "The J2534 channel is still owned by " + j2534Manager.ReceiveGate.CurrentOwner +
                    ". Close the active diagnostic session before exiting."));
                return;
            }
            // Mode06 cancellation/save failure must keep the app and connection alive.
            if (misfireForm != null && !misfireForm.ConfirmMode6ReportBeforeClose())
            { e.Cancel = true; return; }
            try
            {
                if (fuelTrimForm != null)
                {
                    if (!fuelTrimForm.ConfirmReportForApplicationClose(_disconnectForClose,
                        j2534Manager?.HasConnectionOrSelection == true))
                    {
                        e.Cancel = true;
                        return;
                    }
                }
                else _disconnectForClose();
            }
            catch (Exception ex)
            {
                e.Cancel = true;
                _reportCloseFailure(ex);
                return;
            }
            // Cleanup has already completed before any close-time snapshot.
            // A second Dispose/Disconnect here would create events after saving.
            base.OnFormClosing(e);
        }

        private void TabControl_SelectingWithCaptureGuard(object sender, TabControlCancelEventArgs e)
        {
            if (canListenerForm == null || e.TabPage == null) return;
            if (tabControl1.SelectedTab == tabControl1.TabPages["tabCanListener"] &&
                e.TabPage != tabControl1.TabPages["tabCanListener"] &&
                !canListenerForm.StopListening())
            {
                // StopListening retains the receive lease on worker/writer/filter
                // cleanup failure. Do not leave the capture tab until retry succeeds.
                e.Cancel = true;
            }
        }

        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            //vehicleTabForm?.StopListening();
            fuelTrimForm?.StopListening();
            canListenerForm?.StopListening();
            misfireForm?.StopListening();

            // Capture-only is a distinct connection state. The fuel trim and
            // misfire tabs issue outbound diagnostic requests, so neither may
            // automatically start after selecting those tabs.
            if (j2534Manager?.CaptureOnlyMode == true)
            {
                if (tabControl1.SelectedTab == tabControl1.TabPages["tabFuelTrim"] ||
                    tabControl1.SelectedTab == tabControl1.TabPages["tabMisfireMonitor"])
                    MessageBox.Show(
                        "Capture-only connection is active. This tab requires diagnostic requests and will not poll the vehicle.\n" +
                        "Use CAN Listener for capture, or explicitly reconnect in active diagnostics mode.",
                        "Capture-only mode", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (tabControl1.SelectedTab == tabControl1.TabPages["tabFuelTrim"])
            {
                fuelTrimForm.StartListening();
            }
            else if (tabControl1.SelectedTab == tabControl1.TabPages["tabMisfireMonitor"])
            {
                misfireForm.StartListening();
            }
        }
    }
}

using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace J2534Diag
{
    // No J2534 manager or transport dependency. Opening reports never resumes polling.
    public sealed class Mode6ReportReviewForm : Form
    {
        private readonly ComboBox _sources=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=150};
        private readonly ComboBox _monitors=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=130};
        private readonly TextBox _find=new TextBox{Width=180};
        private readonly TextBox _provenance=new TextBox{Dock=DockStyle.Fill,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical};
        private readonly TextBox _detail=new TextBox{Dock=DockStyle.Fill,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Both,WordWrap=false};
        private readonly Label _status=new Label{Dock=DockStyle.Fill,AutoEllipsis=true,Text="Choose a Mode06 report. No ECU requests."};
        private readonly DataGridView _grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,
            AllowUserToDeleteRows=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false};
        private Mode6ReportFile _file;
        private bool _loading;
        public Mode6ReportReviewForm()
        {
            Text="Saved Mode06 report — offline review";Size=new Size(1100,740);MinimumSize=new Size(700,500);
            var toolbar=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
            var open=new Button{Text="Open Mode06 report...",AutoSize=true};
            toolbar.Controls.Add(open);toolbar.Controls.Add(_sources);toolbar.Controls.Add(_monitors);
            toolbar.Controls.Add(new Label{Text="Find:",AutoSize=true,Margin=new Padding(5,8,3,3)});toolbar.Controls.Add(_find);
            var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(6)};
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,120));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,140));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
            layout.Controls.Add(toolbar,0,0);layout.Controls.Add(_provenance,0,1);layout.Controls.Add(_grid,0,2);layout.Controls.Add(_detail,0,3);layout.Controls.Add(_status,0,4);Controls.Add(layout);
            _provenance.Text="Historical Mode06 evidence only. Advertised support does not validate TID/scaling, cylinder mapping or diagnosis.\r\nThe scalar CSV viewer remains separate.";
            open.Click+=(sender,e)=>{using(var dialog=new OpenFileDialog{Filter="Mode06 report (*.mode6.json)|*.mode6.json|JSON files (*.json)|*.json",CheckFileExists=true,Multiselect=false})
            {if(dialog.ShowDialog(this)!=DialogResult.OK)return;try{LoadReport(dialog.FileName);}catch(Exception error){MessageBox.Show(this,"Could not open report: "+error.Message,"Mode06 report",MessageBoxButtons.OK,MessageBoxIcon.Error);}}};
            _sources.SelectedIndexChanged+=(sender,e)=>RefreshRows();_monitors.SelectedIndexChanged+=(sender,e)=>RefreshRows();_find.TextChanged+=(sender,e)=>RefreshRows();
            _grid.CurrentCellChanged+=(sender,e)=>ShowDetails();
        }
        internal void LoadReport(string path)
        {
            var next=Mode6ReportFile.Read(path); // Parse first: failure retains previous document and filters.
            _loading=true;
            try
            {
                _file=next;_sources.Items.Clear();_sources.Items.Add("All sources");
                _sources.Items.AddRange(next.Document.Rows.Where(r=>r.Source.HasValue).Select(r=>"0x"+r.Source.Value.ToString("X")).Distinct().Cast<object>().ToArray());
                _monitors.Items.Clear();_monitors.Items.Add("All monitors");
                _monitors.Items.AddRange(next.Document.Rows.Where(r=>r.MonitorId.HasValue).Select(r=>"0x"+r.MonitorId.Value.ToString("X2")).Distinct().Cast<object>().ToArray());
                _sources.SelectedIndex=0;_monitors.SelectedIndex=0;_find.Clear();
                var d=next.Document;
                _provenance.Text="File: "+next.SourcePath+"\r\nFile SHA-256: "+next.SourceSha256+
                    "\r\nRecorded exporter: "+d.ExporterBuild+" / "+d.ExporterCommit+" | EXE SHA-256 (claim): "+d.ExporterExeSha256+
                    "\r\nSession: "+d.SessionId+" | Started UTC: "+d.StartedUtc+" | Snapshot UTC: "+d.SnapshotUtc+
                    "\r\nContext (claim): "+d.ConnectionContext+" | VIN (claim): "+d.Vin+" | Status: "+d.SessionStatus+
                    "\r\nRevision: "+d.Revision+" | Discarded events: "+d.DiscardedEvents+" | Historical evidence; exporter identity/vehicle interpretation not authenticated.";
            }
            finally{_loading=false;}
            RefreshRows();
        }
        private void RefreshRows()
        {
            if(_loading || _file==null)return;
            var table=new DataTable();foreach(var name in new[]{"Record","Utc","Event","Source","MID","TID","Scaling","Bitmap","Raw value","Raw minimum","Raw maximum","Detail"})table.Columns.Add(name);
            foreach(var row in _file.Document.Rows.Where(r=>(_sources.SelectedIndex<=0 || (r.Source.HasValue && "0x"+r.Source.Value.ToString("X")==Convert.ToString(_sources.SelectedItem))) &&
                (_monitors.SelectedIndex<=0 || (r.MonitorId.HasValue && "0x"+r.MonitorId.Value.ToString("X2")==Convert.ToString(_monitors.SelectedItem))) &&
                r.SearchText.IndexOf(_find.Text,StringComparison.OrdinalIgnoreCase)>=0))
                table.Rows.Add(row.Sequence,row.Utc,row.Event,row.Source.HasValue?"0x"+row.Source.Value.ToString("X"):"",Hex(row.MonitorId),Hex(row.TestId),Hex(row.ScalingId),
                    row.Bitmap.HasValue?row.Bitmap.Value.ToString("X8"):"",row.RawValue,row.RawMinimum,row.RawMaximum,row.Detail);
            var old=_grid.DataSource as DataTable;_grid.DataSource=table;old?.Dispose();
            foreach(DataGridViewColumn column in _grid.Columns){column.SortMode=DataGridViewColumnSortMode.NotSortable;column.Width=column.Name=="Detail"?350:120;}
            if(_grid.Columns.Count>0){_grid.Columns[0].Frozen=true;_grid.Columns[0].Width=60;}
            _status.Text=table.Rows.Count+" of "+_file.Document.Rows.Count+" saved records | Original order | No ECU requests";ShowDetails();
        }
        private static string Hex(byte? value)=>value.HasValue?"0x"+value.Value.ToString("X2"):"";
        private void ShowDetails()
        {
            int id;if(_loading || _file==null || _grid.CurrentRow==null || !int.TryParse(Convert.ToString(_grid.CurrentRow.Cells[0].Value),out id) || id<1 || id>_file.Document.Rows.Count){_detail.Clear();return;}
            var row=_file.Document.Rows[id-1];
            _detail.Text="Source record "+row.Sequence+"\r\n"+row.SearchText+"\r\nRaw application payload / request frame: "+row.PayloadHex+
                "\r\nSaved claims only. No pass/fail diagnosis, supported TID or vehicle calibration is inferred.";
        }
        protected override void Dispose(bool disposing)
        {if(disposing)(_grid.DataSource as DataTable)?.Dispose();base.Dispose(disposing);}
    }
}

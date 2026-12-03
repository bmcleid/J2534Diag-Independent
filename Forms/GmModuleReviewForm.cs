using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace J2534Diag
{
    public sealed class GmModuleReviewForm : Form
    {
        private readonly TextBox _detail=new TextBox {Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false};
        private readonly Button _save=new Button {Text="Export review...",AutoSize=true,Enabled=false};
        private GmModuleEvidenceFile _file;
        public GmModuleReviewForm()
        {
            Text="GM module evidence — offline";
            var bar=new FlowLayoutPanel {Dock=DockStyle.Top,AutoSize=true};
            var open=new Button {Text="Open module evidence...",AutoSize=true};
            var physical=new Button {Text="Live module reads — not qualified",AutoSize=true,Enabled=false};
            var notice=new Label {Dock=DockStyle.Top,AutoSize=true,Text="Offline BCM / EBCM / AFL / parking-brake evidence. AWD and other module readers are not implemented. No vehicle communication."};
            bar.Controls.Add(open);bar.Controls.Add(_save);bar.Controls.Add(physical);
            Controls.Add(_detail);Controls.Add(notice);Controls.Add(bar);
            open.Click+=(s,e)=> {using(var dialog=new OpenFileDialog {Filter="Module evidence (*.module.txt)|*.module.txt"}) {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                try {LoadEvidence(dialog.FileName);} catch(Exception error) {ClearEvidence();MessageBox.Show(this,error.Message,"Evidence rejected",MessageBoxButtons.OK,MessageBoxIcon.Error);}
            }};
            _save.Click+=(s,e)=> {if(_file==null)return;using(var dialog=new SaveFileDialog {Filter="Review text (*.txt)|*.txt",DefaultExt="txt"}) {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                try {
                    ExportReviewTo(dialog.FileName);
                } catch(Exception error) {MessageBox.Show(this,error.Message,"Export failed",MessageBoxButtons.OK,MessageBoxIcon.Error);}
            }};
        }
        internal void LoadEvidence(string path)
        {
            ClearEvidence();
            var file=GmModuleEvidenceFile.Read(path);
            _detail.Text=file.ReviewText();_file=file;_save.Enabled=true;
        }
        private void ClearEvidence() {_file=null;_save.Enabled=false;_detail.Clear();}
        internal void ExportReviewTo(string path)
        {
            if(_file==null)throw new InvalidOperationException("Open evidence before exporting.");
            if(string.Equals(Path.GetFullPath(path),_file.SourcePath,StringComparison.OrdinalIgnoreCase))
                throw new IOException("Choose a different file to preserve the original evidence.");
            File.WriteAllText(path,_file.ReviewText(),new UTF8Encoding(false));
        }
    }
}

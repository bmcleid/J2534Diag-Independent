using System;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
public static class DetailSelectionWitness
{
    [STAThread] public static int Main(string[] args)
    {
        try
        {
            Application.EnableVisualStyles();var assembly=Assembly.LoadFrom(args[0]);
            var form=(Form)Activator.CreateInstance(assembly.GetType("J2534Diag.Mode6ReportReviewForm"));
            const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
            using(form)
            {
                form.Show();Application.DoEvents();form.GetType().GetMethod("LoadReport",flags).Invoke(form,new object[]{args[1]});
                var grid=(DataGridView)form.GetType().GetField("_grid",flags).GetValue(form);
                var details=(TextBox)form.GetType().GetField("_detail",flags).GetValue(form);
                int index=grid.Rows.Cast<DataGridViewRow>().First(r=>Convert.ToString(r.Cells["Event"].Value)=="Result" && Convert.ToString(r.Cells["Raw value"].Value)=="0").Index;
                grid.CurrentCell=grid.Rows[index].Cells[0];Application.DoEvents();
                string automatic=details.Text;Console.WriteLine("Selected record="+grid.CurrentRow.Cells[0].Value+"; automatic details="+automatic);
                form.GetType().GetMethod("ShowDetails",flags).Invoke(form,null);
                string refreshed=details.Text;Console.WriteLine("Explicit refresh details="+refreshed);
                if(automatic.Contains("46A2") || !refreshed.Contains("46A2"))throw new Exception("Expected event-ordering defect not reproduced");
                Console.WriteLine("PASS exact first-R32 defect witness: stale selection detail, raw payload itself retained");form.Close();return 0;
            }
        }
        catch(Exception error){Console.Error.WriteLine(error);return 1;}
    }
}

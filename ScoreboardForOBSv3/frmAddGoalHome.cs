using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ScoreboardForOBSv3
{
    public partial class frmAddGoalHome : Form
    {
        // expose selected scorer/assist for external callers
        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string SelectedScorer => cmbGoalScorer?.SelectedItem?.ToString() ?? string.Empty;

        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string SelectedAssist => cmbGoalAssist?.SelectedItem?.ToString() ?? string.Empty;

        public frmAddGoalHome()
        {
            InitializeComponent();
            cmbGoalScorer.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbGoalAssist.DropDownStyle = ComboBoxStyle.DropDownList;
            btnOk.Click += BtnOk_Click;
            btnCancel.Click += (s, e) => this.DialogResult = DialogResult.Cancel;
            // sync checkbox with main form setting when the dialog is shown (Owner is set at ShowDialog)
            this.Load += frmAddGoalHome_Load;
        }

        private void BtnOk_Click(object? sender, EventArgs e)
        {
            try
            {
                string scorer = cmbGoalScorer.SelectedItem?.ToString() ?? string.Empty;
                string assist = cmbGoalAssist.SelectedItem?.ToString() ?? string.Empty;
                string folder = AppDomain.CurrentDomain.BaseDirectory;
                // if the main form provides obsWriter.CurrentFolder, caller will write the file; but write here to be safe
                try { Directory.CreateDirectory(folder); } catch { }
                string path = Path.Combine(folder, "lastgoalhome.txt");
                using (var sw = new StreamWriter(path, false))
                {
                    sw.WriteLine("Scorer: " + scorer);
                    sw.WriteLine("Assist: " + assist);
                    sw.WriteLine("Timestamp: " + DateTime.UtcNow.ToString("o"));
                }
            }
            catch { }

            this.DialogResult = DialogResult.OK;
        }

        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public List<(string Number, string Name)> PlayerList { get; set; } = new List<(string, string)>();

        private void frmAddGoalHome_Load(object sender, EventArgs e)
        {
            try
            {
                cmbGoalScorer.Items.Clear();
                cmbGoalAssist.Items.Clear();
                foreach (var p in PlayerList)
                {
                    var display = string.IsNullOrWhiteSpace(p.Name) ? p.Number : $"{p.Number} {p.Name}";
                    cmbGoalScorer.Items.Add(display);
                    cmbGoalAssist.Items.Add(display);
                }
                // make scorer and assist optional by allowing an empty selection at top
                cmbGoalScorer.Items.Insert(0, string.Empty);
                cmbGoalAssist.Items.Insert(0, string.Empty);
                if (cmbGoalScorer.Items.Count > 0) cmbGoalScorer.SelectedIndex = 0;
                if (cmbGoalAssist.Items.Count > 0) cmbGoalAssist.SelectedIndex = 0;
            }
            catch { }
        }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ScoreboardForOBSv3
{
    public partial class frmAddPenalty : Form
    {
        // list of players passed from main form: tuple of number and name
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public List<(string Number, string Name)> PlayerList { get; set; } = new List<(string, string)>();

        // expose selected player as convenience
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SelectedPlayerNumber
        {
            get
            {
                if (cmbPlayers != null && cmbPlayers.SelectedItem is string s)
                {
                    var parts = s.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                    return parts.Length > 0 ? parts[0] : string.Empty;
                }
                return txtPlayerNumber.Text;
            }
            set
            {
                txtPlayerNumber.Text = value;
            }
        }
        public frmAddPenalty()
        {
            InitializeComponent();
            // start with Minor Penalty as default type; player field stays empty
            cmbPenaltyType.Text = "Minor Penalty";
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public System.Collections.Generic.List<(int Minutes, int Seconds)> MinorPresets { get; set; } = new System.Collections.Generic.List<(int, int)>() { (1, 30), (20, 0) };

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public System.Collections.Generic.List<(int Minutes, int Seconds)> MajorPresets { get; set; } = new System.Collections.Generic.List<(int, int)>() { (4, 0), (5, 0), (10, 0) };

        // defaults provided by main form
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int MinorDefaultMinutes { get; set; } = 1;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int MinorDefaultSeconds { get; set; } = 30;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int MajorDefaultMinutes { get; set; } = 5;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int MajorDefaultSeconds { get; set; } = 0;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PlayerNumber
        {
            get { return txtPlayerNumber.Text; }
            set { txtPlayerNumber.Text = value; }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PenaltyType
        {
            get { return cmbPenaltyType.Text; }
            set { cmbPenaltyType.Text = value; }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Minutes
        {
            get { return (int)numMinutes.Value; }
            set { numMinutes.Value = value; }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Seconds
        {
            get { return (int)numSeconds.Value; }
            set { numSeconds.Value = value; }
        }

        private void txtPlayerNumber_TextChanged(object sender, EventArgs e)
        {

        }

        private void cmbPenaltyType_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                int min = 0, sec = 0;
                switch (cmbPenaltyType.Text)
                {
                    case "Minor Penalty":
                        min = MinorDefaultMinutes;
                        sec = MinorDefaultSeconds;
                        break;

                    case "Double Minor Penalty":
                        // double the minor penalty configured in setup
                        int minorTotal = MinorDefaultMinutes * 60 + MinorDefaultSeconds;
                        int doubleTotal = minorTotal * 2;
                        min = doubleTotal / 60;
                        sec = doubleTotal % 60;
                        break;

                    case "Major Penalty":
                        min = MajorDefaultMinutes;
                        sec = MajorDefaultSeconds;
                        break;

                    case "NONE":
                    default:
                        min = 0;
                        sec = 0;
                        break;
                }

                numMinutes.Value = Math.Min(numMinutes.Maximum, Math.Max(numMinutes.Minimum, min));
                numSeconds.Value = Math.Min(numSeconds.Maximum, Math.Max(numSeconds.Minimum, sec));
            }
            catch
            {
                // ignore invalid numeric operations
            }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void frmAddPenalty_Load(object sender, EventArgs e)
        {
            // populate players combobox from PlayerList
            try
            {
                if (cmbPlayers != null && PlayerList != null)
                {
                    cmbPlayers.Items.Clear();
                    foreach (var p in PlayerList)
                    {
                        var display = string.IsNullOrWhiteSpace(p.Name) ? p.Number : $"{p.Number} {p.Name}";
                        cmbPlayers.Items.Add(display);
                    }
                    // do not pre-select a player or penalty type when dialog opens; leave fields empty
                    cmbPlayers.SelectedIndex = -1;
                    txtPlayerNumber.Text = string.Empty;
                }
            }
            catch
            {
            }
        }

        private void btnMinorPreset1_Click(object sender, EventArgs e)
        {
            SetMinorPreset(1, 30);
        }
        // preset button handlers removed - no-op

        private void SetMinorPreset(int m, int s)
        {
            try
            {
                numMinutes.Value = Math.Min(numMinutes.Maximum, Math.Max(numMinutes.Minimum, m));
                numSeconds.Value = Math.Min(numSeconds.Maximum, Math.Max(numSeconds.Minimum, s));
            }
            catch { }
        }

        private void SetMajorPreset(int m, int s)
        {
            try
            {
                numMinutes.Value = Math.Min(numMinutes.Maximum, Math.Max(numMinutes.Minimum, m));
                numSeconds.Value = Math.Min(numSeconds.Maximum, Math.Max(numSeconds.Minimum, s));
            }
            catch { }
        }

        private void cmbPlayers_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                if (cmbPlayers.SelectedItem is string s)
                {
                    var parts = s.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length > 0)
                    {
                        txtPlayerNumber.Text = parts[0];
                    }
                }
            }
            catch { }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Abort;
            this.Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void chkEnableAutoWritePenalty_CheckedChanged(object sender, EventArgs e)
        {

        }
    }
}

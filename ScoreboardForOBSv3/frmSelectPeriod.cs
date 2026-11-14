using System;
using System.Windows.Forms;

namespace ScoreboardForOBSv3
{
    public partial class frmSelectPeriod : Form
    {
        public frmSelectPeriod()
        {
            InitializeComponent();

            cmbPeriod.SelectedIndex = 0;

            btnSave.Click += btnSave_Click;
            btnCancel.Click += btnCancel_Click;
        }

        public string SelectedPeriod
        {
            get
            {
                return cmbPeriod.Text;
            }
        }

        public bool ResetClock
        {
            get
            {
                return chkResetClock.Checked;
            }
        }

        private void btnSave_Click(object? sender, EventArgs e)
        {
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void btnCancel_Click(object? sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }
    }
}
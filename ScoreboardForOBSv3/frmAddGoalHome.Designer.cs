using System;
using System.Windows.Forms;
using System.Drawing;

namespace ScoreboardForOBSv3
{
    partial class frmAddGoalHome
    {
        private void InitializeComponent()
        {
            lblScorer = new Label();
            cmbGoalScorer = new ComboBox();
            lblAssist = new Label();
            cmbGoalAssist = new ComboBox();
            btnOk = new Button();
            btnCancel = new Button();
            SuspendLayout();
            // 
            // lblScorer
            // 
            lblScorer.AutoSize = true;
            lblScorer.ForeColor = Color.Black;
            lblScorer.Location = new Point(12, 12);
            lblScorer.Name = "lblScorer";
            lblScorer.Size = new Size(40, 15);
            lblScorer.TabIndex = 0;
            lblScorer.Text = "Scorer";
            // 
            // cmbGoalScorer
            // 
            cmbGoalScorer.BackColor = Color.White;
            cmbGoalScorer.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbGoalScorer.Font = new Font("Segoe UI", 12F);
            cmbGoalScorer.ForeColor = Color.Black;
            cmbGoalScorer.FormattingEnabled = true;
            cmbGoalScorer.Location = new Point(12, 30);
            cmbGoalScorer.Name = "cmbGoalScorer";
            cmbGoalScorer.Size = new Size(260, 29);
            cmbGoalScorer.TabIndex = 1;
            // 
            // lblAssist
            // 
            lblAssist.AutoSize = true;
            lblAssist.ForeColor = Color.Black;
            lblAssist.Location = new Point(12, 62);
            lblAssist.Name = "lblAssist";
            lblAssist.Size = new Size(37, 15);
            lblAssist.TabIndex = 2;
            lblAssist.Text = "Assist";
            // 
            // cmbGoalAssist
            // 
            cmbGoalAssist.BackColor = Color.White;
            cmbGoalAssist.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbGoalAssist.Font = new Font("Segoe UI", 12F);
            cmbGoalAssist.ForeColor = Color.Black;
            cmbGoalAssist.FormattingEnabled = true;
            cmbGoalAssist.Location = new Point(12, 80);
            cmbGoalAssist.Name = "cmbGoalAssist";
            cmbGoalAssist.Size = new Size(260, 29);
            cmbGoalAssist.TabIndex = 3;
            // 
            // btnOk
            // 
            btnOk.Location = new Point(38, 120);
            btnOk.Name = "btnOk";
            btnOk.Size = new Size(109, 25);
            btnOk.TabIndex = 4;
            btnOk.Text = "OK";
            btnOk.UseVisualStyleBackColor = true;
            // 
            // btnCancel
            // 
            btnCancel.Location = new Point(165, 120);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(75, 25);
            btnCancel.TabIndex = 5;
            btnCancel.Text = "Cancel";
            btnCancel.UseVisualStyleBackColor = true;
            // 
            // frmAddGoalHome
            // 
            BackColor = Color.DarkSeaGreen;
            ClientSize = new Size(284, 163);
            Controls.Add(lblScorer);
            Controls.Add(cmbGoalScorer);
            Controls.Add(lblAssist);
            Controls.Add(cmbGoalAssist);
            Controls.Add(btnOk);
            Controls.Add(btnCancel);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "frmAddGoalHome";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Add Goal - Home";
            ResumeLayout(false);
            PerformLayout();
        }

        private Label lblScorer;
        private ComboBox cmbGoalScorer;
        private Label lblAssist;
        private ComboBox cmbGoalAssist;
        private Button btnOk;
        private Button btnCancel;
    }
}

namespace ScoreboardForOBSv3
{
    partial class frmSelectPeriod
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            cmbPeriod = new ComboBox();
            lblSelectPeriod = new Label();
            chkResetClock = new CheckBox();
            btnSave = new Button();
            btnCancel = new Button();
            SuspendLayout();
            // 
            // cmbPeriod
            // 
            cmbPeriod.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbPeriod.FormattingEnabled = true;
            cmbPeriod.Items.AddRange(new object[] { "1", "2", "3", "4", "5", "OT", "SO", "INT" });
            cmbPeriod.Location = new Point(66, 12);
            cmbPeriod.Name = "cmbPeriod";
            cmbPeriod.Size = new Size(121, 23);
            cmbPeriod.TabIndex = 0;
            // 
            // lblSelectPeriod
            // 
            lblSelectPeriod.AutoSize = true;
            lblSelectPeriod.Location = new Point(19, 15);
            lblSelectPeriod.Name = "lblSelectPeriod";
            lblSelectPeriod.Size = new Size(41, 15);
            lblSelectPeriod.TabIndex = 1;
            lblSelectPeriod.Text = "period";
            // 
            // chkResetClock
            // 
            chkResetClock.AutoSize = true;
            chkResetClock.Location = new Point(75, 41);
            chkResetClock.Name = "chkResetClock";
            chkResetClock.Size = new Size(82, 19);
            chkResetClock.TabIndex = 2;
            chkResetClock.Text = "reset clock";
            chkResetClock.UseVisualStyleBackColor = true;
            // 
            // btnSave
            // 
            btnSave.Location = new Point(19, 69);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(75, 23);
            btnSave.TabIndex = 3;
            btnSave.Text = "save";
            btnSave.UseVisualStyleBackColor = true;
            // 
            // btnCancel
            // 
            btnCancel.Location = new Point(112, 69);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(75, 23);
            btnCancel.TabIndex = 4;
            btnCancel.Text = "cancel";
            btnCancel.UseVisualStyleBackColor = true;
            // 
            // frmSelectPeriod
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(212, 101);
            Controls.Add(btnCancel);
            Controls.Add(btnSave);
            Controls.Add(chkResetClock);
            Controls.Add(lblSelectPeriod);
            Controls.Add(cmbPeriod);
            Name = "frmSelectPeriod";
            Text = "Select Period";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private ComboBox cmbPeriod;
        private Label lblSelectPeriod;
        private CheckBox chkResetClock;
        private Button btnSave;
        private Button btnCancel;
    }
}
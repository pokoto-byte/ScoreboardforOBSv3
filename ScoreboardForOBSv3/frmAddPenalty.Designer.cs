namespace ScoreboardForOBSv3
{
    partial class frmAddPenalty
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
            lblPlayerNumber = new Label();
            txtPlayerNumber = new TextBox();
            cmbPlayers = new ComboBox();
            lblPenaltyType = new Label();
            cmbPenaltyType = new ComboBox();
            lblDuration = new Label();
            lblMinutes = new Label();
            lblSeconds = new Label();
            numMinutes = new NumericUpDown();
            numSeconds = new NumericUpDown();
            btnSave = new Button();
            btnCancel = new Button();
            btnDelete = new Button();
            ((System.ComponentModel.ISupportInitialize)numMinutes).BeginInit();
            ((System.ComponentModel.ISupportInitialize)numSeconds).BeginInit();
            SuspendLayout();
            // 
            // lblPlayerNumber
            // 
            lblPlayerNumber.AutoSize = true;
            lblPlayerNumber.ForeColor = Color.Black;
            lblPlayerNumber.Location = new Point(6, 6);
            lblPlayerNumber.Name = "lblPlayerNumber";
            lblPlayerNumber.Size = new Size(86, 15);
            lblPlayerNumber.TabIndex = 0;
            lblPlayerNumber.Text = "Player Number";
            // 
            // txtPlayerNumber
            // 
            txtPlayerNumber.BackColor = Color.White;
            txtPlayerNumber.ForeColor = Color.Black;
            txtPlayerNumber.Location = new Point(98, 6);
            txtPlayerNumber.MaxLength = 3;
            txtPlayerNumber.Name = "txtPlayerNumber";
            txtPlayerNumber.Size = new Size(59, 23);
            txtPlayerNumber.TabIndex = 1;
            txtPlayerNumber.TextAlign = HorizontalAlignment.Center;
            txtPlayerNumber.TextChanged += txtPlayerNumber_TextChanged;
            // 
            // cmbPlayers
            // 
            cmbPlayers.BackColor = Color.White;
            cmbPlayers.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbPlayers.Font = new Font("Segoe UI", 12F);
            cmbPlayers.ForeColor = Color.Black;
            cmbPlayers.FormattingEnabled = true;
            cmbPlayers.Location = new Point(6, 35);
            cmbPlayers.Name = "cmbPlayers";
            cmbPlayers.Size = new Size(256, 29);
            cmbPlayers.TabIndex = 2;
            cmbPlayers.SelectedIndexChanged += cmbPlayers_SelectedIndexChanged;
            // 
            // lblPenaltyType
            // 
            lblPenaltyType.AutoSize = true;
            lblPenaltyType.ForeColor = Color.Black;
            lblPenaltyType.Location = new Point(6, 83);
            lblPenaltyType.Name = "lblPenaltyType";
            lblPenaltyType.Size = new Size(74, 15);
            lblPenaltyType.TabIndex = 2;
            lblPenaltyType.Text = "Penalty Type";
            // 
            // cmbPenaltyType
            // 
            cmbPenaltyType.BackColor = Color.White;
            cmbPenaltyType.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbPenaltyType.ForeColor = Color.Black;
            cmbPenaltyType.FormattingEnabled = true;
            cmbPenaltyType.Items.AddRange(new object[] { "NONE", "Minor Penalty", "Double Minor Penalty", "Major Penalty" });
            cmbPenaltyType.Location = new Point(98, 80);
            cmbPenaltyType.Name = "cmbPenaltyType";
            cmbPenaltyType.Size = new Size(121, 23);
            cmbPenaltyType.TabIndex = 3;
            cmbPenaltyType.SelectedIndexChanged += cmbPenaltyType_SelectedIndexChanged;
            // 
            // lblDuration
            // 
            lblDuration.AutoSize = true;
            lblDuration.ForeColor = Color.Black;
            lblDuration.Location = new Point(6, 115);
            lblDuration.Name = "lblDuration";
            lblDuration.Size = new Size(53, 15);
            lblDuration.TabIndex = 4;
            lblDuration.Text = "Duration";
            // 
            // lblMinutes
            // 
            lblMinutes.AutoSize = true;
            lblMinutes.ForeColor = Color.Black;
            lblMinutes.Location = new Point(12, 132);
            lblMinutes.Name = "lblMinutes";
            lblMinutes.Size = new Size(28, 15);
            lblMinutes.TabIndex = 5;
            lblMinutes.Text = "min";
            // 
            // lblSeconds
            // 
            lblSeconds.AutoSize = true;
            lblSeconds.ForeColor = Color.Black;
            lblSeconds.Location = new Point(74, 132);
            lblSeconds.Name = "lblSeconds";
            lblSeconds.Size = new Size(24, 15);
            lblSeconds.TabIndex = 6;
            lblSeconds.Text = "sec";
            // 
            // numMinutes
            // 
            numMinutes.BackColor = Color.White;
            numMinutes.Font = new Font("Segoe UI", 18F, FontStyle.Regular, GraphicsUnit.Point, 0);
            numMinutes.ForeColor = Color.Black;
            numMinutes.Location = new Point(6, 150);
            numMinutes.Maximum = new decimal(new int[] { 59, 0, 0, 0 });
            numMinutes.Name = "numMinutes";
            numMinutes.Size = new Size(50, 39);
            numMinutes.TabIndex = 7;
            // 
            // numSeconds
            // 
            numSeconds.BackColor = Color.White;
            numSeconds.Font = new Font("Segoe UI", 18F, FontStyle.Regular, GraphicsUnit.Point, 0);
            numSeconds.ForeColor = Color.Black;
            numSeconds.Location = new Point(62, 150);
            numSeconds.Maximum = new decimal(new int[] { 59, 0, 0, 0 });
            numSeconds.Name = "numSeconds";
            numSeconds.Size = new Size(50, 39);
            numSeconds.TabIndex = 8;
            // 
            // btnSave
            // 
            btnSave.Location = new Point(121, 120);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(62, 74);
            btnSave.TabIndex = 9;
            btnSave.Text = "Save";
            btnSave.UseVisualStyleBackColor = true;
            btnSave.Click += btnSave_Click;
            // 
            // btnCancel
            // 
            btnCancel.Location = new Point(204, 172);
            btnCancel.Name = "btnCancel";
            btnCancel.Size = new Size(58, 22);
            btnCancel.TabIndex = 10;
            btnCancel.Text = "Cancel";
            btnCancel.UseVisualStyleBackColor = true;
            btnCancel.Click += btnCancel_Click;
            // 
            // btnDelete
            // 
            btnDelete.Location = new Point(204, 120);
            btnDelete.Name = "btnDelete";
            btnDelete.Size = new Size(58, 42);
            btnDelete.TabIndex = 11;
            btnDelete.Text = "Delete Penalty";
            btnDelete.UseVisualStyleBackColor = true;
            btnDelete.Click += btnDelete_Click;
            // 
            // frmAddPenalty
            // 
            AcceptButton = btnSave;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.IndianRed;
            ClientSize = new Size(272, 208);
            Controls.Add(btnDelete);
            Controls.Add(btnCancel);
            Controls.Add(btnSave);
            Controls.Add(numSeconds);
            Controls.Add(numMinutes);
            Controls.Add(lblSeconds);
            Controls.Add(lblMinutes);
            Controls.Add(lblDuration);
            Controls.Add(cmbPenaltyType);
            Controls.Add(cmbPlayers);
            Controls.Add(lblPenaltyType);
            Controls.Add(txtPlayerNumber);
            Controls.Add(lblPlayerNumber);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "frmAddPenalty";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Add/Edit Penalty";
            Load += frmAddPenalty_Load;
            ((System.ComponentModel.ISupportInitialize)numMinutes).EndInit();
            ((System.ComponentModel.ISupportInitialize)numSeconds).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblPlayerNumber;
        private TextBox txtPlayerNumber;
        private ComboBox cmbPlayers;
        private Label lblPenaltyType;
        private ComboBox cmbPenaltyType;
        private Label lblDuration;
        private Label lblMinutes;
        private Label lblSeconds;
        private NumericUpDown numMinutes;
        private NumericUpDown numSeconds;
        private Button btnSave;
        private Button btnCancel;
        private Button btnDelete;
        // preset buttons removed
    }
}
using System;
using System.Drawing;
using System.Windows.Forms;

namespace ScoreboardForOBSv3
{
    public class frmRegisterHotkey : Form
    {
        private Label lblInstruction;
        private Label lblCaptured;
        private Button btnOk;
        private Button btnCancel;
        private Button btnClear;
        private bool allowEmptyOnOk = false;
        public string CapturedKey { get; private set; } = string.Empty;

        public frmRegisterHotkey()
        {
            this.Text = "Register Hotkey";
            this.Size = new Size(320, 170);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.KeyPreview = true;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            lblInstruction = new Label();
            lblInstruction.Text = "Press the key (or combination) to register";
            lblInstruction.Location = new Point(10, 8);
            lblInstruction.Size = new Size(300, 18);
            lblInstruction.TabIndex = 0;
            this.Controls.Add(lblInstruction);

            lblCaptured = new Label();
            lblCaptured.Text = "[  ]";
            lblCaptured.Location = new Point(10, 30);
            lblCaptured.Size = new Size(300, 28);
            lblCaptured.Font = new Font(lblCaptured.Font.FontFamily, 12, FontStyle.Bold);
            lblCaptured.TextAlign = ContentAlignment.MiddleCenter;
            lblCaptured.TabIndex = 1;
            this.Controls.Add(lblCaptured);

            btnOk = new Button();
            btnOk.Text = "OK";
            // slightly smaller buttons and moved lower
            btnOk.Size = new Size(70, 22);
            btnOk.Location = new Point(120, 80);
            btnOk.DialogResult = DialogResult.OK;
            btnOk.Enabled = false;
            btnOk.TabIndex = 2;
            this.Controls.Add(btnOk);

            btnClear = new Button();
            btnClear.Text = "Clear";
            btnClear.Size = new Size(70, 22);
            btnClear.Location = new Point(40, 80);
            btnClear.DialogResult = DialogResult.OK;
            btnClear.TabIndex = 4;
            btnClear.Click += BtnClear_Click;
            this.Controls.Add(btnClear);

            btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.Size = new Size(70, 22);
            btnCancel.Location = new Point(200, 80);
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.TabIndex = 3;
            this.Controls.Add(btnCancel);

            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;

            this.KeyDown += FrmRegisterHotkey_KeyDown;
            this.FormClosing += FrmRegisterHotkey_FormClosing;
        }

        private void BtnClear_Click(object? sender, EventArgs e)
        {
            // Clear the captured key and allow closing with OK
            CapturedKey = string.Empty;
            lblCaptured.Text = "[  ]";
            allowEmptyOnOk = true;
        }

        private void FrmRegisterHotkey_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (this.DialogResult == DialogResult.OK && string.IsNullOrEmpty(CapturedKey) && !allowEmptyOnOk)
            {
                e.Cancel = true;
            }
        }

        private void FrmRegisterHotkey_KeyDown(object? sender, KeyEventArgs e)
        {
            // build representation: include modifiers
            string repr = string.Empty;
            if (e.Control) repr += "Ctrl+";
            if (e.Alt) repr += "Alt+";
            if (e.Shift) repr += "Shift+";
            repr += e.KeyCode.ToString();
            CapturedKey = repr;
            lblCaptured.Text = "[" + CapturedKey + "]";
            btnOk.Enabled = true;
            e.Handled = true;
        }
    }
}

using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

namespace ScoreboardForOBSv3
{
    public partial class frmMain : Form
    {
        // hotkey storage (single key for now)
        private string hotkeyStartStop = string.Empty;
        private string hotkeyGoalLeft = string.Empty;
        private string hotkeyGoalRight = string.Empty;
        private string hotkeyGoalLeftMinus = string.Empty;
        private string hotkeyGoalRightMinus = string.Empty;

        private readonly ObsWriter obsWriter;
        private bool suppressSaveDuringLoad = false;
        private readonly System.Windows.Forms.Timer gameTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer intermissionTimer = new System.Windows.Forms.Timer();
        private int intermissionSecondsRemaining = 0;
        private bool intermissionRunning = false;
        private int gameClockSeconds = 15 * 60;
        private int regulationMinutes = 15;
        private int regulationSeconds = 0;
        private int overtimeMinutes = 5;
        private int overtimeSeconds = 0;

        // penalty durations configured by numeric controls in setup

        private string selectedPeriod = "1";
        private bool gameClockRunning = false;
        private readonly Dictionary<Control, int> flowOriginalWidths = new();

        [System.ComponentModel.Category("Behavior")]
        [System.ComponentModel.Description("When true, automatically populate scorer (roster) and assist (descr) fields when a goal is added. Set at design time.")]
        [System.ComponentModel.Browsable(true)]
        [System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Always)]
        [System.ComponentModel.DefaultValue(true)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Visible)]
        public bool EnableAutoGoalWrites { get; set; } = true;
        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool AddAssistPrefixEnabled { get; set; } = false;
        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool EnableAutoPenaltyWrites { get; set; } = false;

        // cached references to optional UI controls created at design time
        private TextBox? uiLeftCache = null;
        private TextBox? uiRightCache = null;

        // file IO lock to serialize writes
        private readonly object fileLock = new object();
        private long matchLogGeneration;

        private bool TryParseKeyToken(string token, out System.Windows.Forms.Keys key)
        {
            // This method was used only by the removed Function1 feature.
            key = System.Windows.Forms.Keys.None;
            return false;
        }

        // helper: find a TextBox control by name anywhere in the form hierarchy
        private TextBox? FindTextBoxByName(string name)
        {
            try
            {
                var arr = this.Controls.Find(name, true);
                if (arr != null && arr.Length > 0 && arr[0] is TextBox tb) return tb;
            }
            catch { }
            return null;
        }

        // helper to remove the team name and separator from the generated line
        private static string RemoveTeamFromLine(string line, string teamName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(teamName)) return line;
                // expected pattern: "P{period} {clock} - {team} - {penaltyPart} - {number} {name}"
                string token = " - " + teamName + " - ";
                int idx = line.IndexOf(token, StringComparison.Ordinal);
                if (idx >= 0)
                {
                    // return substring after token
                    return line.Substring(idx + token.Length).Trim();
                }
            }

            catch { }
            return line;
        }

        // safe append line to file with minimal locking and UTF8 encoding
        private void SafeAppendLineToFile(string path, string line)
        {
            try
            {
                lock (fileLock)
                {
                    using (var fs = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read))
                    {
                        fs.Seek(0, SeekOrigin.End);
                        using (var sw = new StreamWriter(fs, System.Text.Encoding.UTF8, 1024, true))
                        {
                            sw.Write(line);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("SafeAppendLineToFile failed: " + ex.Message);
            }
        }

        private void btnDelLogoHome_Click(object? sender, EventArgs e)
        {
            try
            {
                if (picLogoHome != null)
                {
                    picLogoHome.Image?.Dispose();
                    picLogoHome.Image = null;
                }

                try
                {
                    string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                    string path = System.IO.Path.Combine(folder, "imglogohome.png");
                    if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                }
                catch { }
            }
            catch { }
        }

        private void btnDelLogoVisit_Click(object? sender, EventArgs e)
        {
            try
            {
                if (picLogoVisit != null)
                {
                    picLogoVisit.Image?.Dispose();
                    picLogoVisit.Image = null;
                }

                try
                {
                    string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                    string path = System.IO.Path.Combine(folder, "imglogovisit.png");
                    if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                }
                catch { }
            }
            catch { }
        }

        private void BtnReadme_Click(object? sender, EventArgs e)
        {
            try
            {
                string appFolder = AppDomain.CurrentDomain.BaseDirectory;
                string readmePath = Path.Combine(appFolder, "README.txt");

                if (!File.Exists(readmePath))
                {
                    string folder = obsWriter?.CurrentFolder ?? appFolder;
                    readmePath = Path.Combine(folder, "README.txt");
                }

                if (File.Exists(readmePath))
                {
                    Process.Start(new ProcessStartInfo() { FileName = readmePath, UseShellExecute = true });
                }
                else
                {
                    Process.Start(new ProcessStartInfo() { FileName = appFolder, UseShellExecute = true });
                }
            }
            catch { }
        }

        private void btnLogExport_Click(object? sender, EventArgs e)
        {
            try
            {
                using (var dlg = new SaveFileDialog())
                {
                    dlg.Filter = "Text files|*.txt|All files|*.*";
                    dlg.DefaultExt = "txt";
                    dlg.FileName = "log.txt";
                    dlg.Title = "Export log to file";
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        try
                        {
                            string content = txtLog?.Text ?? string.Empty;
                            System.IO.File.WriteAllText(dlg.FileName, content);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(this, "Failed to export log: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch { }
        }

        private void btnLogDelete_Click(object? sender, EventArgs e)
        {
            try
            {
                // confirmation
                var res = MessageBox.Show(this, "Delete all log entries?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (res != DialogResult.Yes) return;

                if (txtLog != null)
                {
                    txtLog.Text = string.Empty;
                }

                // clear UI per-team textboxes if present
                try
                {
                    var uiLeft = FindTextBoxByName("txtLogLeft");
                    if (uiLeft != null) uiLeft.Text = string.Empty;
                }
                catch { }
                try
                {
                    var uiRight = FindTextBoxByName("txtLogRight");
                    if (uiRight != null) uiRight.Text = string.Empty;
                }
                catch { }

                try
                {
                    string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                    try { System.IO.Directory.CreateDirectory(folder); } catch { }
                    string path = System.IO.Path.Combine(folder, "txtLog.txt");
                    if (System.IO.File.Exists(path)) System.IO.File.WriteAllText(path, string.Empty);
                    string leftPath = System.IO.Path.Combine(folder, "txtLogLeft.txt");
                    if (System.IO.File.Exists(leftPath)) System.IO.File.WriteAllText(leftPath, string.Empty);
                    string rightPath = System.IO.Path.Combine(folder, "txtLogRight.txt");
                    if (System.IO.File.Exists(rightPath)) System.IO.File.WriteAllText(rightPath, string.Empty);
                }
                catch { }
            }
            catch { }
        }

        private void btnResetMatch_Click(object? sender, EventArgs e)
        {
            using var dialog = new Form
            {
                Text = "RESET MATCH - Conferma",
                StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(640, 620),
                MinimumSize = new Size(480, 350),
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false
            };
            var details = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                TabStop = false,
                Text = string.Join(Environment.NewLine, new[]
                {
                    "Vuoi cancellare i dati della partita corrente?",
                    "",
                    "DATI AZZERATI O RIPORTATI ALLO STATO INIZIALE:",
                    "- Log completo, log Home e log Visitor.",
                    "- Punteggi Home e Visitor: 0.",
                    "- Ultimi goal: numeri e nomi dei marcatori e assist Home e Visitor.",
                    "- Quattro slot penalità: giocatori, nomi, tipi e tempi residui.",
                    "- Ultime penalità Home e Visitor: numero, nome e tipo.",
                    "- Game Clock fermato e riportato alla durata regolamentare configurata.",
                    "- Intermission fermato se attivo, senza azzerare il tempo residuo.",
                    "",
                    "NON VERRANNO MODIFICATI:",
                    "- File JSON.",
                    "- Campi Function della scheda Match.",
                    "- Campi e TXT della scheda Setup.",
                    "- Campi e TXT della scheda Settings.",
                    "",
                    "FILE TXT AGGIORNATI NELLA CARTELLA OBS:",
                    "score_left.txt, score_right.txt, clock.txt",
                    "txtLog.txt, txtLogLeft.txt, txtLogRight.txt",
                    "goalnumberhome.txt, goalnamehome.txt, goalassisthome.txt",
                    "goalnumbervisitors.txt, goalnamevisitors.txt, goalassistvisitors.txt",
                    "lastgoalhome.txt, lastgoalvisit.txt",
                    "playerpenhome.txt, chronometerpenhome.txt, penaltytypehome.txt",
                    "playerpenhome2.txt, chronometerpenhome2.txt, penaltytypehome2.txt",
                    "playerpenvisitors.txt, chronometerpenvisitors.txt, penaltytypevisitors.txt",
                    "playerpenvisitors2.txt, chronometerpenvisitors2.txt, penaltytypevisitors2.txt",
                    "lastpenaltyhomenumber.txt, lastpenaltyhomename.txt, lastpenaltyhometype.txt",
                    "lastpenaltyvisitnumber.txt, lastpenaltyvisitname.txt, lastpenaltyvisittype.txt",
                    "",
                    "Se presenti, vengono svuotate anche le copie nella cartella dell'eseguibile:",
                    "lastgoalhome.txt, lastgoalvisit.txt"
                })
            };
            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(6)
            };
            var cancel = new Button { Text = "ANNULLA", DialogResult = DialogResult.Cancel, AutoSize = true };
            var confirm = new Button { Text = "CONFERMA RESET", DialogResult = DialogResult.OK, AutoSize = true };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(confirm);
            dialog.Controls.Add(details);
            dialog.Controls.Add(buttons);
            dialog.AcceptButton = confirm;
            dialog.CancelButton = cancel;
            dialog.Shown += (_, _) => cancel.Focus();

            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                ResetMatch();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Reset non completato. Verificare i file della partita: " + ex.Message,
                    "Errore reset partita", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ResetMatch()
        {
            ResetMatchFiles();
            System.Threading.Interlocked.Increment(ref matchLogGeneration);
            StopGameClock();
            intermissionTimer.Stop();
            intermissionRunning = false;
            gameClockSeconds = regulationMinutes * 60 + regulationSeconds;
            UpdateGameClockDisplay();
            UpdateIntermissionHeader();
            UpdateGameClockButton();

            lblScoreLeft.Text = "0";
            lblScoreRight.Text = "0";
            txtLog.Clear();
            txtLogLeft.Clear();
            txtLogRight.Clear();
            ClearPenaltySlot(lblPenaltyPlayerLeft1, lblPenaltyTimerLeft1);
            ClearPenaltySlot(lblPenaltyPlayerLeft2, lblPenaltyTimerLeft2);
            ClearPenaltySlot(lblPenaltyPlayerRight1, lblPenaltyTimerRight1);
            ClearPenaltySlot(lblPenaltyPlayerRight2, lblPenaltyTimerRight2);
            UpdatePenaltiesHeader();
        }

        private void ResetMatchFiles()
        {
            string folder = obsWriter.CurrentFolder;
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            void Add(string name, string value) => values.Add(Path.GetFullPath(Path.Combine(folder, name)), value);

            Add("score_left.txt", "0");
            Add("score_right.txt", "0");
            Add("clock.txt", FormatTime(regulationMinutes * 60 + regulationSeconds));
            foreach (string name in new[]
            {
                "txtLog.txt", "txtLogLeft.txt", "txtLogRight.txt",
                "goalnumberhome.txt", "goalnamehome.txt", "goalassisthome.txt",
                "goalnumbervisitors.txt", "goalnamevisitors.txt", "goalassistvisitors.txt",
                "lastgoalhome.txt", "lastgoalvisit.txt",
                "playerpenhome.txt", "chronometerpenhome.txt", "penaltytypehome.txt",
                "playerpenhome2.txt", "chronometerpenhome2.txt", "penaltytypehome2.txt",
                "playerpenvisitors.txt", "chronometerpenvisitors.txt", "penaltytypevisitors.txt",
                "playerpenvisitors2.txt", "chronometerpenvisitors2.txt", "penaltytypevisitors2.txt",
                "lastpenaltyhomenumber.txt", "lastpenaltyhomename.txt", "lastpenaltyhometype.txt",
                "lastpenaltyvisitnumber.txt", "lastpenaltyvisitname.txt", "lastpenaltyvisittype.txt"
            })
            {
                Add(name, string.Empty);
            }

            // The goal dialog writes in the executable directory even when OBS uses another folder.
            foreach (string name in new[] { "lastgoalhome.txt", "lastgoalvisit.txt" })
            {
                string path = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name));
                if (!values.ContainsKey(path) && File.Exists(path)) values.Add(path, string.Empty);
            }

            var files = new List<(string Path, FileStream Stream, byte[] Original)>();
            bool writesStarted = false;
            try
            {
                foreach (var item in values)
                {
                    var stream = new FileStream(item.Key, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
                    files.Add((item.Key, stream, Array.Empty<byte>()));
                    using var original = new MemoryStream();
                    stream.CopyTo(original);
                    files[files.Count - 1] = (item.Key, stream, original.ToArray());
                }

                writesStarted = true;
                foreach (var file in files)
                {
                    byte[] content = System.Text.Encoding.UTF8.GetBytes(values[file.Path]);
                    file.Stream.Position = 0;
                    file.Stream.Write(content, 0, content.Length);
                    file.Stream.SetLength(content.Length);
                    file.Stream.Flush(true);
                }
            }
            catch (Exception error)
            {
                if (!writesStarted) throw;
                var rollbackErrors = new List<Exception>();
                foreach (var file in files)
                {
                    try
                    {
                        file.Stream.Position = 0;
                        file.Stream.Write(file.Original, 0, file.Original.Length);
                        file.Stream.SetLength(file.Original.Length);
                        file.Stream.Flush(true);
                    }
                    catch (Exception rollbackError)
                    {
                        rollbackErrors.Add(new IOException(file.Path + ": " + rollbackError.Message, rollbackError));
                    }
                }
                if (rollbackErrors.Count > 0)
                {
                    throw new AggregateException("Ripristino dei TXT incompleto; memoria e file potrebbero non essere sincronizzati. " + error.Message, rollbackErrors);
                }
                throw;
            }
            finally
            {
                foreach (var file in files) file.Stream.Dispose();
            }
        }

        /// <summary>
        /// Append a penalty event line to txtLog and save the txtLog.txt file.
        /// Format: "MM:SS - TEAM - PENALTY TYPE - NN NAME"
        /// Safe with InvokeRequired.
        /// </summary>
        public void AppendPenaltyLogEntry(string team, string penaltyType, string playerNumber, string playerName, string? score = null)
        {
            long generation = System.Threading.Interlocked.Read(ref matchLogGeneration);
            try
            {
                Action action = () =>
                {
                    if (generation != System.Threading.Interlocked.Read(ref matchLogGeneration)) return;
                    try
                    {
                        string period = cmbPeriod?.Text ?? selectedPeriod ?? string.Empty;
                        string clock = lblGameClock?.Text ?? "00:00";
                        string number = (playerNumber ?? string.Empty).Trim();
                        string name = (playerName ?? string.Empty).Trim();
                        string penaltyPart = penaltyType ?? string.Empty;
                        try
                        {
                            if (!string.IsNullOrWhiteSpace(score))
                            {
                                // put score in parentheses after the penalty type (e.g. "Goal (2-1)")
                                penaltyPart = penaltyPart + " (" + score.Trim() + ")";
                            }
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine("AppendPenaltyLogEntry outer action failed: " + ex.Message);
                        }
                        string line = $"P{period} {clock} - {team} - {penaltyPart} - {number} {name}".TrimEnd();

                        if (txtLog != null)
                        {
                            if (!string.IsNullOrEmpty(txtLog.Text))
                            {
                                txtLog.AppendText(Environment.NewLine + line);
                            }
                            else
                            {
                                txtLog.Text = line;
                            }
                            // scroll to end
                            txtLog.SelectionStart = txtLog.Text.Length;
                            txtLog.ScrollToCaret();
                        }

                        // also update per-team TextBox columns in the UI (keep temporal alignment)
                        try
                        {
                            string teamLeft = txtSetupTeamLeft?.Text ?? lblTeamLeft?.Text ?? string.Empty;
                            string teamRight = txtSetupTeamRight?.Text ?? lblTeamRight?.Text ?? string.Empty;
                            if (!string.IsNullOrWhiteSpace(team))
                            {
                                var uiLeft = FindTextBoxByName("txtLogLeft");
                                var uiRight = FindTextBoxByName("txtLogRight");
                                if (string.Equals(team.Trim(), teamLeft.Trim(), StringComparison.OrdinalIgnoreCase))
                                {
                                    // write only the event details without repeating the team name
                                    string displayLineLeft = RemoveTeamFromLine(line, teamLeft);
                                    if (uiLeft != null)
                                    {
                                        if (!string.IsNullOrEmpty(uiLeft.Text)) uiLeft.AppendText(Environment.NewLine + displayLineLeft);
                                        else uiLeft.Text = displayLineLeft;
                                        uiLeft.SelectionStart = uiLeft.Text.Length;
                                        uiLeft.ScrollToCaret();
                                    }
                                    if (uiRight != null)
                                    {
                                        // add a single visible placeholder (a dot) on the opposite side to preserve alignment
                                        try
                                        {
                                            var lines = uiRight.Lines ?? new string[0];
                                            string last = lines.Length > 0 ? lines[lines.Length - 1] ?? string.Empty : string.Empty;
                                            if (string.IsNullOrEmpty(uiRight.Text))
                                            {
                                                uiRight.Text = Environment.NewLine;
                                            }
                                            else if (!last.Equals(string.Empty, StringComparison.Ordinal))
                                            {
                                                uiRight.AppendText(Environment.NewLine);
                                            }
                                            uiRight.SelectionStart = uiRight.Text.Length;
                                            uiRight.ScrollToCaret();
                                        }
                                        catch { }
                                    }
                                }
                                else if (string.Equals(team.Trim(), teamRight.Trim(), StringComparison.OrdinalIgnoreCase))
                                {
                                    string displayLineRight = RemoveTeamFromLine(line, teamRight);
                                    if (uiRight != null)
                                    {
                                        if (!string.IsNullOrEmpty(uiRight.Text)) uiRight.AppendText(Environment.NewLine + displayLineRight);
                                        else uiRight.Text = displayLineRight;
                                        uiRight.SelectionStart = uiRight.Text.Length;
                                        uiRight.ScrollToCaret();
                                    }
                                    if (uiLeft != null)
                                    {
                                        // add a single visible placeholder (a dot) on the opposite side to preserve alignment
                                        try
                                        {
                                            var lines = uiLeft.Lines ?? new string[0];
                                            string last = lines.Length > 0 ? lines[lines.Length - 1] ?? string.Empty : string.Empty;
                                            if (string.IsNullOrEmpty(uiLeft.Text))
                                            {
                                                uiLeft.Text = Environment.NewLine;
                                            }
                                            else if (!last.Equals(string.Empty, StringComparison.Ordinal))
                                            {
                                                uiLeft.AppendText(Environment.NewLine);
                                            }
                                            uiLeft.SelectionStart = uiLeft.Text.Length;
                                            uiLeft.ScrollToCaret();
                                        }
                                        catch { }
                                    }
                                }
                            }
                        }
                        catch { }

                        // save to file txtLog.txt in obsWriter.CurrentFolder or base dir
                        try
                        {
                            string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                            try { System.IO.Directory.CreateDirectory(folder); } catch { }
                            string path = System.IO.Path.Combine(folder, "txtLog.txt");
                            string content = txtLog != null ? txtLog.Text : line;
                            // write main log atomically
                            try
                            {
                                var tmp = path + ".tmp";
                                File.WriteAllText(tmp, content, System.Text.Encoding.UTF8);
                                File.Replace(tmp, path, null);
                            }
                            catch
                            {
                                try { File.WriteAllText(path, content, System.Text.Encoding.UTF8); } catch { }
                            }

                            // also append to per-team files used by OBS columns
                            try
                            {
                                string leftPath = System.IO.Path.Combine(folder, "txtLogLeft.txt");
                                string rightPath = System.IO.Path.Combine(folder, "txtLogRight.txt");
                                if (!string.IsNullOrWhiteSpace(team))
                                {
                                    // determine side by comparing configured team names
                                    string teamLeft = txtSetupTeamLeft?.Text ?? lblTeamLeft?.Text ?? string.Empty;
                                    string teamRight = txtSetupTeamRight?.Text ?? lblTeamRight?.Text ?? string.Empty;
                                    if (string.Equals(team.Trim(), teamLeft.Trim(), StringComparison.OrdinalIgnoreCase))
                                    {
                                        // append line to left file (without team name)
                                        string fileLine = RemoveTeamFromLine(line, teamLeft) + Environment.NewLine;
                                        SafeAppendLineToFile(leftPath, fileLine);
                                        // ensure a blank line is added to right file to preserve visual sequencing (only if not already blank)
                                        try
                                        {
                                            lock (fileLock)
                                            {
                                                if (!File.Exists(rightPath) || new FileInfo(rightPath).Length == 0)
                                                {
                                                    File.WriteAllText(rightPath, Environment.NewLine, System.Text.Encoding.UTF8);
                                                }
                                                else
                                                {
                                                    // check last char without reading entire file
                                                    using (var fs = new FileStream(rightPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                                                    {
                                                        long toRead = Math.Min(256, fs.Length);
                                                        fs.Seek(-toRead, SeekOrigin.End);
                                                        byte[] buf = new byte[toRead];
                                                        fs.ReadExactly(buf, 0, (int)toRead);
                                                        string tail = System.Text.Encoding.UTF8.GetString(buf);
                                                        if (!tail.EndsWith(Environment.NewLine, StringComparison.Ordinal))
                                                        {
                                                            SafeAppendLineToFile(rightPath, Environment.NewLine);
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                        catch { }
                                    }
                                    else if (string.Equals(team.Trim(), teamRight.Trim(), StringComparison.OrdinalIgnoreCase))
                                    {
                                        // append line to right file (without team name)
                                        string fileLine = RemoveTeamFromLine(line, teamRight) + Environment.NewLine;
                                        SafeAppendLineToFile(rightPath, fileLine);
                                        // ensure a blank line is added to left file to preserve visual sequencing (only if not already blank)
                                        try
                                        {
                                            lock (fileLock)
                                            {
                                                if (!File.Exists(leftPath) || new FileInfo(leftPath).Length == 0)
                                                {
                                                    File.WriteAllText(leftPath, Environment.NewLine, System.Text.Encoding.UTF8);
                                                }
                                                else
                                                {
                                                    using (var fs = new FileStream(leftPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                                                    {
                                                        long toRead = Math.Min(256, fs.Length);
                                                        fs.Seek(-toRead, SeekOrigin.End);
                                                        byte[] buf = new byte[toRead];
                                                        fs.ReadExactly(buf, 0, (int)toRead);
                                                        string tail = System.Text.Encoding.UTF8.GetString(buf);
                                                        if (!tail.EndsWith(Environment.NewLine, StringComparison.Ordinal))
                                                        {
                                                            SafeAppendLineToFile(leftPath, Environment.NewLine);
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                        catch { }
                                    }
                                    else
                                    {
                                        // unknown team: append to main log only
                                    }
                                }
                            }
                            catch { }
                        }
                        catch { }
                    }
                    catch { }
                };

                if (this.InvokeRequired)
                {
                    this.BeginInvoke(action);
                }
                else
                {
                    action();
                }
            }
            catch { }
        }

        private void btnGoalAddRight_Click(object? sender, EventArgs e)
        {
            try
            {
                var frm = new frmAddGoalHome();
                // reuse the same dialog but populate with right roster
                frm.PlayerList = ParseRosterText(txtRosterRight?.Text ?? string.Empty);
                frm.TopMost = this.TopMost;
                var res = frm.ShowDialog(this);
                if (res == DialogResult.OK)
                {
                    // increment away score because goal was confirmed in dialog
                    try
                    {
                        if (!int.TryParse(lblScoreRight.Text, out int sright)) sright = 0;
                        sright = Math.Max(0, sright + 1);
                        lblScoreRight.Text = sright.ToString();
                        WriteObsFiles();
                    }
                    catch { }
                    try
                    {
                        string src = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lastgoalhome.txt");
                        string destFolder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                        string dest = Path.Combine(destFolder, "lastgoalvisit.txt");
                        if (File.Exists(src))
                        {
                            // copy and rename to lastgoalvisit.txt for away team
                            File.Copy(src, dest, true);
                        }
                    }
                    catch { }
                    WriteGoalFiles(frm.SelectedScorer, frm.SelectedAssist, false, AddAssistPrefixEnabled);
                    // log goal event (only for Add dialog, not + buttons)
                    try
                    {
                        string scorer = string.Empty;
                        string assist = string.Empty;
                        try { scorer = frm.SelectedScorer; } catch { }
                        try { assist = frm.SelectedAssist; } catch { }

                        string playerNumber = string.Empty;
                        string playerName = string.Empty;
                        if (!string.IsNullOrWhiteSpace(scorer))
                        {
                            var parts = scorer.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                            playerNumber = parts.Length > 0 ? parts[0] : string.Empty;
                            playerName = parts.Length > 1 ? parts[1] : string.Empty;
                        }
                        else
                        {
                            // Fallback: se il dialog non fornisce scorer, prova a leggere lastgoalhome.txt
                            try
                            {
                                string folder = AppDomain.CurrentDomain.BaseDirectory;
                                string alt = obsWriter?.CurrentFolder ?? string.Empty;
                                string[] candidates = new[] {
                                    Path.Combine(folder, "lastgoalvisit.txt"),
                                    Path.Combine(alt, "lastgoalvisit.txt")
                                };
                                foreach (var path in candidates)
                                {
                                    try
                                    {
                                        if (string.IsNullOrWhiteSpace(path)) continue;
                                        if (!File.Exists(path)) continue;
                                        var lines = File.ReadAllLines(path);
                                        foreach (var line in lines)
                                        {
                                            if (line.TrimStart().StartsWith("Scorer:", StringComparison.OrdinalIgnoreCase))
                                            {
                                                var val = line.Substring(line.IndexOf(':') + 1).Trim();
                                                if (!string.IsNullOrWhiteSpace(val))
                                                {
                                                    var parts = val.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                                                    playerNumber = parts.Length > 0 ? parts[0] : string.Empty;
                                                    playerName = parts.Length > 1 ? parts[1] : string.Empty;
                                                }
                                                break;
                                            }
                                        }
                                        if (!string.IsNullOrWhiteSpace(playerNumber) || !string.IsNullOrWhiteSpace(playerName)) break;
                                    }
                                    catch { }
                                }
                            }
                            catch { }
                        }

                        if (!string.IsNullOrWhiteSpace(assist) && !string.IsNullOrWhiteSpace(playerName))
                        {
                            var aparts = assist.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                            string assistDisplay = aparts.Length > 0 ? aparts[0] : string.Empty;
                            if (aparts.Length > 1) assistDisplay += " " + aparts[1];
                            playerName = playerName + " (assist: " + assistDisplay + ")";
                        }

                        // Aggiorna automaticamente il campo fncvisit1descr con numero e nome dell'autore del goal (squadra ospite)
                        try
                        {
                            if (fncvisit1descr != null)
                            {
                                // Preparazione assist per scrittura in fncvisit1descr
                                string assistNumber = string.Empty;
                                string assistName = string.Empty;
                                if (!string.IsNullOrWhiteSpace(assist))
                                {
                                    var ap = assist.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                                    assistNumber = ap.Length > 0 ? ap[0] : string.Empty;
                                    assistName = ap.Length > 1 ? ap[1] : string.Empty;
                                }
                                else
                                {
                                    // fallback: leggere lastgoalvisit.txt Assist: se presente
                                    try
                                    {
                                        string folder = AppDomain.CurrentDomain.BaseDirectory;
                                        string alt = obsWriter?.CurrentFolder ?? string.Empty;
                                        string[] candidates = new[] {
                                            Path.Combine(folder, "lastgoalvisit.txt"),
                                            Path.Combine(alt, "lastgoalvisit.txt")
                                        };
                                        foreach (var path in candidates)
                                        {
                                            try
                                            {
                                                if (string.IsNullOrWhiteSpace(path)) continue;
                                                if (!File.Exists(path)) continue;
                                                var lines = File.ReadAllLines(path);
                                                foreach (var line in lines)
                                                {
                                                    if (line.TrimStart().StartsWith("Assist:", StringComparison.OrdinalIgnoreCase))
                                                    {
                                                        var val = line.Substring(line.IndexOf(':') + 1).Trim();
                                                        if (!string.IsNullOrWhiteSpace(val))
                                                        {
                                                            var parts = val.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                                                            assistNumber = parts.Length > 0 ? parts[0] : string.Empty;
                                                            assistName = parts.Length > 1 ? parts[1] : string.Empty;
                                                        }
                                                        break;
                                                    }
                                                }
                                                if (!string.IsNullOrWhiteSpace(assistNumber) || !string.IsNullOrWhiteSpace(assistName)) break;
                                            }
                                            catch { }
                                        }
                                    }
                                    catch { }
                                }

                                string descAssist = (assistNumber + " " + assistName).Trim();
                                // respect global flag before writing into visit description
                                if (EnableAutoGoalWrites)
                                {
                                    if (!string.IsNullOrWhiteSpace(descAssist))
                                    {
                                        fncvisit1descr.Text = descAssist;
                                    }
                                    else
                                    {
                                        // assist non fornito: cancellare solo il campo descr della squadra ospite
                                        fncvisit1descr.Text = string.Empty;
                                    }
                                }
                            }
                            // Aggiorna il controllo roster ospite: seleziona l'item corrispondente se presente, altrimenti imposta Text.
                            if (fncvisit1roster != null)
                            {
                                string rosterVal = string.Empty;
                                if (!string.IsNullOrWhiteSpace(playerNumber)) rosterVal = string.IsNullOrWhiteSpace(playerName) ? playerNumber : (playerNumber + " " + playerName);
                                bool allowWrites = EnableAutoGoalWrites;
                                if (!string.IsNullOrWhiteSpace(rosterVal))
                                {
                                    bool found = false;
                                    for (int i = 0; i < fncvisit1roster.Items.Count; i++)
                                    {
                                        var item = (fncvisit1roster.Items[i]?.ToString() ?? string.Empty).Trim();
                                        if (string.Equals(item, rosterVal, StringComparison.OrdinalIgnoreCase)
                                            || (!string.IsNullOrWhiteSpace(playerNumber) && item.StartsWith(playerNumber, StringComparison.OrdinalIgnoreCase))
                                            || (!string.IsNullOrWhiteSpace(playerName) && item.IndexOf(playerName, StringComparison.OrdinalIgnoreCase) >= 0))
                                        {
                                            if (allowWrites)
                                            {
                                                fncvisit1roster.SelectedIndex = i;
                                            }
                                            found = true;
                                            break;
                                        }
                                    }
                                    if (!found)
                                    {
                                        if (allowWrites)
                                        {
                                            fncvisit1roster.Text = rosterVal;
                                            fncvisit1roster.SelectedIndex = -1;
                                        }
                                    }
                                }
                                else
                                {
                                    // scorer non fornito: cancellare solo il campo roster della squadra ospite
                                    if (allowWrites)
                                    {
                                        fncvisit1roster.SelectedIndex = -1;
                                        fncvisit1roster.Text = string.Empty;
                                    }
                                }
                            }
                        }
                        catch { }

                        string team = txtSetupTeamRight?.Text ?? lblTeamRight?.Text ?? string.Empty;
                        try
                        {
                            string scoreStr = (lblScoreLeft?.Text ?? "0") + "-" + (lblScoreRight?.Text ?? "0");
                            AppendPenaltyLogEntry(team, "Goal", playerNumber, playerName, scoreStr);
                        }
                        catch
                        {
                            AppendPenaltyLogEntry(team, "Goal", playerNumber, playerName);
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private void PopulateVisit2RosterComboFromSetup()
        {
            try
            {
                if (fncvisit2roster == null) return;
                fncvisit2roster.Items.Clear();
                var list = ParseRosterText(txtRosterRight?.Text ?? string.Empty);
                foreach (var p in list)
                {
                    var display = string.IsNullOrWhiteSpace(p.Name) ? p.Number : $"{p.Number} {p.Name}";
                    fncvisit2roster.Items.Add(display);
                }
                if (fncvisit2roster.Items.Count > 0) fncvisit2roster.SelectedIndex = 0;
            }
            catch { }
        }

        // Populate home roster combobox from txtRosterLeft content
        private void PopulateHomeRosterComboFromSetup()
        {
            try
            {
                if (fnchome1roster == null) return;
                fnchome1roster.Items.Clear();
                var list = ParseRosterText(txtRosterLeft?.Text ?? string.Empty);
                foreach (var p in list)
                {
                    var display = string.IsNullOrWhiteSpace(p.Name) ? p.Number : $"{p.Number} {p.Name}";
                    fnchome1roster.Items.Add(display);
                }
                if (fnchome1roster.Items.Count > 0) fnchome1roster.SelectedIndex = 0;
            }
            catch { }
        }

        private void fnchome2roster_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            try
            {
                if (fnchome2roster == null) return;
                string value = fnchome2roster.SelectedItem?.ToString() ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fnchome2roster.txt"), value);
            }
            catch { }
        }

        private void fnchome2descr_TextChanged(object? sender, EventArgs e)
        {
            if (fnchome2descr == null) return;
            if (suppressSaveDuringLoad) return;
            try
            {
                string value = fnchome2descr.Text ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fnchome2descr.txt"), value);
            }
            catch { }
        }

        private void fnchome3descr_TextChanged(object? sender, EventArgs e)
        {
            if (fnchome3descr == null) return;
            if (suppressSaveDuringLoad) return;
            try
            {
                string value = fnchome3descr.Text ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fnchome3descr.txt"), value);
            }
            catch { }
        }

        private void fnchome4descr_TextChanged(object? sender, EventArgs e)
        {
            if (fnchome4descr == null) return;
            if (suppressSaveDuringLoad) return;
            try
            {
                string value = fnchome4descr.Text ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fnchome4descr.txt"), value);
            }
            catch { }
        }

        private void fnchome5descr_TextChanged(object? sender, EventArgs e)
        {
            if (fnchome5descr == null) return;
            if (suppressSaveDuringLoad) return;
            try
            {
                string value = fnchome5descr.Text ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fnchome5descr.txt"), value);
            }
            catch { }
        }

        private void fnchome6descr_TextChanged(object? sender, EventArgs e)
        {
            if (fnchome6descr == null) return;
            if (suppressSaveDuringLoad) return;
            try
            {
                string value = fnchome6descr.Text ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fnchome6descr.txt"), value);
            }
            catch { }
        }

        private void PopulateHome2RosterComboFromSetup()
        {
            try
            {
                if (fnchome2roster == null) return;
                fnchome2roster.Items.Clear();
                var list = ParseRosterText(txtRosterLeft?.Text ?? string.Empty);
                foreach (var p in list)
                {
                    var display = string.IsNullOrWhiteSpace(p.Name) ? p.Number : $"{p.Number} {p.Name}";
                    fnchome2roster.Items.Add(display);
                }
                if (fnchome2roster.Items.Count > 0) fnchome2roster.SelectedIndex = 0;
            }
            catch { }
        }

        // Populate visit roster combobox from txtRosterRight content
        private void PopulateVisitRosterComboFromSetup()
        {
            try
            {
                if (fncvisit1roster == null) return;
                fncvisit1roster.Items.Clear();
                var list = ParseRosterText(txtRosterRight?.Text ?? string.Empty);
                foreach (var p in list)
                {
                    var display = string.IsNullOrWhiteSpace(p.Name) ? p.Number : $"{p.Number} {p.Name}";
                    fncvisit1roster.Items.Add(display);
                }
                if (fncvisit1roster.Items.Count > 0) fncvisit1roster.SelectedIndex = 0;
            }
            catch { }
        }

        // Reads a TXT from CurrentFolder only; returns null when missing or unreadable.
        private string? ReadRecoveryTxt(string fileName)
        {
            try
            {
                string path = Path.Combine(obsWriter.CurrentFolder, fileName);
                return File.Exists(path) ? File.ReadAllText(path) : null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] ReadRecoveryTxt({fileName}): {ex.Message}");
                return null;
            }
        }

        private void RestoreFunctionCombo(ComboBox? cb, string fileName)
        {
            if (cb == null) return;
            string? v = ReadRecoveryTxt(fileName)?.Trim();
            if (v == null) return;
            int idx = -1;
            if (v.Length > 0)
            {
                for (int i = 0; i < cb.Items.Count; i++)
                {
                    if (string.Equals((cb.Items[i]?.ToString() ?? string.Empty).Trim(), v, StringComparison.OrdinalIgnoreCase)) { idx = i; break; }
                }
                if (idx < 0) Debug.WriteLine($"[WARN] RestoreFunctionCombo({fileName}): '{v}' not in roster");
            }
            cb.SelectedIndex = idx;
        }

        private void RestoreFunctionText(Control? tb, string fileName)
        {
            if (tb == null) return;
            string? v = ReadRecoveryTxt(fileName);
            if (v != null) tb.Text = v;
        }

        // Restores scores, period, rosters and Function fields from TXT files in CurrentFolder (no TXT writes).
        // Penalties and logs keep their existing recovery.
        private void RestoreOperationalStateFromTxt()
        {
            bool prevSuppress = suppressSaveDuringLoad;
            suppressSaveDuringLoad = true;
            try
            {
                string? scoreL = ReadRecoveryTxt("score_left.txt");
                string? scoreR = ReadRecoveryTxt("score_right.txt");
                string? period = ReadRecoveryTxt("period.txt");

                lblScoreLeft.Text = (int.TryParse((scoreL ?? "").Trim(), out int sl) && sl > 0 ? sl : 0).ToString();
                lblScoreRight.Text = (int.TryParse((scoreR ?? "").Trim(), out int sr) && sr > 0 ? sr : 0).ToString();

                // all three empty = never written: keep default period; otherwise period.txt is authoritative (empty valid)
                bool hasPriorState = !string.IsNullOrWhiteSpace(scoreL) || !string.IsNullOrWhiteSpace(scoreR) || !string.IsNullOrWhiteSpace(period);
                if (hasPriorState && period != null)
                {
                    selectedPeriod = period.Trim();
                    UpdatePeriodDisplay();
                }

                string? rosterLeft = ReadRecoveryTxt("roster_left.txt");
                string? rosterRight = ReadRecoveryTxt("roster_right.txt");
                if (rosterLeft != null && txtRosterLeft != null) txtRosterLeft.Text = rosterLeft;
                if (rosterRight != null && txtRosterRight != null) txtRosterRight.Text = rosterRight;

                try { PopulateHomeRosterComboFromSetup(); } catch { }
                try { PopulateVisitRosterComboFromSetup(); } catch { }
                try { PopulateHome2RosterComboFromSetup(); } catch { }
                try { PopulateVisit2RosterComboFromSetup(); } catch { }

                RestoreFunctionCombo(fnchome1roster, "fnchome1roster.txt");
                RestoreFunctionCombo(fnchome2roster, "fnchome2roster.txt");
                RestoreFunctionCombo(fncvisit1roster, "fncvisit1roster.txt");
                RestoreFunctionCombo(fncvisit2roster, "fncvisit2roster.txt");

                RestoreFunctionText(fnchome1descr, "fnchome1descr.txt");
                RestoreFunctionText(fnchome2descr, "fnchome2descr.txt");
                RestoreFunctionText(fnchome3descr, "fnchome3descr.txt");
                RestoreFunctionText(fnchome4descr, "fnchome4descr.txt");
                RestoreFunctionText(fnchome5descr, "fnchome5descr.txt");
                RestoreFunctionText(fnchome6descr, "fnchome6descr.txt");
                RestoreFunctionText(fncvisit1descr, "fncvisit1descr.txt");
                RestoreFunctionText(fncvisit2descr, "fncvisit2descr.txt");
                RestoreFunctionText(fncvisit3descr, "fncvisit3descr.txt");
                RestoreFunctionText(fncvisit4descr, "fncvisit4descr.txt");
                RestoreFunctionText(fncvisit5descr, "fncvisit5descr.txt");
                RestoreFunctionText(fncvisit6descr, "fncvisit6descr.txt");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] RestoreOperationalStateFromTxt: {ex.Message}");
            }
            finally
            {
                suppressSaveDuringLoad = prevSuppress;
            }
        }

        // Home goal scorer: write selected roster line to fnchome1roster.txt immediately when changed
        private void fnchome1roster_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            try
            {
                if (fnchome1roster == null) return;
                string value = fnchome1roster.SelectedItem?.ToString() ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fnchome1roster.txt"), value);
            }
            catch { }
        }

        // Home goal scorer description: write text to fnchome1descr.txt immediately when changed
        private void fnchome1descr_TextChanged(object? sender, EventArgs e)
        {
            if (fnchome1descr == null) return;
            if (suppressSaveDuringLoad) return;
            try
            {
                string value = fnchome1descr.Text ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fnchome1descr.txt"), value);
            }
            catch { }
        }

        private void fncvisit1roster_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            try
            {
                if (fncvisit1roster == null) return;
                string value = fncvisit1roster.SelectedItem?.ToString() ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fncvisit1roster.txt"), value);
            }
            catch { }
        }

        private void fncvisit1descr_TextChanged(object? sender, EventArgs e)
        {
            if (fncvisit1descr == null) return;
            if (suppressSaveDuringLoad) return;
            try
            {
                string value = fncvisit1descr.Text ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fncvisit1descr.txt"), value);
            }
            catch { }
        }

        private void fncvisit2roster_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            try
            {
                if (fncvisit2roster == null) return;
                string value = fncvisit2roster.SelectedItem?.ToString() ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fncvisit2roster.txt"), value);
            }
            catch { }
        }

        private void fncvisit2descr_TextChanged(object? sender, EventArgs e)
        {
            if (fncvisit2descr == null) return;
            if (suppressSaveDuringLoad) return;
            try
            {
                string value = fncvisit2descr.Text ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fncvisit2descr.txt"), value);
            }
            catch { }
        }

        private void fncvisit3descr_TextChanged(object? sender, EventArgs e)
        {
            if (fncvisit3descr == null) return;
            if (suppressSaveDuringLoad) return;
            try
            {
                string value = fncvisit3descr.Text ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fncvisit3descr.txt"), value);
            }
            catch { }
        }

        private void fncvisit4descr_TextChanged(object? sender, EventArgs e)
        {
            if (fncvisit4descr == null) return;
            if (suppressSaveDuringLoad) return;
            try
            {
                string value = fncvisit4descr.Text ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fncvisit4descr.txt"), value);
            }
            catch { }
        }

        private void fncvisit5descr_TextChanged(object? sender, EventArgs e)
        {
            if (fncvisit5descr == null) return;
            if (suppressSaveDuringLoad) return;
            try
            {
                string value = fncvisit5descr.Text ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fncvisit5descr.txt"), value);
            }
            catch { }
        }

        private void fncvisit6descr_TextChanged(object? sender, EventArgs e)
        {
            if (fncvisit6descr == null) return;
            if (suppressSaveDuringLoad) return;
            try
            {
                string value = fncvisit6descr.Text ?? string.Empty;
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { Directory.CreateDirectory(folder); } catch { }
                File.WriteAllText(Path.Combine(folder, "fncvisit6descr.txt"), value);
            }
            catch { }
        }

        private int GetSelectedLogoSizePreset()
        {
            try
            {
                if (cmbLogoSizePreset == null) return 100;
                var sel = cmbLogoSizePreset.SelectedItem?.ToString() ?? string.Empty;
                if (string.IsNullOrEmpty(sel)) return 100;
                // expected format like "100x100"
                var parts = sel.Split('x');
                if (parts.Length >= 1 && int.TryParse(parts[0], out int v)) return Math.Max(1, v);
            }
            catch { }
            return 100;
        }

        private void btnLoadLogoHome_Click(object? sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog();
            dlg.Title = "Select home logo (PNG or JPG)";
            dlg.Filter = "Image files (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg|PNG files (*.png)|*.png|JPEG files (*.jpg;*.jpeg)|*.jpg;*.jpeg";
            dlg.Multiselect = false;
            dlg.CheckFileExists = true;
            try { dlg.InitialDirectory = !string.IsNullOrWhiteSpace(obsWriter.CurrentFolder) ? obsWriter.CurrentFolder : AppDomain.CurrentDomain.BaseDirectory; } catch { }

            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                try
                {
                    using var srcImage = Image.FromFile(dlg.FileName);
                    int targetSize = GetSelectedLogoSizePreset();
                    using var finalBmp = new Bitmap(targetSize, targetSize, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(finalBmp))
                    {
                        g.Clear(Color.Transparent);
                        g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;

                        double scale = Math.Min((double)targetSize / srcImage.Width, (double)targetSize / srcImage.Height);
                        int drawW = Math.Max(1, (int)(srcImage.Width * scale));
                        int drawH = Math.Max(1, (int)(srcImage.Height * scale));
                        int offsetX = (targetSize - drawW) / 2;
                        int offsetY = (targetSize - drawH) / 2;

                        g.DrawImage(srcImage, new Rectangle(offsetX, offsetY, drawW, drawH));
                    }

                    // save as PNG to preserve transparency
                    try
                    {
                        string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                        try { Directory.CreateDirectory(folder); } catch { }
                        string path = Path.Combine(folder, "imglogohome.png");
                        finalBmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                    }
                    catch { }

                    // assign a copy to picturebox for display (avoid keeping finalBmp locked)
                    try
                    {
                        if (picLogoHome != null)
                        {
                            var displayCopy = new Bitmap(finalBmp);
                            picLogoHome.Image?.Dispose();
                            picLogoHome.Image = displayCopy;
                        }
                    }
                    catch { }
                }
                catch
                {
                    // ignore errors
                }
            }
        }

        private void btnLoadLogoVisit_Click(object? sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog();
            dlg.Title = "Select visit logo (PNG or JPG)";
            dlg.Filter = "Image files (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg|PNG files (*.png)|*.png|JPEG files (*.jpg;*.jpeg)|*.jpg;*.jpeg";
            dlg.Multiselect = false;
            dlg.CheckFileExists = true;
            try { dlg.InitialDirectory = !string.IsNullOrWhiteSpace(obsWriter.CurrentFolder) ? obsWriter.CurrentFolder : AppDomain.CurrentDomain.BaseDirectory; } catch { }

            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                try
                {
                    using var srcImage = Image.FromFile(dlg.FileName);
                    int targetSize = GetSelectedLogoSizePreset();
                    using var finalBmp = new Bitmap(targetSize, targetSize, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(finalBmp))
                    {
                        g.Clear(Color.Transparent);
                        g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;

                        double scale = Math.Min((double)targetSize / srcImage.Width, (double)targetSize / srcImage.Height);
                        int drawW = Math.Max(1, (int)(srcImage.Width * scale));
                        int drawH = Math.Max(1, (int)(srcImage.Height * scale));
                        int offsetX = (targetSize - drawW) / 2;
                        int offsetY = (targetSize - drawH) / 2;

                        g.DrawImage(srcImage, new Rectangle(offsetX, offsetY, drawW, drawH));
                    }

                    // save as PNG to preserve transparency
                    try
                    {
                        string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                        try { Directory.CreateDirectory(folder); } catch { }
                        string path = Path.Combine(folder, "imglogovisit.png");
                        finalBmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                    }
                    catch { }

                    // assign a copy to picturebox for display
                    try
                    {
                        if (picLogoVisit != null)
                        {
                            var displayCopy = new Bitmap(finalBmp);
                            picLogoVisit.Image?.Dispose();
                            picLogoVisit.Image = displayCopy;
                        }
                    }
                    catch { }
                }
                catch
                {
                    // ignore errors
                }
            }
        }

        // Load a roster from a .txt file into the right roster textbox
        private void btnLoadRosterRight_Click(object? sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog();
            dlg.Title = "Select roster file to load";
            dlg.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
            dlg.CheckFileExists = true;
            dlg.Multiselect = false;
            try
            {
                dlg.InitialDirectory = !string.IsNullOrWhiteSpace(obsWriter.CurrentFolder) ? obsWriter.CurrentFolder : AppDomain.CurrentDomain.BaseDirectory;
            }
            catch { }

            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                try
                {
                    string content = File.ReadAllText(dlg.FileName);
                    // prevent automatic SaveSetup call during load
                    suppressSaveDuringLoad = true;
                    if (txtRosterRight != null)
                    {
                        txtRosterRight.Text = content;
                    }
                    suppressSaveDuringLoad = false;
                    // persist loaded roster
                    try { SaveSetup(); } catch { }
                }
                catch
                {
                    // ignore read errors
                }
            }
        }

        // Function1-related helpers and P/Invoke removed.

        public frmMain()
        {
            InitializeComponent();

            // enable form-level key handling
            this.KeyPreview = true;
            this.KeyDown += FrmMain_KeyDown;

            obsWriter = new ObsWriter();

            // ensure output folder textbox and open button wired (if present)
            if (txtSetupOutputFolder != null)
            {
                txtSetupOutputFolder.TextChanged += txtSetupOutputFolder_TextChanged;
            }

            if (btnOpenOutputFolder != null)
            {
                btnOpenOutputFolder.Click += btnOpenOutputFolder_Click;
            }
            if (btnBrowseOutputFolder != null)
            {
                btnBrowseOutputFolder.Click += btnBrowseOutputFolder_Click;
            }
            if (btnSaveRosterLeft != null)
            {
                btnSaveRosterLeft.Click += btnSaveRosterLeft_Click;
            }
            if (btnLoadRosterLeft != null)
            {
                btnLoadRosterLeft.Click += btnLoadRosterLeft_Click;
            }
            if (btnLoadLogoHome != null)
            {
                btnLoadLogoHome.Click += btnLoadLogoHome_Click;
            }
            if (cmbLogoSizePreset != null)
            {
                cmbLogoSizePreset.SelectedIndexChanged += (s, e) => { if (!suppressSaveDuringLoad) SaveSetup(); };
            }
            if (cmbInterfaceScale != null)
            {
                cmbInterfaceScale.SelectedIndexChanged += cmbInterfaceScale_SelectedIndexChanged;
            }
            if (btnLoadRosterRight != null)
            {
                btnLoadRosterRight.Click += btnLoadRosterRight_Click;
            }
            if (btnLoadLogoVisit != null)
            {
                btnLoadLogoVisit.Click += btnLoadLogoVisit_Click;
            }
            if (btnReadme != null)
            {
                btnReadme.Click += BtnReadme_Click;
            }
            if (btnSaveRosterRight != null)
            {
                btnSaveRosterRight.Click += btnSaveRosterRight_Click;
            }
            if (chkAlwaysOnTop != null)
            {
                chkAlwaysOnTop.CheckedChanged += ChkAlwaysOnTop_CheckedChanged;
            }
            try
            {
                var arrAuto = this.Controls.Find("chkEnableAutoGoalWrites", true);
                if (arrAuto != null && arrAuto.Length > 0 && arrAuto[0] is CheckBox chkAuto)
                {
                    chkAuto.CheckedChanged += ChkEnableAutoGoalWrites_CheckedChanged;
                }
            }
            catch { }
            if (btnExportSettings != null)
            {
                btnExportSettings.Click += BtnExportSettings_Click;
            }
            if (btnImportSettings != null)
            {
                btnImportSettings.Click += BtnImportSettings_Click;
            }

            // Setup controls events
            pnlSetupTeamLeftColor.Click += pnlSetupTeamLeftColor_Click;
            pnlSetupTeamRightColor.Click += pnlSetupTeamRightColor_Click;
            ApplyMatchTeamColors();
            txtSetupTeamLeft.TextChanged += txtSetupTeamLeft_TextChanged;
            txtSetupTeamRight.TextChanged += txtSetupTeamRight_TextChanged;
            // game duration controls (if present)
            if (numGameDurationMinutes != null && numGameDurationSeconds != null)
            {
                numGameDurationMinutes.ValueChanged += numGameDurationMinutes_ValueChanged;
                numGameDurationSeconds.ValueChanged += numGameDurationSeconds_ValueChanged;
            }
            // preset buttons removed
            // overtime controls
            if (numOvertimeMinutes != null && numOvertimeSeconds != null)
            {
                numOvertimeMinutes.ValueChanged += numOvertimeMinutes_ValueChanged;
                numOvertimeSeconds.ValueChanged += numOvertimeSeconds_ValueChanged;
            }
            // penalty duration numeric controls
            if (numMinorMinutes != null && numMinorSeconds != null)
            {
                numMinorMinutes.ValueChanged += numMinorMinutes_ValueChanged;
                numMinorSeconds.ValueChanged += numMinorSeconds_ValueChanged;
            }
            if (numMajorMinutes != null && numMajorSeconds != null)
            {
                numMajorMinutes.ValueChanged += numMajorMinutes_ValueChanged;
                numMajorSeconds.ValueChanged += numMajorSeconds_ValueChanged;
            }
            // overtime preset buttons removed
            // penalty presets wiring
            // setup preset buttons removed - no wiring necessary

            gameTimer.Interval = 1000;
            gameTimer.Tick += gameTimer_Tick;

            btnGameClockStartStop.Click += btnGameClockStartStop_Click;
            btnGameClockReset.Click += btnGameClockReset_Click;
            btnMinutePlus.Click += btnMinutePlus_Click;
            btnMinuteMinus.Click += btnMinuteMinus_Click;
            btnSecondPlus.Click += btnSecondPlus_Click;
            btnSecondMinus.Click += btnSecondMinus_Click;
            btnGoalPlusLeft.Click += btnGoalPlusLeft_Click;
            lblScoreLeft.Click += btnGoalAddLeft_Click;
            btnGoalMinusLeft.Click += btnGoalMinusLeft_Click;
            btnGoalPlusRight.Click += btnGoalPlusRight_Click;
            lblScoreRight.Click += btnGoalAddRight_Click;
            btnGoalMinusRight.Click += btnGoalMinusRight_Click;

            // Penalty minute/second adjust buttons
            btnPenaltyMinutesPlusLeft1.Click += btnPenaltyMinutesPlusLeft1_Click;
            btnPenaltyMinutesMinusLeft1.Click += btnPenaltyMinutesMinusLeft1_Click;
            btnPenaltySecondsPlusLeft1.Click += btnPenaltySecondsPlusLeft1_Click;
            btnPenaltySecondsMinusLeft1.Click += btnPenaltySecondsMinusLeft1_Click;

            btnPenMinPlusLeft2.Click += btnPenMinPlusLeft2_Click;
            btnPenMinMinusLeft2.Click += btnPenMinMinusLeft2_Click;
            btnPenSecPlusLeft2.Click += btnPenSecPlusLeft2_Click;
            btnPenSecMinusLeft2.Click += btnPenSecMinusLeft2_Click;

            btnPenMinPlusRight1.Click += btnPenMinPlusRight1_Click;
            btnPenMinMinusRight1.Click += btnPenMinMinusRight1_Click;
            btnPenSecPlusRight1.Click += btnPenSecPlusRight1_Click;
            btnPenSecMinusRight1.Click += btnPenSecMinusRight1_Click;

            btnPenMinPlusRight2.Click += btnPenMinPlusRight2_Click;
            btnPenMinMinusRight2.Click += btnPenMinMinusRight2_Click;
            btnPenSecPlusRight2.Click += btnPenSecPlusRight2_Click;
            btnPenSecMinusRight2.Click += btnPenSecMinusRight2_Click;

            cmbPeriod.SelectedIndexChanged += cmbPeriod_SelectedIndexChanged;
            cmbPeriod.KeyDown += cmbPeriod_KeyDown;
            cmbPeriod.Validating += cmbPeriod_Validating;
            lblGameClockHeader.Click += lblGameClockHeader_Click;
            // wire intermission header click to toggle panel
            if (lblIntermissionHeader != null) lblIntermissionHeader.Click += lblIntermissionHeader_Click;
            if (lblFunctionsHeader != null) lblFunctionsHeader.Click += lblFunctionsHeader_Click;

            // attach handler for user-created Setup control btnLeftGoalPlusHK if present
            try
            {
                var arr = this.Controls.Find("btnLeftGoalPlusHK", true);
                if (arr != null && arr.Length > 0 && arr[0] is Button btnLeftHK)
                {
                    btnLeftHK.Click += BtnLeftGoalPlusHK_Click;
                }
            }
            catch { }

            // attach handlers for newly added hotkey register buttons
            try
            {
                var arrR = this.Controls.Find("btnRightGoalPlusHK", true);
                if (arrR != null && arrR.Length > 0 && arrR[0] is Button btnR)
                {
                    btnR.Click += (s, e) => RegisterAdditionalHotkey("lblRightGoalPlusHK", ref hotkeyGoalRight);
                }
                // btnFunction1RegHK removed (legacy)
                var arrLMinus = this.Controls.Find("btnLeftGoalMinusHK", true);
                if (arrLMinus != null && arrLMinus.Length > 0 && arrLMinus[0] is Button btnLMinus)
                {
                    btnLMinus.Click += (s, e) => RegisterAdditionalHotkey("lblLeftGoalMinusHK", ref hotkeyGoalLeftMinus);
                }
                var arrRMinus = this.Controls.Find("btnRightGoalMinusHK", true);
                if (arrRMinus != null && arrRMinus.Length > 0 && arrRMinus[0] is Button btnRMinus)
                {
                    btnRMinus.Click += (s, e) => RegisterAdditionalHotkey("lblRightGoalMinusHK", ref hotkeyGoalRightMinus);
                }
                // txbFunction1 removed
                // btnFunction1 removed
            }
            catch { }

            UpdateGameClockDisplay();
            UpdatePeriodDisplay();
            UpdateGameClockButton();
            UpdateGameClockHeader();
            UpdateIntermissionHeader();

            // load setup settings after UI initialized
            LoadSetupSettings();
            ApplyMatchTeamColors();
            RestorePenaltySlotsFromFiles();
            // disable maximize (prevent full expand)
            try
            {
                this.MaximizeBox = false;
            }
            catch { }
            // ensure new hotkey labels reflect loaded values
            try
            {
                var arrGL = this.Controls.Find("lblLeftGoalPlusHK", true);
                if (arrGL != null && arrGL.Length > 0 && arrGL[0] is Label lblGL) lblGL.Text = string.IsNullOrEmpty(hotkeyGoalLeft) ? "HotKey N/A" : ("[" + hotkeyGoalLeft + "]");
                var arrGR = this.Controls.Find("lblRightGoalPlusHK", true);
                if (arrGR != null && arrGR.Length > 0 && arrGR[0] is Label lblGR) lblGR.Text = string.IsNullOrEmpty(hotkeyGoalRight) ? "HotKey N/A" : ("[" + hotkeyGoalRight + "]");
                var arrLMinus = this.Controls.Find("lblLeftGoalMinusHK", true);
                if (arrLMinus != null && arrLMinus.Length > 0 && arrLMinus[0] is Label lblLM) lblLM.Text = string.IsNullOrEmpty(hotkeyGoalLeftMinus) ? "HotKey N/A" : ("[" + hotkeyGoalLeftMinus + "]");
                var arrRMinus = this.Controls.Find("lblRightGoalMinusHK", true);
                if (arrRMinus != null && arrRMinus.Length > 0 && arrRMinus[0] is Label lblRM) lblRM.Text = string.IsNullOrEmpty(hotkeyGoalRightMinus) ? "HotKey N/A" : ("[" + hotkeyGoalRightMinus + "]");
                // lblFunction1RegHK removed (legacy)
            }
            catch { }
            // initialize obs writer folder from saved setting
            if (txtSetupOutputFolder != null && !string.IsNullOrWhiteSpace(txtSetupOutputFolder.Text))
            {
                obsWriter.SetFolder(txtSetupOutputFolder.Text);
            }

            // load txtLog from last saved txtLog.txt if present
            try
            {
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                string path = System.IO.Path.Combine(folder, "txtLog.txt");
                if (System.IO.File.Exists(path))
                {
                    try
                    {
                        string content = System.IO.File.ReadAllText(path);
                        if (txtLog != null) txtLog.Text = content;
                    }
                    catch { }
                }

                // also reload team logo images if present
                try
                {
                    string homeLogo = System.IO.Path.Combine(folder, "imglogohome.png");
                    if (System.IO.File.Exists(homeLogo) && picLogoHome != null)
                    {
                        try
                        {
                            using var img = Image.FromFile(homeLogo);
                            var copy = new Bitmap(img);
                            picLogoHome.Image?.Dispose();
                            picLogoHome.Image = copy;
                        }
                        catch { }
                    }

                    string visitLogo = System.IO.Path.Combine(folder, "imglogovisit.png");
                    if (System.IO.File.Exists(visitLogo) && picLogoVisit != null)
                    {
                        try
                        {
                            using var img2 = Image.FromFile(visitLogo);
                            var copy2 = new Bitmap(img2);
                            picLogoVisit.Image?.Dispose();
                            picLogoVisit.Image = copy2;
                        }
                        catch { }
                    }
                }
                catch { }
            }
            catch { }

            // ensure loaded durations are applied to controls (re-apply after any other initialization)
            try
            {
                ApplyLoadedDurationsToControls();
            }
            catch { }

            // initialize intermission controls and handlers
            InitializeIntermission();

            // roster textboxes: save immediately on change
            if (txtRosterLeft != null) txtRosterLeft.TextChanged += txtRosterLeft_TextChanged;
            if (txtRosterRight != null) txtRosterRight.TextChanged += txtRosterRight_TextChanged;
            // populate home and visit roster comboboxes from current setup
            try { PopulateHomeRosterComboFromSetup(); } catch { }
            try { PopulateVisitRosterComboFromSetup(); } catch { }
            try { PopulateHome2RosterComboFromSetup(); } catch { }
            try { PopulateVisit2RosterComboFromSetup(); } catch { }
            // home goal scorer controls events
            if (fnchome1roster != null) fnchome1roster.SelectedIndexChanged += fnchome1roster_SelectedIndexChanged;
            if (fnchome1descr != null) fnchome1descr.TextChanged += fnchome1descr_TextChanged;
            if (fnchome2roster != null) fnchome2roster.SelectedIndexChanged += fnchome2roster_SelectedIndexChanged;
            if (fnchome2descr != null) fnchome2descr.TextChanged += fnchome2descr_TextChanged;
            if (fnchome3descr != null) fnchome3descr.TextChanged += fnchome3descr_TextChanged;
            if (fnchome4descr != null) fnchome4descr.TextChanged += fnchome4descr_TextChanged;
            if (fnchome5descr != null) fnchome5descr.TextChanged += fnchome5descr_TextChanged;
            if (fnchome6descr != null) fnchome6descr.TextChanged += fnchome6descr_TextChanged;
            // away goal scorer controls events
            if (fncvisit1roster != null) fncvisit1roster.SelectedIndexChanged += fncvisit1roster_SelectedIndexChanged;
            if (fncvisit1descr != null) fncvisit1descr.TextChanged += fncvisit1descr_TextChanged;
            if (fncvisit2roster != null) fncvisit2roster.SelectedIndexChanged += fncvisit2roster_SelectedIndexChanged;
            if (fncvisit2descr != null) fncvisit2descr.TextChanged += fncvisit2descr_TextChanged;
            if (fncvisit3descr != null) fncvisit3descr.TextChanged += fncvisit3descr_TextChanged;
            if (fncvisit4descr != null) fncvisit4descr.TextChanged += fncvisit4descr_TextChanged;
            if (fncvisit5descr != null) fncvisit5descr.TextChanged += fncvisit5descr_TextChanged;
            if (fncvisit6descr != null) fncvisit6descr.TextChanged += fncvisit6descr_TextChanged;

            // initialize regulation minutes display
            gameClockSeconds = regulationMinutes * 60 + regulationSeconds;
            UpdateGameClockDisplay();

            // restore current operational state from existing TXT files (guarded by suppressSaveDuringLoad)
            RestoreOperationalStateFromTxt();

            // penalty presets removed; use numeric controls for durations

        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                UpdateGameClockHeader();
                UpdatePenaltiesHeader();
                UpdateFunctionsHeader();
                if (lblIntermissionHeader != null && pnlIntermission != null)
                    lblIntermissionHeader.Text = pnlIntermission.Visible ? "▼ Intermission" : "▶ Intermission";
            }
            catch
            {
                // ignore
            }
        }

        private void lblFunctionsHeader_Click(object? sender, EventArgs e)
        {
            pnlFunctions.Visible = !pnlFunctions.Visible;
            UpdateFunctionsHeader();
        }

        private void UpdateFunctionsHeader()
        {
            try
            {
                if (lblFunctionsHeader == null || pnlFunctions == null) return;
                string arrow = pnlFunctions.Visible ? "▼" : "▶";
                lblFunctionsHeader.Text = $"{arrow} Function Texts";
            }
            catch { }
        }

        private void btnBrowseOutputFolder_Click(object? sender, EventArgs e)
        {
            using var dlg = new FolderBrowserDialog();
            dlg.Description = "Select folder to save OBS text files";
            dlg.UseDescriptionForTitle = true;
            dlg.SelectedPath = string.IsNullOrWhiteSpace(txtSetupOutputFolder.Text) ? AppDomain.CurrentDomain.BaseDirectory : txtSetupOutputFolder.Text;

            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                txtSetupOutputFolder.Text = dlg.SelectedPath;
            }
        }

        private void lblPenaltiesHeader_Click(object? sender, EventArgs e)
        {
            pnlPenalties.Visible = !pnlPenalties.Visible;
            UpdatePenaltiesHeader();
        }

        private void UpdatePenaltiesHeader()
        {
            int activePenalties = 0;

            if (IsPenaltyActive(lblPenaltyPlayerLeft1, lblPenaltyTimerLeft1)) activePenalties++;
            if (IsPenaltyActive(lblPenaltyPlayerLeft2, lblPenaltyTimerLeft2)) activePenalties++;
            if (IsPenaltyActive(lblPenaltyPlayerRight1, lblPenaltyTimerRight1)) activePenalties++;
            if (IsPenaltyActive(lblPenaltyPlayerRight2, lblPenaltyTimerRight2)) activePenalties++;

            string arrow = pnlPenalties.Visible ? "▼" : "▶";
            lblPenaltiesHeader.Text = $"{arrow} Penalties ({activePenalties} active)";
        }

        private void pnlPenalties_Paint(object sender, PaintEventArgs e)
        {
        }

        private void OpenPenaltyEditor(object? sender, EventArgs e)
        {
            Label lblPlayer;
            Label lblTimer;

            if (sender == lblPenaltyTimerLeft1)
            {
                lblPlayer = lblPenaltyPlayerLeft1;
                lblTimer = lblPenaltyTimerLeft1;
            }
            else if (sender == lblPenaltyTimerLeft2)
            {
                lblPlayer = lblPenaltyPlayerLeft2;
                lblTimer = lblPenaltyTimerLeft2;
            }
            else if (sender == lblPenaltyTimerRight1)
            {
                lblPlayer = lblPenaltyPlayerRight1;
                lblTimer = lblPenaltyTimerRight1;
            }
            else if (sender == lblPenaltyTimerRight2)
            {
                lblPlayer = lblPenaltyPlayerRight2;
                lblTimer = lblPenaltyTimerRight2;
            }
            else
            {
                return;
            }

            frmAddPenalty frm = new frmAddPenalty();
            // pass configured penalty durations from Setup numeric controls to dialog defaults
            try
            {
                if (numMinorMinutes != null && numMinorSeconds != null)
                {
                    frm.MinorDefaultMinutes = (int)numMinorMinutes.Value;
                    frm.MinorDefaultSeconds = (int)numMinorSeconds.Value;
                }
                if (numMajorMinutes != null && numMajorSeconds != null)
                {
                    frm.MajorDefaultMinutes = (int)numMajorMinutes.Value;
                    frm.MajorDefaultSeconds = (int)numMajorSeconds.Value;
                }
            }
            catch { }

            // provide roster list depending on which side the button belongs to
            try
            {
                if (lblTimer == lblPenaltyTimerLeft1 || lblTimer == lblPenaltyTimerLeft2)
                {
                    frm.PlayerList = ParseRosterText(txtRosterLeft?.Text ?? string.Empty);
                }
                else
                {
                    frm.PlayerList = ParseRosterText(txtRosterRight?.Text ?? string.Empty);
                }
            }
            catch { }

            if (lblPlayer.Text != "00")
            {
                string currentPlayerNumber = lblPlayer.Text.Trim();
                string currentPenaltyType = penaltyTypes.TryGetValue(lblPlayer, out string? storedType)
                    ? storedType ?? string.Empty
                    : string.Empty;
                int currentSeconds = TryGetTimeSeconds(lblTimer, out int remainingSeconds)
                    ? remainingSeconds
                    : 0;

                frm.Load += (_, _) =>
                {
                    try
                    {
                        ComboBox? playersCombo = frm.Controls.Find("cmbPlayers", true).OfType<ComboBox>().FirstOrDefault();
                        int matchingIndex = -1;
                        if (playersCombo != null)
                        {
                            for (int i = 0; i < playersCombo.Items.Count; i++)
                            {
                                if (playersCombo.Items[i] is string item &&
                                    item.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() == currentPlayerNumber)
                                {
                                    matchingIndex = i;
                                    break;
                                }
                            }
                        }

                        if (matchingIndex >= 0 && playersCombo != null)
                        {
                            playersCombo.SelectedIndex = matchingIndex;
                        }
                        else
                        {
                            frm.PlayerNumber = currentPlayerNumber;
                        }

                        if (!string.IsNullOrWhiteSpace(currentPenaltyType))
                        {
                            frm.PenaltyType = currentPenaltyType;
                        }

                        frm.Minutes = currentSeconds / 60;
                        frm.Seconds = currentSeconds % 60;
                    }
                    catch { }
                };
            }

            if (lblPlayer.Text != "00")
            {
                frm.PlayerNumber = lblPlayer.Text;

                if (TryGetTimeSeconds(lblTimer, out int currentSeconds))
                {
                    frm.Minutes = currentSeconds / 60;
                    frm.Seconds = currentSeconds % 60;
                }
            }

            frm.TopMost = this.TopMost;
            DialogResult result = frm.ShowDialog(this);

            if (result == DialogResult.OK)
            {
                lblPlayer.Text = string.IsNullOrWhiteSpace(frm.PlayerNumber)
                    ? "00"
                    : frm.PlayerNumber.Trim();

                lblTimer.Text = $"{frm.Minutes:00}:{frm.Seconds:00}";
                penaltyPlayerNames[lblPlayer] = ResolvePenaltyPlayerName(frm.PlayerList, lblPlayer.Text);
                penaltyTypes[lblPlayer] = frm.PenaltyType ?? string.Empty;
                WritePenaltySlotFiles(lblPlayer, lblTimer);

                if (EnableAutoPenaltyWrites)
                {
                    bool isHomeLast = lblTimer == lblPenaltyTimerLeft1 || lblTimer == lblPenaltyTimerLeft2;
                    WriteLastPenaltyFiles(isHomeLast, lblPlayer.Text.Trim(), ResolvePenaltyPlayerName(frm.PlayerList, lblPlayer.Text), frm.PenaltyType ?? string.Empty);
                }

                // append penalty event to txtLog
                try
                {
                    string playerNumber = frm.PlayerNumber?.Trim() ?? string.Empty;
                    string playerName = string.Empty;
                    try
                    {
                        if (frm.PlayerList != null)
                        {
                            var match = frm.PlayerList.FirstOrDefault(p => (p.Number ?? string.Empty).Trim() == playerNumber);
                            if (!string.IsNullOrWhiteSpace(match.Name)) playerName = match.Name;
                        }
                    }
                    catch { }

                    string team = (lblTimer == lblPenaltyTimerLeft1 || lblTimer == lblPenaltyTimerLeft2)
                        ? (txtSetupTeamLeft?.Text ?? lblTeamLeft?.Text ?? string.Empty)
                        : (txtSetupTeamRight?.Text ?? lblTeamRight?.Text ?? string.Empty);

                    AppendPenaltyLogEntry(team, frm.PenaltyType ?? string.Empty, playerNumber, playerName);

                    // If the dialog requested auto-write for home penalties and this is a home side,
                    // update the fnchome2roster and fnchome2descr controls (only for home side as requested).
                    try
                    {
                        bool isHome = lblTimer == lblPenaltyTimerLeft1 || lblTimer == lblPenaltyTimerLeft2;
                        bool isVisit = lblTimer == lblPenaltyTimerRight1 || lblTimer == lblPenaltyTimerRight2;
                        // apply auto-write for home and visit depending on global flags
                        if ((isHome && EnableAutoPenaltyWrites && frm.Owner is null) || (isHome && EnableAutoPenaltyWrites))
                        {
                            // Update roster combo: select matching item if exists, otherwise set Text and clear selection
                            try
                            {
                                if (fnchome2roster != null)
                                {
                                    string matchPrefix = playerNumber ?? string.Empty;
                                    int found = -1;
                                    for (int i = 0; i < fnchome2roster.Items.Count; i++)
                                    {
                                        if (fnchome2roster.Items[i] is string s && s.StartsWith(matchPrefix, StringComparison.Ordinal))
                                        {
                                            found = i;
                                            break;
                                        }
                                    }
                                    if (found >= 0)
                                    {
                                        fnchome2roster.SelectedIndex = found;
                                    }
                                    else
                                    {
                                        fnchome2roster.Text = playerNumber ?? string.Empty;
                                        fnchome2roster.SelectedIndex = -1;
                                    }
                                }
                            }
                            catch { }

                            // Update description control with penalty type
                            try
                            {
                                if (fnchome2descr != null)
                                {
                                    fnchome2descr.Text = frm.PenaltyType ?? string.Empty;
                                }
                            }
                            catch { }
                        }
                        else if (isVisit && EnableAutoPenaltyWrites)
                        {
                            try
                            {
                                if (fncvisit2roster != null)
                                {
                                    string matchPrefix = playerNumber ?? string.Empty;
                                    int found = -1;
                                    for (int i = 0; i < fncvisit2roster.Items.Count; i++)
                                    {
                                        if (fncvisit2roster.Items[i] is string s && s.StartsWith(matchPrefix, StringComparison.Ordinal))
                                        {
                                            found = i;
                                            break;
                                        }
                                    }
                                    if (found >= 0)
                                    {
                                        fncvisit2roster.SelectedIndex = found;
                                    }
                                    else
                                    {
                                        fncvisit2roster.Text = playerNumber ?? string.Empty;
                                        fncvisit2roster.SelectedIndex = -1;
                                    }
                                }
                            }
                            catch { }

                            try
                            {
                                if (fncvisit2descr != null)
                                {
                                    fncvisit2descr.Text = frm.PenaltyType ?? string.Empty;
                                }
                            }
                            catch { }
                        }
                    }
                    catch { }
                }
                catch { }
            }
            else if (result == DialogResult.Abort)
            {
                ClearPenaltySlot(lblPlayer, lblTimer);
                WritePenaltySlotFiles(lblPlayer, lblTimer);
            }

            UpdatePenaltiesHeader();
        }

        private void PenaltyTimer_Click(object? sender, EventArgs e)
        {
            if (sender is Label timer &&
                (timer == lblPenaltyTimerLeft1 ||
                 timer == lblPenaltyTimerLeft2 ||
                 timer == lblPenaltyTimerRight1 ||
                 timer == lblPenaltyTimerRight2))
            {
                OpenPenaltyEditor(timer, e);
            }
        }

        private void btnPenDeleteLeft1_Click(object? sender, EventArgs e)
        {
            Label lblPlayer;
            Label lblTimer;

            if (sender == btnPenDeleteLeft1)
            {
                lblPlayer = lblPenaltyPlayerLeft1;
                lblTimer = lblPenaltyTimerLeft1;
            }
            else if (sender == btnPenDeleteLeft2)
            {
                lblPlayer = lblPenaltyPlayerLeft2;
                lblTimer = lblPenaltyTimerLeft2;
            }
            else if (sender == btnPenDeleteRight1)
            {
                lblPlayer = lblPenaltyPlayerRight1;
                lblTimer = lblPenaltyTimerRight1;
            }
            else if (sender == btnPenDeleteRight2)
            {
                lblPlayer = lblPenaltyPlayerRight2;
                lblTimer = lblPenaltyTimerRight2;
            }
            else
            {
                return;
            }

            ClearPenaltySlot(lblPlayer, lblTimer);
            WritePenaltySlotFiles(lblPlayer, lblTimer);
            UpdatePenaltiesHeader();
        }

        //private void lblGameClockHeader_Click
        private void lblGameClockHeader_Click(object? sender, EventArgs e)
        {
            pnlGameClock.Visible = !pnlGameClock.Visible;
            UpdateGameClockHeader();
        }

        private void lblIntermissionHeader_Click(object? sender, EventArgs e)
        {
            pnlIntermission.Visible = !pnlIntermission.Visible;
            UpdateIntermissionHeader();
        }

        private void btnGameClockStartStop_Click(object? sender, EventArgs e)
        {
            if (gameClockRunning)
            {
                StopGameClock();
            }
            else if (gameClockSeconds > 0)
            {
                // Prevent starting the game clock while intermission is running
                if (intermissionRunning) return;
                StartGameClock();
            }
        }

        private void StartGameClock()
        {
            gameClockRunning = true;
            gameTimer.Start();
            Debug.WriteLine($"[DEBUG] StartGameClock called. gameClockSeconds={gameClockSeconds}");
            UpdateGameClockButton();
            UpdateGameClockHeader();
        }

        private void StopGameClock()
        {
            gameTimer.Stop();
            gameClockRunning = false;
            Debug.WriteLine("[DEBUG] StopGameClock called.");
            UpdateGameClockButton();
            UpdateGameClockHeader();
        }

        private void gameTimer_Tick(object? sender, EventArgs e)
        {
            if (!gameClockRunning) return;
            if (gameClockSeconds > 0)
            {
                gameClockSeconds--;
                Debug.WriteLine($"[DEBUG] gameTimer_Tick: gameClockSeconds={gameClockSeconds}");
                UpdateGameClockDisplay();
                Debug.WriteLine("[DEBUG] Calling DecreaseAllActivePenalties()");
                DecreaseAllActivePenalties();
                // update OBS files every tick
                WriteObsFiles();
            }

            if (gameClockSeconds <= 0)
            {
                gameClockSeconds = 0;
                StopGameClock();
                UpdateGameClockDisplay();
            }
        }

        private void InitializeIntermission()
        {
            try
            {
                intermissionTimer.Interval = 1000;
                intermissionTimer.Tick += IntermissionTimer_Tick;

                if (numIntermissionMinutes != null) numIntermissionMinutes.ValueChanged += (s, e) => { if (!suppressSaveDuringLoad) SaveSetup(); };
                if (numIntermissionSeconds != null) numIntermissionSeconds.ValueChanged += (s, e) => { if (!suppressSaveDuringLoad) SaveSetup(); };

                if (btnIntermissionStartStop != null) btnIntermissionStartStop.Click += BtnIntermissionStartStop_Click;

                if (btnIntermissionReset != null) btnIntermissionReset.Click += btnIntermissionReset_Click;
                if (btnIntermissionMinutePlus != null) btnIntermissionMinutePlus.Click += (s, e) => AdjustIntermission(60);
                if (btnIntermissionMinuteMinus != null) btnIntermissionMinuteMinus.Click += (s, e) => AdjustIntermission(-60);
                if (btnIntermissionSecondPlus != null) btnIntermissionSecondPlus.Click += (s, e) => AdjustIntermission(1);
                if (btnIntermissionSecondMinus != null) btnIntermissionSecondMinus.Click += (s, e) => AdjustIntermission(-1);

                // initial Intermission clock = default duration configured in SETUP
                intermissionSecondsRemaining = GetIntermissionSecondsFromControls();
                UpdateIntermissionDisplay();
            }
            catch { }
        }

        private void btnIntermissionReset_Click(object? sender, EventArgs e)
        {
            intermissionRunning = false;
            intermissionTimer.Stop();
            intermissionSecondsRemaining = GetIntermissionSecondsFromControls();
            FinishIntermissionStateChange();
        }

        private void AdjustIntermission(int deltaSeconds)
        {
            intermissionSecondsRemaining = Math.Max(0, intermissionSecondsRemaining + deltaSeconds);
            UpdateIntermissionDisplay();
            if (intermissionRunning) WriteObsFiles();
        }

        // refresh UI and write the shared clock TXT (Intermission value if running, otherwise Main Clock value)
        private void FinishIntermissionStateChange()
        {
            try
            {
                UpdateIntermissionDisplay();
                UpdateIntermissionHeader();
                UpdateGameClockButton();
            }
            catch { }
            WriteObsFiles();
        }

        private void BtnIntermissionStartStop_Click(object? sender, EventArgs e)
        {
            if (!intermissionRunning)
            {
                // main clock must not be running
                if (gameClockRunning) return;
                if (intermissionSecondsRemaining <= 0) return;
                intermissionRunning = true;
                intermissionTimer.Start();
            }
            else
            {
                intermissionRunning = false;
                intermissionTimer.Stop();
            }
            FinishIntermissionStateChange();
        }

        private int GetIntermissionSecondsFromControls()
        {
            int m = (numIntermissionMinutes != null) ? (int)numIntermissionMinutes.Value : 0;
            int s = (numIntermissionSeconds != null) ? (int)numIntermissionSeconds.Value : 0;
            return Math.Max(0, m * 60 + s);
        }

        private void IntermissionTimer_Tick(object? sender, EventArgs e)
        {
            if (!intermissionRunning) return;
            intermissionSecondsRemaining = Math.Max(0, intermissionSecondsRemaining - 1);
            if (intermissionSecondsRemaining == 0)
            {
                intermissionRunning = false;
                intermissionTimer.Stop();
            }
            FinishIntermissionStateChange();
        }

        private void UpdateIntermissionDisplay()
        {
            if (lblIntermissionClock != null) lblIntermissionClock.Text = FormatTime(Math.Max(0, intermissionSecondsRemaining));
        }

        private void btnGameClockReset_Click(object? sender, EventArgs e)
        {
            StopGameClock();
            // reset to configured regulation time (minutes + seconds)
            gameClockSeconds = regulationMinutes * 60 + regulationSeconds;
            UpdateGameClockDisplay();
            WriteObsFiles();
        }

        private void btnMinutePlus_Click(object? sender, EventArgs e)
        {
            gameClockSeconds += 60;
            UpdateGameClockDisplay();
        }

        private void btnMinuteMinus_Click(object? sender, EventArgs e)
        {
            gameClockSeconds = Math.Max(0, gameClockSeconds - 60);
            UpdateGameClockDisplay();
        }

        private void btnSecondPlus_Click(object? sender, EventArgs e)
        {
            gameClockSeconds += 1;
            UpdateGameClockDisplay();
        }

        private void btnSecondMinus_Click(object? sender, EventArgs e)
        {
            gameClockSeconds = Math.Max(0, gameClockSeconds - 1);
            UpdateGameClockDisplay();
        }

        private void cmbPeriod_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (cmbPeriod.SelectedItem is string item)
            {
                ApplyPeriod(item);
            }
        }

        private void cmbPeriod_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                ApplyPeriod(cmbPeriod.Text);
            }
        }

        private void cmbPeriod_Validating(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            ApplyPeriod(cmbPeriod.Text);
        }

        private void ApplyPeriod(string? period)
        {
            string value = (period ?? string.Empty).Trim();
            if (value == selectedPeriod)
            {
                return;
            }

            selectedPeriod = value;
            UpdatePeriodDisplay();
            WriteObsFiles();
        }

        private void UpdateGameClockDisplay()
        {
            lblGameClock.Text = FormatTime(gameClockSeconds);
        }

        private void SetRegulationMinutes(int minutes)
        {
            SetRegulationMinutesSeconds(minutes, 0);
        }

        private void SetRegulationMinutesSeconds(int minutes, int seconds)
        {
            regulationMinutes = Math.Max(0, minutes);
            regulationSeconds = Math.Max(0, Math.Min(59, seconds));
            if (!gameClockRunning)
            {
                gameClockSeconds = regulationMinutes * 60 + regulationSeconds;
                UpdateGameClockDisplay();
            }
            try { if (numGameDurationMinutes != null) numGameDurationMinutes.Value = regulationMinutes; } catch { }
            try { if (numGameDurationSeconds != null) numGameDurationSeconds.Value = regulationSeconds; } catch { }
            SaveSetup();
        }

        private void numGameDurationMinutes_ValueChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            try
            {
                if (numGameDurationMinutes != null && numGameDurationSeconds != null)
                {
                    SetRegulationMinutesSeconds((int)numGameDurationMinutes.Value, (int)numGameDurationSeconds.Value);
                }
            }
            catch { }
        }

        private void numGameDurationSeconds_ValueChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            try
            {
                if (numGameDurationMinutes != null && numGameDurationSeconds != null)
                {
                    SetRegulationMinutesSeconds((int)numGameDurationMinutes.Value, (int)numGameDurationSeconds.Value);
                }
            }
            catch { }
        }

        private void numOvertimeMinutes_ValueChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            try
            {
                if (numOvertimeMinutes != null && numOvertimeSeconds != null)
                {
                    // update internal vars and reflect
                    overtimeMinutes = (int)numOvertimeMinutes.Value;
                    overtimeSeconds = (int)numOvertimeSeconds.Value;
                    SetOvertimeMinutesSeconds(overtimeMinutes, overtimeSeconds);
                    if (!suppressSaveDuringLoad) SaveSetup();
                }
            }
            catch { }
        }

        private void numOvertimeSeconds_ValueChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            try
            {
                if (numOvertimeMinutes != null && numOvertimeSeconds != null)
                {
                    overtimeMinutes = (int)numOvertimeMinutes.Value;
                    overtimeSeconds = (int)numOvertimeSeconds.Value;
                    SetOvertimeMinutesSeconds(overtimeMinutes, overtimeSeconds);
                    if (!suppressSaveDuringLoad) SaveSetup();
                }
            }
            catch { }
        }

        private void numMinorMinutes_ValueChanged(object? sender, EventArgs e)
        {
            try
            {
                if (!suppressSaveDuringLoad) SaveSetup();
            }
            catch { }
        }

        private void numMinorSeconds_ValueChanged(object? sender, EventArgs e)
        {
            try
            {
                if (!suppressSaveDuringLoad) SaveSetup();
            }
            catch { }
        }

        private void numMajorMinutes_ValueChanged(object? sender, EventArgs e)
        {
            try
            {
                if (!suppressSaveDuringLoad) SaveSetup();
            }
            catch { }
        }

        private void numMajorSeconds_ValueChanged(object? sender, EventArgs e)
        {
            try
            {
                if (!suppressSaveDuringLoad) SaveSetup();
            }
            catch { }
        }

        private void SetOvertimeMinutesSeconds(int m, int s)
        {
            try
            {
                if (numOvertimeMinutes != null) numOvertimeMinutes.Value = Math.Min(numOvertimeMinutes.Maximum, Math.Max(numOvertimeMinutes.Minimum, m));
                if (numOvertimeSeconds != null) numOvertimeSeconds.Value = Math.Min(numOvertimeSeconds.Maximum, Math.Max(numOvertimeSeconds.Minimum, s));
            }
            catch { }
        }

        private void UpdatePeriodDisplay()
        {
            if (cmbPeriod.Text != selectedPeriod)
            {
                cmbPeriod.Text = selectedPeriod;
            }
        }

        private void UpdateGameClockButton()
        {
            btnGameClockStartStop.Text = gameClockRunning ? "STOP" : "START";
            // default: green when stopped, red when running
            btnGameClockStartStop.BackColor = gameClockRunning ? Color.Red : Color.LightGreen;
            // when using custom BackColor, disable UseVisualStyleBackColor to ensure color is shown
            btnGameClockStartStop.UseVisualStyleBackColor = false;
            try
            {
                if (lblGameClockStartStopHK != null)
                {
                    lblGameClockStartStopHK.Text = string.IsNullOrEmpty(hotkeyStartStop)
                        ? "HotKey N/A"
                        : ("[" + hotkeyStartStop + "]");
                }
                // disable intermission start button while game clock is running
                if (btnIntermissionStartStop != null)
                {
                    btnIntermissionStartStop.Enabled = !gameClockRunning;
                }
            }
            catch { }
        }

        private void UpdateGameClockHeader()
        {
            string arrow = pnlGameClock.Visible ? "▼" : "▶";
            string status = gameClockRunning ? "running" : "stopped";
            lblGameClockHeader.Text = $"{arrow} Game Clock ({status})";
        }

        private void UpdateIntermissionHeader()
        {
            string arrow = pnlIntermission.Visible ? "▼" : "▶";
            string status = intermissionRunning ? "running" : "stopped";
            lblIntermissionHeader.Text = $"{arrow} Intermission ({status})";
            try
            {
                // update intermission start/stop button visuals
                if (btnIntermissionStartStop != null)
                {
                    btnIntermissionStartStop.Text = intermissionRunning ? "Stop" : "Start";
                    btnIntermissionStartStop.BackColor = intermissionRunning ? Color.LightGreen : SystemColors.Control;
                    btnIntermissionStartStop.UseVisualStyleBackColor = !intermissionRunning;
                }
                // disable game clock start button while intermission is running
                if (btnGameClockStartStop != null)
                {
                    btnGameClockStartStop.Enabled = !intermissionRunning;
                }
            }
            catch { }
        }

        private void DecreaseAllActivePenalties()
        {
            DecreasePenalty(lblPenaltyPlayerLeft1, lblPenaltyTimerLeft1);
            DecreasePenalty(lblPenaltyPlayerLeft2, lblPenaltyTimerLeft2);
            DecreasePenalty(lblPenaltyPlayerRight1, lblPenaltyTimerRight1);
            DecreasePenalty(lblPenaltyPlayerRight2, lblPenaltyTimerRight2);
            UpdatePenaltiesHeader();
            // ensure OBS files reflect penalty updates
            WriteObsFiles();
        }

        private void DecreasePenalty(Label lblPlayer, Label lblTimer)
        {
            if (!IsPenaltyActive(lblPlayer, lblTimer))
            {
                return;
            }

            if (!TryGetTimeSeconds(lblTimer, out int totalSeconds))
            {
                return;
            }

            totalSeconds = Math.Max(0, totalSeconds - 1);

            if (totalSeconds == 0)
            {
                ClearPenaltySlot(lblPlayer, lblTimer);
                WritePenaltySlotFiles(lblPlayer, lblTimer);
            }
            else
            {
                lblTimer.Text = FormatTime(totalSeconds);
                WritePenaltyTimerFile(lblTimer, PenaltyFileNames(lblTimer).timerFile);
            }
        }

        private static bool IsPenaltyActive(Label lblPlayer, Label lblTimer)
        {
            // Consider a penalty active when its timer label contains a valid non-zero time.
            // Allow player number to be "00" (unknown) and still treat the penalty as active.
            return lblTimer.Text != "00:00" &&
                   TryGetTimeSeconds(lblTimer, out int seconds) &&
                   seconds > 0;
        }

        private static bool TryGetTimeSeconds(Label lblTimer, out int totalSeconds)
        {
            totalSeconds = 0;
            string[] parts = lblTimer.Text.Split(':');

            if (parts.Length != 2 ||
                !int.TryParse(parts[0], out int minutes) ||
                !int.TryParse(parts[1], out int seconds))
            {
                return false;
            }

            totalSeconds = Math.Max(0, (minutes * 60) + seconds);
            return true;
        }

        private static readonly Dictionary<Label, string> penaltyPlayerNames = new();
        private static readonly Dictionary<Label, string> penaltyTypes = new();

        private static void ClearPenaltySlot(Label lblPlayer, Label lblTimer)
        {
            lblPlayer.Text = "00";
            lblTimer.Text = "00:00";
            penaltyPlayerNames.Remove(lblPlayer);
            penaltyTypes.Remove(lblPlayer);
        }

        private static string PenaltyPlayerValue(Label lblPlayer)
        {
            string number = lblPlayer.Text.Trim();
            string name = penaltyPlayerNames.TryGetValue(lblPlayer, out string? value) ? value : string.Empty;
            return string.IsNullOrWhiteSpace(name) ? number : $"{number} {name}";
        }

        private static string ResolvePenaltyPlayerName(IEnumerable<(string Number, string Name)>? roster, string number)
        {
            if (roster == null || string.IsNullOrWhiteSpace(number)) return string.Empty;
            var match = roster.FirstOrDefault(p => (p.Number ?? string.Empty).Trim() == number.Trim());
            return (match.Name ?? string.Empty).Trim();
        }

        private void WriteGoalFiles(string scorer, string assist, bool home, bool addAssistPrefix = false)
        {
            string suffix = home ? "home" : "visitors";
            string[] parts = (scorer ?? string.Empty).Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
            obsWriter.WritePenaltyFile($"goalnumber{suffix}.txt", parts.Length > 0 ? parts[0] : string.Empty);
            obsWriter.WritePenaltyFile($"goalname{suffix}.txt", parts.Length > 1 ? parts[1] : string.Empty);

            // Apply ASSIST prefix to TXT file if enabled and assist is not empty
            string assistValue = assist ?? string.Empty;
            if (addAssistPrefix && !string.IsNullOrWhiteSpace(assistValue))
            {
                assistValue = "ASSIST " + assistValue;
            }
            obsWriter.WritePenaltyFile($"goalassist{suffix}.txt", assistValue);
        }

        private void WriteLastPenaltyFiles(bool home, string number, string name, string type)
        {
            string suffix = home ? "home" : "visit";
            obsWriter.WritePenaltyFile($"lastpenalty{suffix}number.txt", number ?? string.Empty);
            obsWriter.WritePenaltyFile($"lastpenalty{suffix}name.txt", name ?? string.Empty);
            obsWriter.WritePenaltyFile($"lastpenalty{suffix}type.txt", type ?? string.Empty);
        }

        private static string FormatTime(int totalSeconds)
        {
            totalSeconds = Math.Max(0, totalSeconds);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            return $"{minutes:00}:{seconds:00}";
        }

        // Compose current state and write to OBS files
        private void WriteObsFiles()
        {
            try
            {
                string teamLeft = lblTeamLeft.Text ?? string.Empty;
                string teamRight = lblTeamRight.Text ?? string.Empty;
                string scoreLeft = lblScoreLeft.Text ?? string.Empty;
                string scoreRight = lblScoreRight.Text ?? string.Empty;
                string period = cmbPeriod.Text ?? string.Empty;
                // if intermission is running, prefer intermission display; otherwise prefer game clock
                string clock = lblGameClock.Text ?? string.Empty;
                try
                {
                    if (intermissionRunning)
                    {
                        clock = FormatTime(Math.Max(0, intermissionSecondsRemaining));
                    }
                }
                catch { }

                obsWriter.WriteState(teamLeft, teamRight, scoreLeft, scoreRight, period, clock);

                WritePenaltySlotFiles(lblPenaltyPlayerLeft1, lblPenaltyTimerLeft1, "playerpenhome.txt", "chronometerpenhome.txt");
                WritePenaltySlotFiles(lblPenaltyPlayerLeft2, lblPenaltyTimerLeft2, "playerpenhome2.txt", "chronometerpenhome2.txt");
                WritePenaltySlotFiles(lblPenaltyPlayerRight1, lblPenaltyTimerRight1, "playerpenvisitors.txt", "chronometerpenvisitors.txt");
                WritePenaltySlotFiles(lblPenaltyPlayerRight2, lblPenaltyTimerRight2, "playerpenvisitors2.txt", "chronometerpenvisitors2.txt");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] WriteObsFiles: {ex.Message}");
            }
        }

        // Write one penalty slot: player TXT (number/name) and timer TXT (MM:SS), empty when inactive
        private void WritePenaltySlotFiles(Label lblPlayer, Label lblTimer, string playerFile, string timerFile)
        {
            bool active = IsPenaltyActive(lblPlayer, lblTimer);
            string player = active ? PenaltyPlayerValue(lblPlayer) : string.Empty;
            obsWriter.WritePenaltyFile(playerFile, player);
            WritePenaltyTimerFile(lblTimer, timerFile);
            string type = active && penaltyTypes.TryGetValue(lblPlayer, out string? penaltyType) ? penaltyType ?? string.Empty : string.Empty;
            obsWriter.WritePenaltyFile(PenaltyTypeFileName(lblTimer), type);
        }

        // Write one penalty slot timer to its own TXT: MM:SS when active, empty otherwise
        private void WritePenaltyTimerFile(Label lblTimer, string fileName)
        {
            string value = string.Empty;
            if (TryGetTimeSeconds(lblTimer, out int totalSeconds) && totalSeconds > 0)
            {
                value = FormatTime(totalSeconds);
            }

            obsWriter.WritePenaltyFile(fileName, value);
        }

        private (string playerFile, string timerFile) PenaltyFileNames(Label lblTimer)
        {
            if (lblTimer == lblPenaltyTimerLeft1) return ("playerpenhome.txt", "chronometerpenhome.txt");
            if (lblTimer == lblPenaltyTimerLeft2) return ("playerpenhome2.txt", "chronometerpenhome2.txt");
            if (lblTimer == lblPenaltyTimerRight1) return ("playerpenvisitors.txt", "chronometerpenvisitors.txt");
            if (lblTimer == lblPenaltyTimerRight2) return ("playerpenvisitors2.txt", "chronometerpenvisitors2.txt");
            return (string.Empty, string.Empty);
        }

        private string PenaltyTypeFileName(Label lblTimer)
        {
            if (lblTimer == lblPenaltyTimerLeft1) return "penaltytypehome.txt";
            if (lblTimer == lblPenaltyTimerLeft2) return "penaltytypehome2.txt";
            if (lblTimer == lblPenaltyTimerRight1) return "penaltytypevisitors.txt";
            if (lblTimer == lblPenaltyTimerRight2) return "penaltytypevisitors2.txt";
            return string.Empty;
        }

        private void WritePenaltySlotFiles(Label lblPlayer, Label lblTimer)
        {
            var (playerFile, timerFile) = PenaltyFileNames(lblTimer);
            WritePenaltySlotFiles(lblPlayer, lblTimer, playerFile, timerFile);
        }

        private void RestorePenaltySlotsFromFiles()
        {
            RestorePenaltySlot(lblPenaltyPlayerLeft1, lblPenaltyTimerLeft1);
            RestorePenaltySlot(lblPenaltyPlayerLeft2, lblPenaltyTimerLeft2);
            RestorePenaltySlot(lblPenaltyPlayerRight1, lblPenaltyTimerRight1);
            RestorePenaltySlot(lblPenaltyPlayerRight2, lblPenaltyTimerRight2);
            UpdatePenaltiesHeader();
        }

        // Restored penalties stay paused until Game Clock is started
        private void RestorePenaltySlot(Label lblPlayer, Label lblTimer)
        {
            var (playerFile, timerFile) = PenaltyFileNames(lblTimer);
            string player = obsWriter.ReadPenaltyFile(playerFile);
            string time = obsWriter.ReadPenaltyFile(timerFile);

            if (!string.IsNullOrWhiteSpace(player) &&
                TimeSpan.TryParseExact(time, @"mm\:ss", System.Globalization.CultureInfo.InvariantCulture, out TimeSpan span) &&
                span > TimeSpan.Zero)
            {
                string[] playerParts = player.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                lblPlayer.Text = playerParts[0];
                penaltyPlayerNames[lblPlayer] = playerParts.Length > 1 ? playerParts[1] : string.Empty;
                penaltyTypes[lblPlayer] = obsWriter.ReadPenaltyFile(PenaltyTypeFileName(lblTimer));
                lblTimer.Text = FormatTime((int)span.TotalSeconds);
            }
            else
            {
                ClearPenaltySlot(lblPlayer, lblTimer);
            }
        }

        // Goal buttons: increment/decrement scores and update OBS files
        private void btnGoalPlusLeft_Click(object? sender, EventArgs e)
        {
            if (!int.TryParse(lblScoreLeft.Text, out int score)) score = 0;
            score = Math.Max(0, score + 1);
            lblScoreLeft.Text = score.ToString();
            WriteObsFiles();
        }

        private void btnGoalAddLeft_Click(object? sender, EventArgs e)
        {
            try
            {
                var frm = new frmAddGoalHome();
                frm.PlayerList = ParseRosterText(txtRosterLeft?.Text ?? string.Empty);
                frm.TopMost = this.TopMost;
                var res = frm.ShowDialog(this);
                if (res == DialogResult.OK)
                {
                    // increment home score because goal was confirmed in dialog
                    try
                    {
                        if (!int.TryParse(lblScoreLeft.Text, out int sleft)) sleft = 0;
                        sleft = Math.Max(0, sleft + 1);
                        lblScoreLeft.Text = sleft.ToString();
                        WriteObsFiles();
                    }
                    catch { }
                    try
                    {
                        string src = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "lastgoalhome.txt");
                        string destFolder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                        string dest = Path.Combine(destFolder, "lastgoalhome.txt");
                        if (File.Exists(src))
                        {
                            File.Copy(src, dest, true);
                        }
                    }
                    catch { }
                    WriteGoalFiles(frm.SelectedScorer, frm.SelectedAssist, true, AddAssistPrefixEnabled);
                    // log goal event (only for Add dialog, not + buttons)
                    try
                    {
                        string scorer = string.Empty;
                        string assist = string.Empty;
                        try { scorer = frm.SelectedScorer; } catch { }
                        try { assist = frm.SelectedAssist; } catch { }

                        string playerNumber = string.Empty;
                        string playerName = string.Empty;
                        if (!string.IsNullOrWhiteSpace(scorer))
                        {
                            var parts = scorer.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                            playerNumber = parts.Length > 0 ? parts[0] : string.Empty;
                            playerName = parts.Length > 1 ? parts[1] : string.Empty;
                        }

                        // Aggiorna automaticamente i campi funzione:
                        // - fnchome1descr: assist (se presente, altrimenti svuota; con fallback da lastgoalhome.txt)
                        // - fnchome1roster: scorer
                        if (EnableAutoGoalWrites)
                            try
                            {
                                // prepara dati assist dal dialog
                                string assistNumber = string.Empty;
                                string assistName = string.Empty;
                                if (!string.IsNullOrWhiteSpace(assist))
                                {
                                    var aparts = assist.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                                    assistNumber = aparts.Length > 0 ? aparts[0] : string.Empty;
                                    assistName = aparts.Length > 1 ? aparts[1] : string.Empty;
                                }
                                else
                                {
                                    // fallback: prova a leggere Assist: da lastgoalhome.txt
                                    try
                                    {
                                        string folder = AppDomain.CurrentDomain.BaseDirectory;
                                        string alt = obsWriter?.CurrentFolder ?? string.Empty;
                                        string[] candidates = new[] {
                                        Path.Combine(folder, "lastgoalhome.txt"),
                                        Path.Combine(alt, "lastgoalhome.txt")
                                    };
                                        foreach (var path in candidates)
                                        {
                                            try
                                            {
                                                if (string.IsNullOrWhiteSpace(path)) continue;
                                                if (!File.Exists(path)) continue;
                                                var lines = File.ReadAllLines(path);
                                                foreach (var line in lines)
                                                {
                                                    if (line.TrimStart().StartsWith("Assist:", StringComparison.OrdinalIgnoreCase))
                                                    {
                                                        var val = line.Substring(line.IndexOf(':') + 1).Trim();
                                                        if (!string.IsNullOrWhiteSpace(val))
                                                        {
                                                            var parts = val.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                                                            assistNumber = parts.Length > 0 ? parts[0] : string.Empty;
                                                            assistName = parts.Length > 1 ? parts[1] : string.Empty;
                                                        }
                                                        break;
                                                    }
                                                }
                                                if (!string.IsNullOrWhiteSpace(assistNumber) || !string.IsNullOrWhiteSpace(assistName)) break;
                                            }
                                            catch { }
                                        }
                                    }
                                    catch { }
                                }

                                // se scorer vuoto, prova fallback su lastgoalhome.txt
                                if (string.IsNullOrWhiteSpace(playerNumber) && string.IsNullOrWhiteSpace(playerName))
                                {
                                    try
                                    {
                                        string folder = AppDomain.CurrentDomain.BaseDirectory;
                                        string alt = obsWriter?.CurrentFolder ?? string.Empty;
                                        string[] candidates = new[] {
                                        Path.Combine(folder, "lastgoalhome.txt"),
                                        Path.Combine(alt, "lastgoalhome.txt")
                                    };
                                        foreach (var path in candidates)
                                        {
                                            try
                                            {
                                                if (string.IsNullOrWhiteSpace(path)) continue;
                                                if (!File.Exists(path)) continue;
                                                var lines = File.ReadAllLines(path);
                                                foreach (var line in lines)
                                                {
                                                    if (line.TrimStart().StartsWith("Scorer:", StringComparison.OrdinalIgnoreCase))
                                                    {
                                                        var val = line.Substring(line.IndexOf(':') + 1).Trim();
                                                        if (!string.IsNullOrWhiteSpace(val))
                                                        {
                                                            var parts = val.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                                                            playerNumber = parts.Length > 0 ? parts[0] : string.Empty;
                                                            playerName = parts.Length > 1 ? parts[1] : string.Empty;
                                                        }
                                                        break;
                                                    }
                                                }
                                                if (!string.IsNullOrWhiteSpace(playerNumber) || !string.IsNullOrWhiteSpace(playerName)) break;
                                            }
                                            catch { }
                                        }
                                    }
                                    catch { }
                                }

                                if (fnchome1descr != null)
                                {
                                    string descAssist = (assistNumber + " " + assistName).Trim();
                                    fnchome1descr.Text = string.IsNullOrWhiteSpace(descAssist) ? string.Empty : descAssist;
                                }
                                // Aggiorna il controllo roster casa: seleziona l'item corrispondente se presente, altrimenti imposta Text.
                                try
                                {
                                    if (fnchome1roster != null)
                                    {
                                        string rosterVal = string.Empty;
                                        if (!string.IsNullOrWhiteSpace(playerNumber)) rosterVal = string.IsNullOrWhiteSpace(playerName) ? playerNumber : (playerNumber + " " + playerName);
                                        if (!string.IsNullOrWhiteSpace(rosterVal))
                                        {
                                            bool found = false;
                                            for (int i = 0; i < fnchome1roster.Items.Count; i++)
                                            {
                                                var item = (fnchome1roster.Items[i]?.ToString() ?? string.Empty).Trim();
                                                if (string.Equals(item, rosterVal, StringComparison.OrdinalIgnoreCase)
                                                    || (!string.IsNullOrWhiteSpace(playerNumber) && item.StartsWith(playerNumber, StringComparison.OrdinalIgnoreCase))
                                                    || (!string.IsNullOrWhiteSpace(playerName) && item.IndexOf(playerName, StringComparison.OrdinalIgnoreCase) >= 0))
                                                {
                                                    fnchome1roster.SelectedIndex = i;
                                                    found = true;
                                                    break;
                                                }
                                            }
                                            if (!found)
                                            {
                                                // non forzare la selezione, ma impostare il testo per consentire l'output file
                                                fnchome1roster.Text = rosterVal;
                                                fnchome1roster.SelectedIndex = -1;
                                            }
                                        }
                                        else
                                        {
                                            // scorer non fornito: cancellare solo il campo roster della squadra di casa
                                            fnchome1roster.SelectedIndex = -1;
                                            fnchome1roster.Text = string.Empty;
                                        }
                                    }
                                }
                                catch { }
                            }
                            catch { }

                        // include assist info in log entry like we do for away team
                        try
                        {
                            if (!string.IsNullOrWhiteSpace(assist) && !string.IsNullOrWhiteSpace(playerName))
                            {
                                var aparts = assist.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                                string assistDisplay = aparts.Length > 0 ? aparts[0] : string.Empty;
                                if (aparts.Length > 1) assistDisplay += " " + aparts[1];
                                playerName = playerName + " (assist: " + assistDisplay + ")";
                            }
                        }
                        catch { }

                        string team = txtSetupTeamLeft?.Text ?? lblTeamLeft?.Text ?? string.Empty;
                        try
                        {
                            string scoreStr = (lblScoreLeft?.Text ?? "0") + "-" + (lblScoreRight?.Text ?? "0");
                            AppendPenaltyLogEntry(team, "Goal", playerNumber, playerName, scoreStr);
                        }
                        catch
                        {
                            AppendPenaltyLogEntry(team, "Goal", playerNumber, playerName);
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private void btnGoalMinusLeft_Click(object? sender, EventArgs e)
        {
            if (!int.TryParse(lblScoreLeft.Text, out int score)) score = 0;
            score = Math.Max(0, score - 1);
            lblScoreLeft.Text = score.ToString();
            WriteObsFiles();
        }

        private void btnGoalPlusRight_Click(object? sender, EventArgs e)
        {
            if (!int.TryParse(lblScoreRight.Text, out int score)) score = 0;
            score = Math.Max(0, score + 1);
            lblScoreRight.Text = score.ToString();
            WriteObsFiles();
        }

        private void btnGoalMinusRight_Click(object? sender, EventArgs e)
        {
            if (!int.TryParse(lblScoreRight.Text, out int score)) score = 0;
            score = Math.Max(0, score - 1);
            lblScoreRight.Text = score.ToString();
            WriteObsFiles();
        }

        // Setup: load/save team names and colors
        private readonly string setupFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "setup.json");

        private void pnlSetupTeamLeftColor_Click(object? sender, EventArgs e)
        {
            using ColorDialog dlg = new ColorDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                pnlSetupTeamLeftColor.BackColor = dlg.Color;
                pnlTeamColorLeft.BackColor = dlg.Color;
                ApplyMatchTeamColors();
                SaveSetup();

                // create a 300x80 JPEG filled with the selected home color and save it to the output folder
                try
                {
                    string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                    try { Directory.CreateDirectory(folder); } catch { }
                    string imagePath = Path.Combine(folder, "imagehomecolor.jpg");
                    using (var bmp = new Bitmap(300, 80))
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.Clear(dlg.Color);
                        try
                        {
                            bmp.Save(imagePath, System.Drawing.Imaging.ImageFormat.Jpeg);
                        }
                        catch
                        {
                            // ignore save errors
                        }
                    }
                }
                catch
                {
                    // ignore image creation errors
                }
            }
        }

        private void txtRosterLeft_TextChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            // save rosters when edited
            SaveSetup();
            try { PopulateHomeRosterComboFromSetup(); } catch { }
            try { PopulateHome2RosterComboFromSetup(); } catch { }
        }

        private void txtRosterRight_TextChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            // save rosters when edited
            SaveSetup();
            try { PopulateVisitRosterComboFromSetup(); } catch { }
            try { PopulateVisit2RosterComboFromSetup(); } catch { }
        }

        private void btnSaveRosterLeft_Click(object? sender, EventArgs e)
        {
            try
            {
                using var dlg = new SaveFileDialog();
                dlg.Title = "Save roster left as...";
                dlg.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
                dlg.FileName = "roster_left.txt";
                dlg.DefaultExt = "txt";
                dlg.AddExtension = true;
                try
                {
                    dlg.InitialDirectory = !string.IsNullOrWhiteSpace(obsWriter.CurrentFolder) ? obsWriter.CurrentFolder : AppDomain.CurrentDomain.BaseDirectory;
                }
                catch { }

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        File.WriteAllText(dlg.FileName, txtRosterLeft?.Text ?? string.Empty);
                    }
                    catch
                    {
                        // ignore write errors
                    }
                }
            }
            catch
            {
                // ignore
            }
        }

        private void btnSaveRosterRight_Click(object? sender, EventArgs e)
        {
            try
            {
                using var dlg = new SaveFileDialog();
                dlg.Title = "Save roster right as...";
                dlg.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
                dlg.FileName = "roster_right.txt";
                dlg.DefaultExt = "txt";
                dlg.AddExtension = true;
                try
                {
                    dlg.InitialDirectory = !string.IsNullOrWhiteSpace(obsWriter.CurrentFolder) ? obsWriter.CurrentFolder : AppDomain.CurrentDomain.BaseDirectory;
                }
                catch { }

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        File.WriteAllText(dlg.FileName, txtRosterRight?.Text ?? string.Empty);
                    }
                    catch
                    {
                        // ignore write errors
                    }
                }
            }
            catch
            {
                // ignore
            }
        }

        // Load a roster from a .txt file into the left roster textbox
        private void btnLoadRosterLeft_Click(object? sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog();
            dlg.Title = "Select roster file to load";
            dlg.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
            dlg.CheckFileExists = true;
            dlg.Multiselect = false;
            try
            {
                dlg.InitialDirectory = !string.IsNullOrWhiteSpace(obsWriter.CurrentFolder) ? obsWriter.CurrentFolder : AppDomain.CurrentDomain.BaseDirectory;
            }
            catch { }

            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                try
                {
                    string content = File.ReadAllText(dlg.FileName);
                    // prevent automatic SaveSetup call during load
                    suppressSaveDuringLoad = true;
                    if (txtRosterLeft != null)
                    {
                        txtRosterLeft.Text = content;
                    }
                    suppressSaveDuringLoad = false;
                    // persist loaded roster
                    try { SaveSetup(); } catch { }
                }
                catch
                {
                    // ignore read errors
                }
            }
        }

        // Parse roster text lines into list of (number,name)
        private static System.Collections.Generic.List<(string Number, string Name)> ParseRosterText(string text)
        {
            var list = new System.Collections.Generic.List<(string Number, string Name)>();
            if (string.IsNullOrWhiteSpace(text)) return list;

            using var reader = new StringReader(text);
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();
                if (string.IsNullOrWhiteSpace(line)) continue;

                // try split number and name
                string number = line;
                string name = string.Empty;

                // if line starts with digits then space then name, split
                int i = 0;
                while (i < line.Length && char.IsDigit(line[i])) i++;
                if (i > 0)
                {
                    number = line.Substring(0, i).Trim();
                    name = line.Substring(i).Trim();
                }

                list.Add((number.PadLeft(2, '0'), name.ToUpperInvariant()));
            }

            return list;
        }

        private void pnlSetupTeamRightColor_Click(object? sender, EventArgs e)
        {
            using ColorDialog dlg = new ColorDialog();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                pnlSetupTeamRightColor.BackColor = dlg.Color;
                pnlTeamColorRight.BackColor = dlg.Color;
                ApplyMatchTeamColors();
                SaveSetup();

                // create a 300x80 JPEG filled with the selected color and save it to the output folder
                try
                {
                    string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                    try { Directory.CreateDirectory(folder); } catch { }
                    string imagePath = Path.Combine(folder, "imagevisitcolor.jpg");
                    using (var bmp = new Bitmap(300, 80))
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.Clear(dlg.Color);
                        try
                        {
                            bmp.Save(imagePath, System.Drawing.Imaging.ImageFormat.Jpeg);
                        }
                        catch
                        {
                            // ignore save errors
                        }
                    }
                }
                catch
                {
                    // ignore image creation errors
                }
            }
        }

        private void txtSetupTeamLeft_TextChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            lblTeamLeft.Text = txtSetupTeamLeft.Text ?? string.Empty;
            SaveSetup();
        }

        private void txtSetupTeamRight_TextChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            lblTeamRight.Text = txtSetupTeamRight.Text ?? string.Empty;
            SaveSetup();
        }

        private static string ColorToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        private static Color HexToColor(string hex)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(hex)) return SystemColors.Control;
                if (hex.StartsWith("#")) hex = hex.Substring(1);
                int r = int.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber);
                int g = int.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber);
                int b = int.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber);
                return Color.FromArgb(r, g, b);
            }
            catch
            {
                return SystemColors.Control;
            }
        }

        private static Color GetSoftTeamColor(Color teamColor)
        {
            const double teamWeight = 0.12;
            return Color.FromArgb(
                (int)Math.Round(255 + (teamColor.R - 255) * teamWeight),
                (int)Math.Round(255 + (teamColor.G - 255) * teamWeight),
                (int)Math.Round(255 + (teamColor.B - 255) * teamWeight));
        }

        private void ApplyMatchTeamColors()
        {
            Color home = GetSoftTeamColor(pnlTeamColorLeft.BackColor);
            Color visitor = GetSoftTeamColor(pnlTeamColorRight.BackColor);

            lblScoreLeft.BackColor = home;
            lblScoreRight.BackColor = visitor;

            lblPenaltyPlayerLeft1.BackColor = home;
            lblPenaltyPlayerLeft2.BackColor = home;
            lblPenaltyTimerLeft1.BackColor = home;
            lblPenaltyTimerLeft2.BackColor = home;
            fnchome1roster.BackColor = home;
            fnchome1descr.BackColor = home;
            fnchome2roster.BackColor = home;
            fnchome2descr.BackColor = home;
            fnchome3descr.BackColor = home;
            fnchome4descr.BackColor = home;
            fnchome5descr.BackColor = home;
            fnchome6descr.BackColor = home;

            lblPenaltyPlayerRight1.BackColor = visitor;
            lblPenaltyPlayerRight2.BackColor = visitor;
            lblPenaltyTimerRight1.BackColor = visitor;
            lblPenaltyTimerRight2.BackColor = visitor;
            fncvisit1roster.BackColor = visitor;
            fncvisit1descr.BackColor = visitor;
            fncvisit2roster.BackColor = visitor;
            fncvisit2descr.BackColor = visitor;
            fncvisit3descr.BackColor = visitor;
            fncvisit4descr.BackColor = visitor;
            fncvisit5descr.BackColor = visitor;
            fncvisit6descr.BackColor = visitor;
        }

        private void CreateColorImage(string path, Color color)
        {
            try
            {
                using Bitmap bmp = new Bitmap(200, 50);
                using Graphics g = Graphics.FromImage(bmp);
                using Brush b = new SolidBrush(color);
                g.FillRectangle(b, 0, 0, bmp.Width, bmp.Height);
                bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
            catch
            {
                // ignore
            }
        }

        private void LoadSetupSettings()
        {
            try
            {
                suppressSaveDuringLoad = true;
                if (!File.Exists(setupFile)) return;
                string json = File.ReadAllText(setupFile);
                var doc = System.Text.Json.JsonDocument.Parse(json);
                string teamLeft = doc.RootElement.GetProperty("TeamLeft").GetString() ?? string.Empty;
                string teamRight = doc.RootElement.GetProperty("TeamRight").GetString() ?? string.Empty;
                string leftColor = doc.RootElement.GetProperty("TeamLeftColor").GetString() ?? string.Empty;
                string rightColor = doc.RootElement.GetProperty("TeamRightColor").GetString() ?? string.Empty;
                string outputFolder = string.Empty;

                int regMinutes = regulationMinutes;
                int regSeconds = regulationSeconds;
                int otMinutes = overtimeMinutes;
                int otSeconds = overtimeSeconds;

                if (doc.RootElement.TryGetProperty("TeamOutputFolder", out var folderProp))
                {
                    outputFolder = folderProp.GetString() ?? string.Empty;
                }

                if (doc.RootElement.TryGetProperty("RegulationMinutes", out var regProp))
                {
                    try { regMinutes = regProp.GetInt32(); } catch { }
                }
                if (doc.RootElement.TryGetProperty("RegulationSeconds", out var regSProp))
                {
                    try { regSeconds = regSProp.GetInt32(); } catch { }
                }
                if (doc.RootElement.TryGetProperty("OvertimeMinutes", out var otmProp))
                {
                    try { otMinutes = otmProp.GetInt32(); } catch { }
                }
                if (doc.RootElement.TryGetProperty("OvertimeSeconds", out var otsProp))
                {
                    try { otSeconds = otsProp.GetInt32(); } catch { }
                }
                int interMinutes = 3, interSeconds = 0;
                if (doc.RootElement.TryGetProperty("IntermissionMinutes", out var imProp))
                {
                    try { interMinutes = imProp.GetInt32(); } catch { }
                }
                if (doc.RootElement.TryGetProperty("IntermissionSeconds", out var isProp))
                {
                    try { interSeconds = isProp.GetInt32(); } catch { }
                }

                // load always-on-top flag
                try
                {
                    if (doc.RootElement.TryGetProperty("AlwaysOnTop", out var atop))
                    {
                        bool v = atop.GetBoolean();
                        if (chkAlwaysOnTop != null) chkAlwaysOnTop.Checked = v;
                        this.TopMost = v;
                    }
                }
                catch { }
                // load saved AutoGoalWritesEnabled flag
                try
                {
                    if (doc.RootElement.TryGetProperty("AutoGoalWritesEnabled", out var agw))
                    {
                        bool v = agw.GetBoolean();
                        EnableAutoGoalWrites = v;
                    }
                }
                catch { }
                // load saved AddAssistPrefixEnabled flag
                try
                {
                    if (doc.RootElement.TryGetProperty("AddAssistPrefixEnabled", out var aap))
                    {
                        bool v = aap.GetBoolean();
                        AddAssistPrefixEnabled = v;
                    }
                }
                catch { }
                // load saved AutoPenaltyWritesEnabled flag
                try
                {
                    if (doc.RootElement.TryGetProperty("AutoPenaltyWritesEnabled", out var apw))
                    {
                        bool v = apw.GetBoolean();
                        EnableAutoPenaltyWrites = v;
                    }
                }
                catch { }
                // minor/major penalty durations (minutes/seconds)
                int minorMinutes = 0, minorSeconds = 0, majorMinutes = 0, majorSeconds = 0;
                if (doc.RootElement.TryGetProperty("MinorMinutes", out var mmProp))
                {
                    try { minorMinutes = mmProp.GetInt32(); } catch { }
                }
                if (doc.RootElement.TryGetProperty("MinorSeconds", out var msProp))
                {
                    try { minorSeconds = msProp.GetInt32(); } catch { }
                }
                if (doc.RootElement.TryGetProperty("MajorMinutes", out var MajMProp))
                {
                    try { majorMinutes = MajMProp.GetInt32(); } catch { }
                }
                if (doc.RootElement.TryGetProperty("MajorSeconds", out var MajSProp))
                {
                    try { majorSeconds = MajSProp.GetInt32(); } catch { }
                }

                suppressSaveDuringLoad = true;
                txtSetupTeamLeft.Text = teamLeft;
                txtSetupTeamRight.Text = teamRight;
                lblTeamLeft.Text = teamLeft;
                lblTeamRight.Text = teamRight;

                // set regulation minutes into control if present
                regulationMinutes = Math.Max(0, regMinutes);
                regulationSeconds = Math.Max(0, Math.Min(59, regSeconds));
                overtimeMinutes = Math.Max(0, otMinutes);
                overtimeSeconds = Math.Max(0, Math.Min(59, otSeconds));
                // apply minor/major penalty numeric controls if present
                try
                {
                    if (numMinorMinutes != null)
                    {
                        decimal v = Math.Max(0, minorMinutes);
                        if (v < numMinorMinutes.Minimum) v = numMinorMinutes.Minimum;
                        if (v > numMinorMinutes.Maximum) v = numMinorMinutes.Maximum;
                        numMinorMinutes.Value = v;
                    }
                }
                catch { }
                try
                {
                    if (numMinorSeconds != null)
                    {
                        decimal v = Math.Max(0, Math.Min(59, minorSeconds));
                        if (v < numMinorSeconds.Minimum) v = numMinorSeconds.Minimum;
                        if (v > numMinorSeconds.Maximum) v = numMinorSeconds.Maximum;
                        numMinorSeconds.Value = v;
                    }
                }
                catch { }
                try
                {
                    if (numMajorMinutes != null)
                    {
                        decimal v = Math.Max(0, majorMinutes);
                        if (v < numMajorMinutes.Minimum) v = numMajorMinutes.Minimum;
                        if (v > numMajorMinutes.Maximum) v = numMajorMinutes.Maximum;
                        numMajorMinutes.Value = v;
                    }
                }
                catch { }
                try
                {
                    if (numMajorSeconds != null)
                    {
                        decimal v = Math.Max(0, Math.Min(59, majorSeconds));
                        if (v < numMajorSeconds.Minimum) v = numMajorSeconds.Minimum;
                        if (v > numMajorSeconds.Maximum) v = numMajorSeconds.Maximum;
                        numMajorSeconds.Value = v;
                    }
                }
                catch { }
                try
                {
                    if (numGameDurationMinutes != null)
                    {
                        decimal v = regulationMinutes;
                        if (v < numGameDurationMinutes.Minimum) v = numGameDurationMinutes.Minimum;
                        if (v > numGameDurationMinutes.Maximum) v = numGameDurationMinutes.Maximum;
                        numGameDurationMinutes.Value = v;
                    }
                }
                catch { }
                try
                {
                    if (numGameDurationSeconds != null)
                    {
                        decimal v = regulationSeconds;
                        if (v < numGameDurationSeconds.Minimum) v = numGameDurationSeconds.Minimum;
                        if (v > numGameDurationSeconds.Maximum) v = numGameDurationSeconds.Maximum;
                        numGameDurationSeconds.Value = v;
                    }
                }
                catch { }

                // set overtime controls
                try
                {
                    if (numOvertimeMinutes != null)
                    {
                        decimal v = overtimeMinutes;
                        if (v < numOvertimeMinutes.Minimum) v = numOvertimeMinutes.Minimum;
                        if (v > numOvertimeMinutes.Maximum) v = numOvertimeMinutes.Maximum;
                        numOvertimeMinutes.Value = v;
                    }
                }
                catch { }
                try
                {
                    if (numOvertimeSeconds != null)
                    {
                        decimal v = overtimeSeconds;
                        if (v < numOvertimeSeconds.Minimum) v = numOvertimeSeconds.Minimum;
                        if (v > numOvertimeSeconds.Maximum) v = numOvertimeSeconds.Maximum;
                        numOvertimeSeconds.Value = v;
                    }
                }
                catch { }

                // set intermission controls
                try
                {
                    if (numIntermissionMinutes != null)
                    {
                        decimal v = interMinutes;
                        if (v < numIntermissionMinutes.Minimum) v = numIntermissionMinutes.Minimum;
                        if (v > numIntermissionMinutes.Maximum) v = numIntermissionMinutes.Maximum;
                        numIntermissionMinutes.Value = v;
                    }
                }
                catch { }
                try
                {
                    if (numIntermissionSeconds != null)
                    {
                        decimal v = Math.Max(0, Math.Min(59, interSeconds));
                        if (v < numIntermissionSeconds.Minimum) v = numIntermissionSeconds.Minimum;
                        if (v > numIntermissionSeconds.Maximum) v = numIntermissionSeconds.Maximum;
                        numIntermissionSeconds.Value = v;
                    }
                }
                catch { }

                Color lc = HexToColor(leftColor);
                Color rc = HexToColor(rightColor);
                pnlTeamColorLeft.BackColor = lc;
                pnlTeamColorRight.BackColor = rc;
                // also set setup mini panels if present
                if (pnlSetupTeamLeftColor != null) pnlSetupTeamLeftColor.BackColor = lc;
                if (pnlSetupTeamRightColor != null) pnlSetupTeamRightColor.BackColor = rc;

                // set output folder textbox and obs writer
                string folderToUse = !string.IsNullOrWhiteSpace(outputFolder) ? outputFolder : AppDomain.CurrentDomain.BaseDirectory;
                if (txtSetupOutputFolder != null) txtSetupOutputFolder.Text = folderToUse;
                try { obsWriter.SetFolder(folderToUse); } catch { }

                // try load roster files from output folder if present; fallback to app folder if not found
                try
                {
                    string[] tryFolders = new string[] { folderToUse ?? string.Empty, obsWriter.CurrentFolder ?? string.Empty, AppDomain.CurrentDomain.BaseDirectory };
                    foreach (var f in tryFolders)
                    {
                        if (string.IsNullOrWhiteSpace(f)) continue;
                        try
                        {
                            string rosterLeftPath = Path.Combine(f, "roster_left.txt");
                            string rosterRightPath = Path.Combine(f, "roster_right.txt");
                            if (txtRosterLeft != null && File.Exists(rosterLeftPath))
                            {
                                txtRosterLeft.Text = File.ReadAllText(rosterLeftPath);
                            }
                            if (txtRosterRight != null && File.Exists(rosterRightPath))
                            {
                                txtRosterRight.Text = File.ReadAllText(rosterRightPath);
                            }
                        }
                        catch { }
                    }
                }
                catch
                {
                    // ignore read errors
                }

                // load hotkeys if present
                try
                {
                    var root = doc.RootElement;
                    if (root.TryGetProperty("HotkeyStartStop", out var hs)) hotkeyStartStop = hs.GetString() ?? string.Empty;
                    if (root.TryGetProperty("HotkeyGoalLeft", out var hl)) hotkeyGoalLeft = hl.GetString() ?? string.Empty;
                    if (root.TryGetProperty("HotkeyGoalRight", out var hr)) hotkeyGoalRight = hr.GetString() ?? string.Empty;
                    // newly added minus hotkeys
                    if (root.TryGetProperty("HotkeyGoalLeftMinus", out var hlm)) hotkeyGoalLeftMinus = hlm.GetString() ?? string.Empty;
                    if (root.TryGetProperty("HotkeyGoalRightMinus", out var hrm)) hotkeyGoalRightMinus = hrm.GetString() ?? string.Empty;
                }
                catch
                {
                }
                try
                {
                    // update labels to show loaded hotkeys (search anywhere in the form)
                    try
                    {
                        var arrStart = this.Controls.Find("lblHotkeyStartValue", true);
                        if (arrStart != null && arrStart.Length > 0 && arrStart[0] is Label lblStart)
                        {
                            lblStart.Text = string.IsNullOrEmpty(hotkeyStartStop) ? "HotKey N/A" : "[" + hotkeyStartStop + "]";
                        }
                        var arrGL = this.Controls.Find("lblLeftGoalPlusHK", true);
                        if (arrGL != null && arrGL.Length > 0 && arrGL[0] is Label lblGL)
                        {
                            lblGL.Text = string.IsNullOrEmpty(hotkeyGoalLeft) ? "HotKey N/A" : "[" + hotkeyGoalLeft + "]";
                        }
                        var arrGR = this.Controls.Find("lblRightGoalPlusHK", true);
                        if (arrGR != null && arrGR.Length > 0 && arrGR[0] is Label lblGR)
                        {
                            lblGR.Text = string.IsNullOrEmpty(hotkeyGoalRight) ? "HotKey N/A" : "[" + hotkeyGoalRight + "]";
                        }
                    }
                    catch { }
                }
                catch { }
                // load logo size preset if present
                try
                {
                    if (doc.RootElement.TryGetProperty("LogoSizePreset", out var lp))
                    {
                        string preset = lp.GetString() ?? "100x100";
                        if (cmbLogoSizePreset != null)
                        {
                            try
                            {
                                int idx = cmbLogoSizePreset.Items.IndexOf(preset);
                                if (idx >= 0) cmbLogoSizePreset.SelectedIndex = idx;
                            }
                            catch { }
                        }
                    }
                }
                catch { }
                // load interface scale (default 100 when missing/invalid)
                try
                {
                    SetInterfaceScaleCombo(ReadInterfaceScaleFromJson(doc.RootElement));
                }
                catch { }
                try
                {
                    if (lblGameClockStartStopHK != null)
                    {
                        lblGameClockStartStopHK.Text = string.IsNullOrEmpty(hotkeyStartStop)
                            ? "HotKey N/A"
                            : ("[" + hotkeyStartStop + "]");
                    }
                }
                catch { }
                try { UpdateGameClockButton(); } catch { }

                // sync Settings tab checkboxes with loaded flags
                try
                {
                    if (chkSettingsAutoFillGoal != null) chkSettingsAutoFillGoal.Checked = EnableAutoGoalWrites;
                    if (chkSettingsAddAssistPrefix != null) chkSettingsAddAssistPrefix.Checked = AddAssistPrefixEnabled;
                    if (chkSettingsAutoPenalty != null) chkSettingsAutoPenalty.Checked = EnableAutoPenaltyWrites;
                }
                catch { }

            }
            finally
            {
                suppressSaveDuringLoad = false;
            }
        }

        private void ApplyLoadedDurationsToControls()
        {
            try
            {
                if (numGameDurationMinutes != null) numGameDurationMinutes.Value = Math.Min(numGameDurationMinutes.Maximum, Math.Max(numGameDurationMinutes.Minimum, regulationMinutes));
            }
            catch { }
            try
            {
                if (numGameDurationSeconds != null) numGameDurationSeconds.Value = Math.Min(numGameDurationSeconds.Maximum, Math.Max(numGameDurationSeconds.Minimum, regulationSeconds));
            }
            catch { }
            try
            {
                if (numOvertimeMinutes != null) numOvertimeMinutes.Value = Math.Min(numOvertimeMinutes.Maximum, Math.Max(numOvertimeMinutes.Minimum, overtimeMinutes));
            }
            catch { }
            try
            {
                if (numOvertimeSeconds != null) numOvertimeSeconds.Value = Math.Min(numOvertimeSeconds.Maximum, Math.Max(numOvertimeSeconds.Minimum, overtimeSeconds));
            }
            catch { }
            try
            {
                if (numMinorMinutes != null) numMinorMinutes.Value = Math.Min(numMinorMinutes.Maximum, Math.Max(numMinorMinutes.Minimum, (int)numMinorMinutes.Value));
            }
            catch { }
            try
            {
                if (numMinorSeconds != null) numMinorSeconds.Value = Math.Min(numMinorSeconds.Maximum, Math.Max(numMinorSeconds.Minimum, (int)numMinorSeconds.Value));
            }
            catch { }
            try
            {
                if (numMajorMinutes != null) numMajorMinutes.Value = Math.Min(numMajorMinutes.Maximum, Math.Max(numMajorMinutes.Minimum, (int)numMajorMinutes.Value));
            }
            catch { }
            try
            {
                if (numMajorSeconds != null) numMajorSeconds.Value = Math.Min(numMajorSeconds.Maximum, Math.Max(numMajorSeconds.Minimum, (int)numMajorSeconds.Value));
            }
            catch { }
        }

        private void SaveSetup()
        {
            if (suppressSaveDuringLoad) return;
            var s = new
            {
                TeamLeft = txtSetupTeamLeft.Text ?? string.Empty,
                TeamRight = txtSetupTeamRight.Text ?? string.Empty,
                TeamLeftColor = ColorToHex(pnlTeamColorLeft.BackColor),
                TeamRightColor = ColorToHex(pnlTeamColorRight.BackColor),
                TeamOutputFolder = txtSetupOutputFolder != null ? txtSetupOutputFolder.Text ?? string.Empty : string.Empty,
                RegulationMinutes = regulationMinutes,
                RegulationSeconds = regulationSeconds,
                OvertimeMinutes = overtimeMinutes,
                OvertimeSeconds = overtimeSeconds
                ,
                IntermissionMinutes = numIntermissionMinutes != null ? (int)numIntermissionMinutes.Value : 0,
                IntermissionSeconds = numIntermissionSeconds != null ? (int)numIntermissionSeconds.Value : 0,
                MinorMinutes = numMinorMinutes != null ? (int)numMinorMinutes.Value : 0,
                MinorSeconds = numMinorSeconds != null ? (int)numMinorSeconds.Value : 0,
                MajorMinutes = numMajorMinutes != null ? (int)numMajorMinutes.Value : 0,
                MajorSeconds = numMajorSeconds != null ? (int)numMajorSeconds.Value : 0,
                HotkeyStartStop = hotkeyStartStop ?? string.Empty,
                HotkeyGoalLeft = hotkeyGoalLeft ?? string.Empty,
                HotkeyGoalRight = hotkeyGoalRight ?? string.Empty,
                HotkeyGoalLeftMinus = hotkeyGoalLeftMinus ?? string.Empty,
                HotkeyGoalRightMinus = hotkeyGoalRightMinus ?? string.Empty,
                AlwaysOnTop = chkAlwaysOnTop != null && chkAlwaysOnTop.Checked
                ,
                AutoGoalWritesEnabled = EnableAutoGoalWrites,
                AddAssistPrefixEnabled = AddAssistPrefixEnabled,
                AutoPenaltyWritesEnabled = EnableAutoPenaltyWrites,
                LogoSizePreset = cmbLogoSizePreset != null ? (cmbLogoSizePreset.SelectedItem?.ToString() ?? "100x100") : "100x100"
                ,
                InterfaceScalePercent = GetSelectedInterfaceScale()
            };

            try
            {
                string json = System.Text.Json.JsonSerializer.Serialize(s);
                File.WriteAllText(setupFile, json);

                CreateColorImage(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "team_left_color.png"), pnlTeamColorLeft.BackColor);
                CreateColorImage(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "team_right_color.png"), pnlTeamColorRight.BackColor);

                // make sure obs writer uses configured folder
                if (txtSetupOutputFolder != null && !string.IsNullOrWhiteSpace(txtSetupOutputFolder.Text))
                {
                    obsWriter.SetFolder(txtSetupOutputFolder.Text);
                }

                // also save rosters as separate files in the output folder
                try
                {
                    string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                    File.WriteAllText(Path.Combine(folder, "roster_left.txt"), txtRosterLeft?.Text ?? string.Empty);
                    File.WriteAllText(Path.Combine(folder, "roster_right.txt"), txtRosterRight?.Text ?? string.Empty);
                }
                catch
                {
                    // ignore
                }

                WriteObsFiles();
            }
            catch
            {
                // ignore
            }
        }

        private void txtSetupOutputFolder_TextChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            if (txtSetupOutputFolder == null) return;

            string folder = txtSetupOutputFolder.Text.Trim();
            if (string.IsNullOrEmpty(folder)) folder = AppDomain.CurrentDomain.BaseDirectory;

            try
            {
                obsWriter.SetFolder(folder);
            }
            catch
            {
                // ignore
            }

            SaveSetup();
        }

        private void btnOpenOutputFolder_Click(object? sender, EventArgs e)
        {
            string folder = obsWriter.CurrentFolder;
            try
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo()
                {
                    FileName = folder,
                    UseShellExecute = true,
                    Verb = "open"
                });
            }
            catch
            {
                // ignore
            }
        }

        private void ChkAlwaysOnTop_CheckedChanged(object? sender, EventArgs e)
        {
            this.TopMost = chkAlwaysOnTop != null && chkAlwaysOnTop.Checked;
            try { SaveSetup(); } catch { }
        }

        private void ChkEnableAutoGoalWrites_CheckedChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            try
            {
                if (sender is CheckBox chk)
                {
                    EnableAutoGoalWrites = chk.Checked;
                    SaveSetup();
                }
            }
            catch { }
        }

        public void PersistSetup()
        {
            try { SaveSetup(); } catch { }
        }

        private void BtnExportSettings_Click(object? sender, EventArgs e)
        {
            if (!File.Exists(setupFile)) return;
            using var sfd = new SaveFileDialog();
            sfd.Filter = "JSON Files (*.json)|*.json|All files (*.*)|*.*";
            sfd.FileName = "setup_export.json";
            if (sfd.ShowDialog(this) == DialogResult.OK)
            {
                File.Copy(setupFile, sfd.FileName, true);
            }
        }

        private void BtnImportSettings_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.Filter = "JSON Files (*.json)|*.json|All files (*.*)|*.*";
            if (ofd.ShowDialog(this) == DialogResult.OK)
            {
                File.Copy(ofd.FileName, setupFile, true);
                LoadSetupSettings();
            }
        }

        // (btnSetupSave_Click and btnSetupCancel_Click removed) settings are applied immediately on change
        // Penalty time adjust helpers
        private void ChangePenaltyTime(Label lblTimer, int deltaSeconds)
        {
            if (!TryGetTimeSeconds(lblTimer, out int total))
            {
                // if invalid, reset to 0
                total = 0;
            }

            total = Math.Max(0, total + deltaSeconds);
            lblTimer.Text = FormatTime(total);
            WritePenaltyTimerFile(lblTimer, PenaltyFileNames(lblTimer).timerFile);
        }

        // Left1 handlers (original naming)
        private void btnPenaltyMinutesPlusLeft1_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerLeft1, 60);
        private void btnPenaltyMinutesMinusLeft1_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerLeft1, -60);
        private void btnPenaltySecondsPlusLeft1_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerLeft1, 1);
        private void btnPenaltySecondsMinusLeft1_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerLeft1, -1);

        // Left2 handlers (short names)
        private void btnPenMinPlusLeft2_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerLeft2, 60);
        private void btnPenMinMinusLeft2_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerLeft2, -60);
        private void btnPenSecPlusLeft2_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerLeft2, 1);
        private void btnPenSecMinusLeft2_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerLeft2, -1);

        // Right1 handlers
        private void btnPenMinPlusRight1_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerRight1, 60);
        private void btnPenMinMinusRight1_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerRight1, -60);
        private void btnPenSecPlusRight1_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerRight1, 1);
        private void btnPenSecMinusRight1_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerRight1, -1);

        // Right2 handlers
        private void btnPenMinPlusRight2_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerRight2, 60);
        private void btnPenMinMinusRight2_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerRight2, -60);
        private void btnPenSecPlusRight2_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerRight2, 1);
        private void btnPenSecMinusRight2_Click(object? sender, EventArgs e) => ChangePenaltyTime(lblPenaltyTimerRight2, -1);

        private void FrmMain_KeyDown(object? sender, KeyEventArgs e)
        {
            if (!this.ContainsFocus)
            {
                return;
            }

            string key = string.Empty;
            if (e.Control) key += "Ctrl+";
            if (e.Alt) key += "Alt+";
            if (e.Shift) key += "Shift+";
            key += e.KeyCode.ToString();

            if (!string.IsNullOrEmpty(hotkeyStartStop) &&
                string.Equals(key, hotkeyStartStop, StringComparison.OrdinalIgnoreCase))
            {
                btnGameClockStartStop.PerformClick();
                e.Handled = true;
                return;
            }

            if (!string.IsNullOrEmpty(hotkeyGoalLeft) &&
                string.Equals(key, hotkeyGoalLeft, StringComparison.OrdinalIgnoreCase))
            {
                btnGoalPlusLeft.PerformClick();
                e.Handled = true;
                return;
            }

            if (!string.IsNullOrEmpty(hotkeyGoalRight) &&
                string.Equals(key, hotkeyGoalRight, StringComparison.OrdinalIgnoreCase))
            {
                btnGoalPlusRight.PerformClick();
                e.Handled = true;
                return;
            }

            if (!string.IsNullOrEmpty(hotkeyGoalLeftMinus) &&
                string.Equals(key, hotkeyGoalLeftMinus, StringComparison.OrdinalIgnoreCase))
            {
                btnGoalMinusLeft.PerformClick();
                e.Handled = true;
                return;
            }

            if (!string.IsNullOrEmpty(hotkeyGoalRightMinus) &&
                string.Equals(key, hotkeyGoalRightMinus, StringComparison.OrdinalIgnoreCase))
            {
                btnGoalMinusRight.PerformClick();
                e.Handled = true;
                return;
            }
        }

        private void lblGameClockHeader_Click_1(object sender, EventArgs e)
        {

        }

        private void btnRegisterHotkey_Click(object sender, EventArgs e)
        {
            using var dlg = new frmRegisterHotkey();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                // store captured key
                hotkeyStartStop = dlg.CapturedKey ?? string.Empty;
                try { SaveSetup(); } catch { }

                // update label anywhere in the form for the start hotkey
                try
                {
                    var arr = this.Controls.Find("lblHotkeyStartValue", true);
                    if (arr != null && arr.Length > 0 && arr[0] is Label lbl)
                    {
                        lbl.Text = string.IsNullOrEmpty(hotkeyStartStop) ? "HotKey N/A" : ("[" + hotkeyStartStop + "]");
                    }
                }
                catch { }
                // refresh start button text
                try { UpdateGameClockButton(); } catch { }
            }
        }

        private void RegisterAdditionalHotkey(string controlLabelName, ref string hotkeyTarget)
        {
            using var dlg = new frmRegisterHotkey();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                // normalize captured key: treat null/whitespace as empty
                hotkeyTarget = string.IsNullOrWhiteSpace(dlg.CapturedKey) ? string.Empty : dlg.CapturedKey.Trim();
                // persist immediately
                try { SaveSetup(); } catch { }
                // update label explicitly (defensive: ensure it shows N/A when empty)
                try
                {
                    var arr = this.Controls.Find(controlLabelName, true);
                    if (arr != null && arr.Length > 0 && arr[0] is Label lbl)
                    {
                        if (string.IsNullOrEmpty(hotkeyTarget))
                        {
                            lbl.Text = "HotKey N/A";
                        }
                        else
                        {
                            lbl.Text = "[" + hotkeyTarget + "]";
                        }
                        try { lbl.Refresh(); } catch { }
                    }
                }
                catch { }
            }
        }

        private void BtnLeftGoalPlusHK_Click(object? sender, EventArgs e)
        {
            using var dlg = new frmRegisterHotkey();
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                // store captured key
                hotkeyGoalLeft = dlg.CapturedKey ?? string.Empty;
                try { SaveSetup(); } catch { }

                // update label anywhere in the form for left goal hotkey
                try
                {
                    var arr2 = this.Controls.Find("lblLeftGoalPlusHK", true);
                    if (arr2 != null && arr2.Length > 0 && arr2[0] is Label lbl)
                    {
                        lbl.Text = string.IsNullOrEmpty(hotkeyGoalLeft) ? "HotKey N/A" : ("[" + hotkeyGoalLeft + "]");
                    }
                }
                catch { }
            }
        }

        private void numIntermissionMinutes_ValueChanged(object sender, EventArgs e)
        {

        }

        private void btnGameClockStartStop_Click_1(object sender, EventArgs e)
        {

        }

        private static readonly int[] AllowedInterfaceScales = { 100, 110, 120, 130, 140, 150 };
        private bool interfaceScaleApplied = false;

        private static int NormalizeInterfaceScale(int value)
        {
            return Array.IndexOf(AllowedInterfaceScales, value) >= 0 ? value : 100;
        }

        private static int ReadInterfaceScaleFromJson(System.Text.Json.JsonElement root)
        {
            try
            {
                if (root.TryGetProperty("InterfaceScalePercent", out var p)
                    && p.ValueKind == System.Text.Json.JsonValueKind.Number
                    && p.TryGetInt32(out int v))
                {
                    return NormalizeInterfaceScale(v);
                }
            }
            catch { }
            return 100;
        }

        private int ReadInterfaceScaleFromSetupFile()
        {
            try
            {
                if (!File.Exists(setupFile)) return 100;
                using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(setupFile));
                return ReadInterfaceScaleFromJson(doc.RootElement);
            }
            catch { }
            return 100;
        }

        private int GetSelectedInterfaceScale()
        {
            try
            {
                var text = cmbInterfaceScale?.SelectedItem?.ToString()?.Trim().TrimEnd('%');
                if (int.TryParse(text, out int v)) return NormalizeInterfaceScale(v);
            }
            catch { }
            return 100;
        }

        private void SetInterfaceScaleCombo(int percent)
        {
            if (cmbInterfaceScale == null) return;
            int idx = cmbInterfaceScale.Items.IndexOf(NormalizeInterfaceScale(percent) + "%");
            cmbInterfaceScale.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private void cmbInterfaceScale_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (suppressSaveDuringLoad) return;
            int percent = GetSelectedInterfaceScale();
            if (percent == currentInterfaceScale) return;
            SaveSetup();
            try { ApplyInterfaceScale(percent); } catch { }
        }

        // Base (100%, post-DPI) layout: captured once, never recaptured.
        private List<(Control Ctl, Rectangle Bounds, Font Font, Padding Margin, Padding Padding)>? interfaceBaseItems;
        private Size interfaceBaseClientSize;
        private int currentInterfaceScale = 100;

        // Called once at startup (frmMain_Load): captures the base layout and applies the saved scale.
        private void ApplyStartupInterfaceScale()
        {
            if (interfaceScaleApplied) return;
            interfaceScaleApplied = true;
            CaptureInterfaceBaseLayout();
            int percent = ReadInterfaceScaleFromSetupFile();
            if (percent == 100) return;
            ApplyInterfaceScale(percent);
        }

        private void CaptureInterfaceBaseLayout()
        {
            if (interfaceBaseItems != null) return;
            var list = new List<(Control Ctl, Rectangle Bounds, Font Font, Padding Margin, Padding Padding)>();
            void Collect(Control parent)
            {
                foreach (Control c in parent.Controls)
                {
                    list.Add((c, c.Bounds, c.Font, c.Margin, c.Padding));
                    Collect(c);
                }
            }
            Collect(this);
            interfaceBaseClientSize = ClientSize;
            interfaceBaseItems = list;
        }

        // Always computed from the immutable base layout, never from the current (scaled) one.
        private void ApplyInterfaceScale(int percent)
        {
            CaptureInterfaceBaseLayout();
            var items = interfaceBaseItems!;
            percent = NormalizeInterfaceScale(percent);
            float f = percent / 100f;

            static int S(int v, float k) => (int)Math.Round(v * k);
            static Padding SP(Padding p, float k) => new Padding(S(p.Left, k), S(p.Top, k), S(p.Right, k), S(p.Bottom, k));

            SuspendLayout();
            try
            {
                var wa = Screen.FromControl(this).WorkingArea;
                var nonClient = new Size(Width - ClientSize.Width, Height - ClientSize.Height);
                int newW = Math.Min(S(interfaceBaseClientSize.Width, f) + nonClient.Width, wa.Width);
                int newH = Math.Min(S(interfaceBaseClientSize.Height, f) + nonClient.Height, wa.Height);
                Size = new Size(newW, newH);
                Left = Math.Max(wa.Left, Math.Min(Left, wa.Right - Width));
                Top = Math.Max(wa.Top, Math.Min(Top, wa.Bottom - Height));

                foreach (var it in items)
                {
                    var c = it.Ctl;
                    try
                    {
                        c.Font = new Font(it.Font.FontFamily, it.Font.SizeInPoints * f, it.Font.Style, GraphicsUnit.Point, it.Font.GdiCharSet);
                    }
                    catch { }
                    c.Margin = SP(it.Margin, f);
                    if (c is not TabPage) c.Padding = SP(it.Padding, f);
                }

                foreach (var it in items)
                {
                    var c = it.Ctl;
                    if (c is TabPage || c.Dock != DockStyle.None) continue;
                    var b = it.Bounds;
                    bool autoSz = c.AutoSize && !(c is NumericUpDown || c is ComboBox || c is TextBox);
                    if (c.Parent is FlowLayoutPanel)
                    {
                        if (!autoSz) c.Size = new Size(S(b.Width, f), S(b.Height, f));
                    }
                    else if (autoSz)
                    {
                        c.Location = new Point(S(b.X, f), S(b.Y, f));
                    }
                    else
                    {
                        c.Bounds = new Rectangle(S(b.X, f), S(b.Y, f), S(b.Width, f), S(b.Height, f));
                    }
                }
            }
            finally
            {
                ResumeLayout(true);
                PerformLayout();
                currentInterfaceScale = percent;
            }
        }

        private void frmMain_Load(object sender, EventArgs e)
        {
            try { ApplyStartupInterfaceScale(); } catch { }
            try
            {
                string folder = obsWriter.CurrentFolder ?? AppDomain.CurrentDomain.BaseDirectory;
                try { System.IO.Directory.CreateDirectory(folder); } catch { }

                // load per-team files into UI textboxes if present
                try
                {
                    // cache UI controls to avoid repeated lookups
                    if (uiLeftCache == null) uiLeftCache = FindTextBoxByName("txtLogLeft");
                    if (uiRightCache == null) uiRightCache = FindTextBoxByName("txtLogRight");
                    var uiLeft = uiLeftCache;
                    var uiRight = uiRightCache;
                    string leftPath = Path.Combine(folder, "txtLogLeft.txt");
                    string rightPath = Path.Combine(folder, "txtLogRight.txt");
                    if (uiLeft != null && File.Exists(leftPath))
                    {
                        try
                        {
                            string txt = File.ReadAllText(leftPath) ?? string.Empty;
                            // replace any blank-only lines with a visible placeholder so they remain after reload
                            var lines = txt.Replace("\r\n", "\n").Split('\n');
                            bool changed = false;
                            for (int i = 0; i < lines.Length; i++)
                            {
                                if (string.IsNullOrWhiteSpace(lines[i]))
                                {
                                    lines[i] = string.Empty;
                                    changed = true;
                                }
                            }
                            string normalized = string.Join(Environment.NewLine, lines);
                            uiLeft.Text = normalized;
                            // persist normalization back to file so next launch preserves blank lines
                            if (changed)
                            {
                                try { File.WriteAllText(leftPath, normalized); } catch { }
                            }
                            uiLeft.SelectionStart = uiLeft.Text.Length;
                            uiLeft.ScrollToCaret();
                        }
                        catch { }
                    }
                    if (uiRight != null && File.Exists(rightPath))
                    {
                        try
                        {
                            string txt = File.ReadAllText(rightPath) ?? string.Empty;
                            var lines = txt.Replace("\r\n", "\n").Split('\n');
                            bool changed = false;
                            for (int i = 0; i < lines.Length; i++)
                            {
                                if (string.IsNullOrWhiteSpace(lines[i]))
                                {
                                    lines[i] = string.Empty;
                                    changed = true;
                                }
                            }
                            string normalized = string.Join(Environment.NewLine, lines);
                            uiRight.Text = normalized;
                            if (changed)
                            {
                                try { File.WriteAllText(rightPath, normalized); } catch { }
                            }
                            uiRight.SelectionStart = uiRight.Text.Length;
                            uiRight.ScrollToCaret();
                        }
                        catch { }
                    }
                }
                catch { }
            }
            catch { }
        }

        private void button1_Click(object sender, EventArgs e)
        {

        }

        private void tabHotkeys_Click(object sender, EventArgs e)
        {

        }

        private void chkSettingsAutoFillGoal_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (chkSettingsAutoFillGoal != null)
                {
                    EnableAutoGoalWrites = chkSettingsAutoFillGoal.Checked;
                    PersistSetup();
                }
            }
            catch { }
        }

        private void chkSettingsAddAssistPrefix_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (chkSettingsAddAssistPrefix != null)
                {
                    AddAssistPrefixEnabled = chkSettingsAddAssistPrefix.Checked;
                    PersistSetup();
                }
            }
            catch { }
        }

        private void chkSettingsAutoPenalty_CheckedChanged(object sender, EventArgs e)
        {
            try
            {
                if (chkSettingsAutoPenalty != null)
                {
                    EnableAutoPenaltyWrites = chkSettingsAutoPenalty.Checked;
                    PersistSetup();
                }
            }
            catch { }
        }

        // Preset handlers removed
    }
}

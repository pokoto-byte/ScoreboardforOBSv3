using System.Reflection;
using System.Text;
using ScoreboardForOBSv3;
using System.Windows.Forms;

internal static class Program
{
    const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
    static object Field(frmMain f, string name) => typeof(frmMain).GetField(name, Instance)!.GetValue(f)!;
    static T Control<T>(frmMain f, string name) where T : Control => (T)Field(f, name);
    static void Call(frmMain f, string name, params object?[] args) => typeof(frmMain).GetMethods(Instance).Single(m => m.Name == name && m.GetParameters().Length == args.Length).Invoke(f, args);
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static IEnumerable<Control> Descendants(Control root) => root.Controls.Cast<Control>().SelectMany(c => new[] { c }.Concat(Descendants(c)));
    static string Value(Control c) => c switch
    {
        CheckBox check => check.Text + ":" + check.Checked,
        NumericUpDown number => number.Value.ToString(),
        ComboBox combo => combo.Text + ":" + combo.SelectedIndex,
        _ => c.Text + ":" + c.BackColor.ToArgb()
    };
    static string[] Names = {
        "txtLog.txt", "txtLogLeft.txt", "txtLogRight.txt", "goalnumberhome.txt", "goalnamehome.txt", "goalassisthome.txt", "goalnumbervisitors.txt", "goalnamevisitors.txt", "goalassistvisitors.txt", "lastgoalhome.txt", "lastgoalvisit.txt",
        "playerpenhome.txt", "chronometerpenhome.txt", "penaltytypehome.txt", "playerpenhome2.txt", "chronometerpenhome2.txt", "penaltytypehome2.txt", "playerpenvisitors.txt", "chronometerpenvisitors.txt", "penaltytypevisitors.txt", "playerpenvisitors2.txt", "chronometerpenvisitors2.txt", "penaltytypevisitors2.txt", "lastpenaltyhomenumber.txt", "lastpenaltyhomename.txt", "lastpenaltyhometype.txt", "lastpenaltyvisitnumber.txt", "lastpenaltyvisitname.txt", "lastpenaltyvisittype.txt"
    };
    [STAThread]
    static void Main()
    {
        string baseDir = AppContext.BaseDirectory;
        string output = Path.Combine(baseDir, "isolated-obs");
        Directory.CreateDirectory(output);
        using var form = new frmMain();
        Control<TextBox>(form, "txtSetupOutputFolder").Text = output;
        Control<TextBox>(form, "txtSetupTeamLeft").Text = "HOME";
        Control<TextBox>(form, "txtSetupTeamRight").Text = "VISIT";
        Control<TextBox>(form, "fnchome1descr").Text = "protected function";
        Control<TextBox>(form, "txtLog").Text = "event";
        Control<TextBox>(form, "txtLogLeft").Text = "home event";
        Control<TextBox>(form, "txtLogRight").Text = "visitor event";
        Control<Label>(form, "lblScoreLeft").Text = "4";
        Control<Label>(form, "lblScoreRight").Text = "3";
        foreach (string side in new[] { "Left1", "Left2", "Right1", "Right2" })
        {
            var player = Control<Label>(form, "lblPenaltyPlayer" + side);
            player.Text = "42";
            Control<Label>(form, "lblPenaltyTimer" + side).Text = "01:21";
            var names = (Dictionary<Label, string>)typeof(frmMain).GetField("penaltyPlayerNames", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            var types = (Dictionary<Label, string>)typeof(frmMain).GetField("penaltyTypes", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            names[player] = "Player";
            types[player] = "Minor Penalty";
        }
        foreach (string name in Names) File.WriteAllText(Path.Combine(output, name), "old match");
        File.WriteAllText(Path.Combine(output, "score_left.txt"), "4");
        File.WriteAllText(Path.Combine(output, "score_right.txt"), "3");
        File.WriteAllText(Path.Combine(output, "clock.txt"), "07:03");
        File.WriteAllText(Path.Combine(baseDir, "lastgoalhome.txt"), "old base goal");
        File.WriteAllText(Path.Combine(baseDir, "lastgoalvisit.txt"), "old base goal");
        var excluded = new HashSet<string>(Names.Concat(new[] { "score_left.txt", "score_right.txt", "clock.txt" }), StringComparer.OrdinalIgnoreCase);
        var protectedPaths = Directory.GetFiles(output).Where(path => !excluded.Contains(Path.GetFileName(path)))
            .Concat(Directory.GetFiles(baseDir, "*.json"));
        var protectedBytes = protectedPaths.Select(path => (path, bytes: File.ReadAllBytes(path))).ToArray();
        var protectedControls = new[] { Control<TabPage>(form, "tabSetup"), Control<TabPage>(form, "tabHotkeys"), Control<Panel>(form, "pnlFunctions") }
            .SelectMany(Descendants).Select(control => (control, value: Value(control))).ToArray();
        Call(form, "StartGameClock");
        using (var locked = new FileStream(Path.Combine(output, "goalassistvisitors.txt"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            try { Call(form, "ResetMatch"); throw new Exception("Locked file did not fail"); }
            catch (TargetInvocationException e) when (e.InnerException is IOException) { }
        }
        Check(File.ReadAllText(Path.Combine(output, "score_left.txt")) == "4", "failure changed score file");
        Check(Control<Label>(form, "lblScoreLeft").Text == "4", "failure changed UI");
        Call(form, "ResetMatch");
        Check(Control<Label>(form, "lblScoreLeft").Text == "0" && Control<Label>(form, "lblScoreRight").Text == "0", "score UI");
        foreach (string n in new[] { "txtLog", "txtLogLeft", "txtLogRight" }) Check(Control<TextBox>(form, n).Text == "", n);
        foreach (string side in new[] { "Left1", "Left2", "Right1", "Right2" })
        {
            Check(Control<Label>(form, "lblPenaltyPlayer" + side).Text == "00", "player " + side);
            Check(Control<Label>(form, "lblPenaltyTimer" + side).Text == "00:00", "timer " + side);
        }
        Check(!(bool)Field(form, "gameClockRunning") && !((System.Windows.Forms.Timer)Field(form, "gameTimer")).Enabled, "clock still running");
        Check(Control<Label>(form, "lblGameClock").Text == "15:00", "initial clock");
        foreach (string name in Names) Check(File.ReadAllText(Path.Combine(output, name)) == "", name);
        Check(File.ReadAllText(Path.Combine(output, "score_left.txt")) == "0" && File.ReadAllText(Path.Combine(output, "score_right.txt")) == "0", "score files");
        Check(File.ReadAllText(Path.Combine(output, "clock.txt")) == "15:00", "clock file");
        Check(File.ReadAllText(Path.Combine(baseDir, "lastgoalhome.txt")) == "" && File.ReadAllText(Path.Combine(baseDir, "lastgoalvisit.txt")) == "", "base goals");
        foreach (var item in protectedBytes) Check(File.ReadAllBytes(item.path).SequenceEqual(item.bytes), "protected file " + item.path);
        foreach (var item in protectedControls) Check(Value(item.control) == item.value, "protected control " + item.control.Name);
        Check(Control<TextBox>(form, "fnchome1descr").Text == "protected function", "function changed");
        Call(form, "gameTimer_Tick", null, EventArgs.Empty);
        Check(Control<Label>(form, "lblGameClock").Text == "15:00" && File.ReadAllText(Path.Combine(output, "clock.txt")) == "15:00", "stale tick");
        using (var reopened = new frmMain())
        {
            Check(Control<Label>(reopened, "lblScoreLeft").Text == "0", "reopened score");
            Check(Control<Label>(reopened, "lblPenaltyTimerLeft1").Text == "00:00", "reopened penalty");
            Check(Control<TextBox>(reopened, "txtLog").Text == "", "reopened log");
            Check(Control<TextBox>(reopened, "fnchome1descr").Text == "protected function", "reopened function");
        }
        foreach (var item in protectedBytes) Check(File.ReadAllBytes(item.path).SequenceEqual(item.bytes), "protected file after reopen " + item.path);
        Call(form, "BtnIntermissionStartStop_Click", null, EventArgs.Empty);
        Check((bool)Field(form, "intermissionRunning"), "intermission did not start");
        int remaining = (int)Field(form, "intermissionSecondsRemaining");
        Call(form, "ResetMatch");
        Check(!(bool)Field(form, "intermissionRunning") && !((System.Windows.Forms.Timer)Field(form, "intermissionTimer")).Enabled, "intermission still running");
        Check((int)Field(form, "intermissionSecondsRemaining") == remaining, "intermission time changed");
        Call(form, "IntermissionTimer_Tick", null, EventArgs.Empty);
        Check(File.ReadAllText(Path.Combine(output, "clock.txt")) == "15:00", "stale intermission tick");
        Call(form, "btnGoalPlusLeft_Click", null, EventArgs.Empty);
        Call(form, "WriteGoalFiles", "42 Player", "17 Assist", true);
        var playerLabel = Control<Label>(form, "lblPenaltyPlayerLeft1");
        var timerLabel = Control<Label>(form, "lblPenaltyTimerLeft1");
        playerLabel.Text = "42";
        timerLabel.Text = "01:21";
        Call(form, "WritePenaltySlotFiles", playerLabel, timerLabel);
        Call(form, "StartGameClock");
        Call(form, "gameTimer_Tick", null, EventArgs.Empty);
        Check(File.ReadAllText(Path.Combine(output, "score_left.txt")) == "1", "new score");
        Check(File.ReadAllText(Path.Combine(output, "goalassisthome.txt")).TrimStart('\ufeff') == "17 Assist", "new assist");
        Check(File.ReadAllText(Path.Combine(output, "chronometerpenhome.txt")).TrimStart('\ufeff') == "01:20", "new penalty timer");
        Check(File.ReadAllText(Path.Combine(output, "clock.txt")) == "14:59", "new clock tick");
        form.AppendPenaltyLogEntry("HOME", "Goal", "42", "Player (assist: 17 Assist)", "1-0");
        form.AppendPenaltyLogEntry("HOME", "Minor Penalty", "42", "Player");
        Check(Control<TextBox>(form, "txtLog").Lines.Length == 2, "new log entries duplicated or missing");
        Check(File.ReadAllText(Path.Combine(output, "txtLog.txt")).Contains("Minor Penalty"), "new log file");
        typeof(frmMain).GetField("regulationMinutes", Instance)!.SetValue(form, 12);
        typeof(frmMain).GetField("regulationSeconds", Instance)!.SetValue(form, 34);
        Call(form, "ResetMatch");
        Check(Control<Label>(form, "lblGameClock").Text == "12:34", "configured clock UI");
        Check(File.ReadAllText(Path.Combine(output, "clock.txt")) == "12:34", "configured clock file");
        Console.WriteLine("PASS: reset, locked-file failure, protected files, stale ticks, restart, subsequent events and configured clock");
    }
}

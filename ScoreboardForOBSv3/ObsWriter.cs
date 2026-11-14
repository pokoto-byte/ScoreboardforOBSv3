using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace ScoreboardForOBSv3
{
    // Simple helper to write OBS TXT files (overwrite mode)
    internal class ObsWriter
    {
        private static readonly string[] AllTextFileNames =
        {
            "team_left.txt",
            "team_right.txt",
            "score_left.txt",
            "score_right.txt",
            "period.txt",
            "clock.txt",
            "chronometerpenhome.txt",
            "chronometerpenhome2.txt",
            "chronometerpenvisitors.txt",
            "chronometerpenvisitors2.txt",
            "playerpenhome.txt",
            "playerpenhome2.txt",
            "playerpenvisitors.txt",
            "playerpenvisitors2.txt",
            "fnchome1roster.txt",
            "fnchome1descr.txt",
            "fnchome2roster.txt",
            "fnchome2descr.txt",
            "fnchome3descr.txt",
            "fnchome4descr.txt",
            "fnchome5descr.txt",
            "fnchome6descr.txt",
            "fncvisit1roster.txt",
            "fncvisit1descr.txt",
            "fncvisit2roster.txt",
            "fncvisit2descr.txt",
            "fncvisit3descr.txt",
            "fncvisit4descr.txt",
            "fncvisit5descr.txt",
            "fncvisit6descr.txt",
            "lastgoalhome.txt",
            "lastgoalvisit.txt",
            "roster_left.txt",
            "roster_right.txt",
            "txtLog.txt",
            "txtLogLeft.txt",
            "txtLogRight.txt",
            "goalnumberhome.txt",
            "goalnamehome.txt",
            "goalassisthome.txt",
            "goalnumbervisitors.txt",
            "goalnamevisitors.txt",
            "goalassistvisitors.txt",
            "penaltytypehome.txt",
            "penaltytypehome2.txt",
            "penaltytypevisitors.txt",
            "penaltytypevisitors2.txt",
            "lastpenaltyhomenumber.txt",
            "lastpenaltyhomename.txt",
            "lastpenaltyhometype.txt",
            "lastpenaltyvisitnumber.txt",
            "lastpenaltyvisitname.txt",
            "lastpenaltyvisittype.txt",
            "README.txt",
            "log.txt"
        };

        private string folder;

        public string CurrentFolder => folder;

        public string TeamLeftFile => Path.Combine(folder, "team_left.txt");
        public string TeamRightFile => Path.Combine(folder, "team_right.txt");
        public string ScoreLeftFile => Path.Combine(folder, "score_left.txt");
        public string ScoreRightFile => Path.Combine(folder, "score_right.txt");
        public string PeriodFile => Path.Combine(folder, "period.txt");
        public string ClockFile => Path.Combine(folder, "clock.txt");

        public ObsWriter()
        {
            // use application folder next to exe as default
            folder = AppDomain.CurrentDomain.BaseDirectory;
            EnsureAllTextFilesExist();
        }

        public void SetFolder(string folderPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(folderPath))
                {
                    folder = AppDomain.CurrentDomain.BaseDirectory;
                }
                else
                {
                    folder = folderPath;
                }

                EnsureAllTextFilesExist();
            }
            catch (Exception ex)
            {
                folder = AppDomain.CurrentDomain.BaseDirectory;
                Debug.WriteLine($"[ERROR] SetFolder: {ex.Message}");
            }
        }

        public void EnsureAllTextFilesExist()
        {
            try
            {
                Directory.CreateDirectory(folder);

                foreach (string fileName in AllTextFileNames)
                {
                    string path = Path.Combine(folder, fileName);
                    if (!File.Exists(path))
                    {
                        using FileStream stream = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] EnsureAllTextFilesExist: {ex.Message}");
            }
        }

        public void WriteState(string teamLeft, string teamRight, string scoreLeft, string scoreRight, string period, string clock)
        {
            try
            {
                File.WriteAllText(TeamLeftFile, teamLeft ?? string.Empty);
                File.WriteAllText(TeamRightFile, teamRight ?? string.Empty);
                File.WriteAllText(ScoreLeftFile, scoreLeft ?? string.Empty);
                File.WriteAllText(ScoreRightFile, scoreRight ?? string.Empty);
                File.WriteAllText(PeriodFile, period ?? string.Empty);
                File.WriteAllText(ClockFile, clock ?? string.Empty);
            }
            catch (Exception)
            {
                // best-effort: do not throw to UI timer; swallowing exceptions keeps UI responsive.
            }
        }

        // Write a single penalty TXT file (empty value clears the file for OBS)
        public void WritePenaltyFile(string fileName, string value)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return;
            }

            try
            {
                File.WriteAllText(Path.Combine(folder, fileName), value ?? string.Empty, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] WritePenaltyFile({fileName}): {ex.Message}");
            }
        }

        // Read a single penalty TXT file; returns empty string when missing or unreadable
        public string ReadPenaltyFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return string.Empty;
            }

            try
            {
                string path = Path.Combine(folder, fileName);
                return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8).Trim() : string.Empty;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ERROR] ReadPenaltyFile({fileName}): {ex.Message}");
                return string.Empty;
            }
        }

        // Write only the clock file (used for one-off updates where other files should not be touched)
        public void WriteClock(string clock)
        {
            try
            {
                File.WriteAllText(ClockFile, clock ?? string.Empty);
            }
            catch
            {
                // ignore
            }
        }
    }
}

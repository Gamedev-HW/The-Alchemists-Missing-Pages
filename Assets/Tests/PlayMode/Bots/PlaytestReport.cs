using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace PotionLab.PlayTests
{
    /// <summary>
    /// The answer to one playtest question, as a Markdown table. Save() prints it in the test's output and writes it
    /// to PlaytestResults/ next to the Assets folder (outside Assets, so Unity doesn't import it).
    /// </summary>
    public class PlaytestReport
    {
        readonly StringBuilder text = new StringBuilder();

        public PlaytestReport(string title, string question)
        {
            text.AppendLine("# " + title).AppendLine();
            text.AppendLine("**Question:** " + question).AppendLine();
        }

        public void Line(string line = "")
        {
            text.AppendLine(line);
        }

        public void Table(params string[] columns)
        {
            text.AppendLine();
            text.AppendLine("| " + string.Join(" | ", columns) + " |");
            text.AppendLine("|" + string.Concat(Enumerable.Repeat(" --- |", columns.Length)));
        }

        public void Row(params object[] cells)
        {
            text.AppendLine("| " + string.Join(" | ", cells.Select(Format)) + " |");
        }

        /// <summary>Prints the report in the test's output, writes it to PlaytestResults/fileName and returns the path.</summary>
        public string Save(string fileName)
        {
            text.AppendLine().AppendLine($"_Game time per frame: {Format(GameClock.FrameSeconds)} s. Times are game seconds._");
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "PlaytestResults"));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, fileName);
            File.WriteAllText(path, text.ToString());
            Debug.Log(text + "\n(saved to " + path + ")");
            return path;
        }

        public static string Format(object cell)
        {
            switch (cell)
            {
                case float f: return f.ToString("0.##", CultureInfo.InvariantCulture);
                case double d: return d.ToString("0.##", CultureInfo.InvariantCulture);
                case null: return "";
                default: return cell.ToString();
            }
        }

        public static string Percent(int part, int whole)
        {
            return whole == 0 ? "-" : (100f * part / whole).ToString("0", CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>"average (min-max)" of a list of numbers.</summary>
        public static string Spread(IReadOnlyCollection<float> values)
        {
            if (values.Count == 0) return "-";
            return $"{Format(values.Average())} ({Format(values.Min())}-{Format(values.Max())})";
        }

        public static string Spread(IReadOnlyCollection<int> values)
        {
            return Spread(values.Select(v => (float)v).ToList());
        }
    }
}

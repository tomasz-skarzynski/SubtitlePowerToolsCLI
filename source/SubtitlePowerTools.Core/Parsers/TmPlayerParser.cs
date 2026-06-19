using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using SubtitlePowerTools.Core.Models;

namespace SubtitlePowerTools.Core.Parsers
{
    public class TmPlayerParser : ISubtitleParser
    {
        public SubtitleFile Parse(string content, double fps = 23.976)
        {
            var file = new SubtitleFile { Format = SubtitleFormat.TmPlayer };
            var lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            
            var regex = new Regex(@"^(\d{1,2}):(\d{2}):(\d{2}):(.*)$");
            int idx = 1;

            for (int i = 0; i < lines.Length; i++)
            {
                var match = regex.Match(lines[i].Trim());
                if (!match.Success) continue;

                int h = int.Parse(match.Groups[1].Value);
                int m = int.Parse(match.Groups[2].Value);
                int s = int.Parse(match.Groups[3].Value);
                string text = match.Groups[4].Value.Replace("|", Environment.NewLine);

                var start = new TimeSpan(h, m, s);
                
                double calculatedSeconds = Math.Max(3.0, text.Length * 0.08);
                var end = start.Add(TimeSpan.FromSeconds(calculatedSeconds));

                file.Items.Add(new SubtitleItem
                {
                    Index = idx++,
                    Start = start,
                    End = end,
                    Text = text
                });
            }

            for (int i = 0; i < file.Items.Count - 1; i++)
            {
                var current = file.Items[i];
                var next = file.Items[i + 1];

                if (current.End >= next.Start)
                {
                    var adjustedEnd = next.Start.Subtract(TimeSpan.FromMilliseconds(50));
                    if (adjustedEnd > current.Start)
                    {
                        current.End = adjustedEnd;
                    }
                    else
                    {
                        current.End = next.Start;
                    }
                }
            }

            return file;
        }

        public string Format(SubtitleFile file, double fps = 23.976)
        {
            var sb = new StringBuilder();
            foreach (var item in file.Items)
            {
                string text = item.Text.Replace(Environment.NewLine, "|").Replace("\n", "|");
                sb.AppendLine($"{FormatTime(item.Start)}:{text}");
            }
            return sb.ToString();
        }

        private string FormatTime(TimeSpan t)
        {
            return $"{(int)t.TotalHours:D2}:{t.Minutes:D2}:{t.Seconds:D2}";
        }
    }
}

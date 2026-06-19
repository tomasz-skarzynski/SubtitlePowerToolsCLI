using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using SubtitlePowerTools.Core.Models;

namespace SubtitlePowerTools.Core.Parsers
{
    public class Mpl2Parser : ISubtitleParser
    {
        public SubtitleFile Parse(string content, double fps = 23.976)
        {
            var file = new SubtitleFile { Format = SubtitleFormat.Mpl2 };
            var lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            
            var regex = new Regex(@"^\[(\d+)\]\[(\d+)\](.*)$");
            int idx = 1;

            foreach (var line in lines)
            {
                var match = regex.Match(line.Trim());
                if (!match.Success) continue;

                int startDecisec = int.Parse(match.Groups[1].Value);
                int endDecisec = int.Parse(match.Groups[2].Value);
                string text = match.Groups[3].Value.Replace("|", Environment.NewLine);

                var start = TimeSpan.FromSeconds(startDecisec / 10.0);
                var end = TimeSpan.FromSeconds(endDecisec / 10.0);

                file.Items.Add(new SubtitleItem
                {
                    Index = idx++,
                    Start = start,
                    End = end,
                    Text = text
                });
            }

            return file;
        }

        public string Format(SubtitleFile file, double fps = 23.976)
        {
            var sb = new StringBuilder();
            foreach (var item in file.Items)
            {
                int startDecisec = (int)Math.Round(item.Start.TotalSeconds * 10.0);
                int endDecisec = (int)Math.Round(item.End.TotalSeconds * 10.0);
                string text = item.Text.Replace(Environment.NewLine, "|").Replace("\n", "|");
                sb.AppendLine($"[{startDecisec}][{endDecisec}]{text}");
            }
            return sb.ToString();
        }
    }
}

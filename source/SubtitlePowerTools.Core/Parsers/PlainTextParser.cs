using System;
using System.Collections.Generic;
using System.Text;
using SubtitlePowerTools.Core.Models;

namespace SubtitlePowerTools.Core.Parsers
{
    public class PlainTextParser : ISubtitleParser
    {
        public SubtitleFile Parse(string content, double fps = 23.976)
        {
            var file = new SubtitleFile { Format = SubtitleFormat.PlainText };
            var lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            int idx = 1;

            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed)) continue;

                file.Items.Add(new SubtitleItem
                {
                    Index = idx++,
                    Start = TimeSpan.Zero,
                    End = TimeSpan.Zero,
                    Text = trimmed
                });
            }

            return file;
        }

        public string Format(SubtitleFile file, double fps = 23.976)
        {
            var sb = new StringBuilder();
            foreach (var item in file.Items)
            {
                sb.AppendLine(item.Text);
            }
            return sb.ToString();
        }
    }
}

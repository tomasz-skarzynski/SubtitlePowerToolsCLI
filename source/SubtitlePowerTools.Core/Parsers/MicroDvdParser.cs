using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SubtitlePowerTools.Core.Models;

namespace SubtitlePowerTools.Core.Parsers
{
    public class MicroDvdParser : ISubtitleParser
    {
        public SubtitleFile Parse(string content, double defaultFps = 23.976)
        {
            var file = new SubtitleFile { Format = SubtitleFormat.MicroDvd };
            var lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            double fps = defaultFps;

            var regex = new Regex(@"^\{(\d+)\}\{(\d+)\}(.*)$");
            int idx = 1;

            foreach (var line in lines)
            {
                var match = regex.Match(line.Trim());
                if (!match.Success) continue;

                int startFrame = int.Parse(match.Groups[1].Value);
                int endFrame = int.Parse(match.Groups[2].Value);
                string text = match.Groups[3].Value.Replace("|", Environment.NewLine);

                if (startFrame == 1 && endFrame == 1 && double.TryParse(text.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double parsedFps))
                {
                    fps = parsedFps;
                    continue;
                }

                var start = TimeSpan.FromSeconds(startFrame / fps);
                var end = TimeSpan.FromSeconds(endFrame / fps);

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
            
            sb.AppendLine($"{{1}}{{1}}{fps.ToString("F3", CultureInfo.InvariantCulture)}");

            foreach (var item in file.Items)
            {
                int startFrame = (int)Math.Round(item.Start.TotalSeconds * fps);
                int endFrame = (int)Math.Round(item.End.TotalSeconds * fps);
                string text = item.Text.Replace(Environment.NewLine, "|").Replace("\n", "|");
                sb.AppendLine($"{{{startFrame}}}{{{endFrame}}}{text}");
            }

            return sb.ToString();
        }
    }
}

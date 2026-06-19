using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using SubtitlePowerTools.Core.Models;

namespace SubtitlePowerTools.Core.Parsers
{
    public class SrtParser : ISubtitleParser
    {
        public SubtitleFile Parse(string content, double fps = 23.976)
        {
            var file = new SubtitleFile { Format = SubtitleFormat.Srt };
            var lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            
            int state = 0; 
            int currentIndex = 0;
            TimeSpan start = TimeSpan.Zero;
            TimeSpan end = TimeSpan.Zero;
            var textLines = new List<string>();

            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (string.IsNullOrEmpty(line))
                {
                    if (state == 2 && textLines.Count > 0)
                    {
                        file.Items.Add(new SubtitleItem
                        {
                            Index = currentIndex,
                            Start = start,
                            End = end,
                            Text = string.Join(Environment.NewLine, textLines)
                        });
                        textLines.Clear();
                        state = 0;
                    }
                    continue;
                }

                if (state == 0)
                {
                    if (int.TryParse(line, out int idx))
                    {
                        currentIndex = idx;
                        state = 1;
                    }
                    else if (line.Contains("-->"))
                    {
                        currentIndex = file.Items.Count + 1;
                        if (ParseTimings(line, out start, out end))
                        {
                            state = 2;
                        }
                    }
                }
                else if (state == 1)
                {
                    if (ParseTimings(line, out start, out end))
                    {
                        state = 2;
                    }
                    else
                    {
                        textLines.Add(lines[i]);
                    }
                }
                else if (state == 2)
                {
                    if (i + 1 < lines.Length && lines[i + 1].Trim().Contains("-->") && int.TryParse(line, out int nextIdx))
                    {
                        file.Items.Add(new SubtitleItem
                        {
                            Index = currentIndex,
                            Start = start,
                            End = end,
                            Text = string.Join(Environment.NewLine, textLines)
                        });
                        textLines.Clear();
                        currentIndex = nextIdx;
                        state = 1;
                    }
                    else if (line.Contains("-->") && ParseTimings(line, out var nextStart, out var nextEnd))
                    {
                        file.Items.Add(new SubtitleItem
                        {
                            Index = currentIndex,
                            Start = start,
                            End = end,
                            Text = string.Join(Environment.NewLine, textLines)
                        });
                        textLines.Clear();
                        currentIndex = file.Items.Count + 1;
                        start = nextStart;
                        end = nextEnd;
                        state = 2;
                    }
                    else
                    {
                        textLines.Add(lines[i]);
                    }
                }
            }

            if (state == 2 && textLines.Count > 0)
            {
                file.Items.Add(new SubtitleItem
                {
                    Index = currentIndex,
                    Start = start,
                    End = end,
                    Text = string.Join(Environment.NewLine, textLines)
                });
            }

            return file;
        }

        private bool ParseTimings(string line, out TimeSpan start, out TimeSpan end)
        {
            start = TimeSpan.Zero;
            end = TimeSpan.Zero;

            var parts = line.Split(new[] { "-->" }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) return false;

            return ParseTime(parts[0].Trim(), out start) && ParseTime(parts[1].Trim(), out end);
        }

        private bool ParseTime(string s, out TimeSpan time)
        {
            time = TimeSpan.Zero;
            s = s.Replace(',', '.'); 
            
            if (TimeSpan.TryParse(s, out time)) return true;

            var match = Regex.Match(s, @"^(\d+):(\d+):(\d+)(?:\.(\d+))?$");
            if (match.Success)
            {
                int h = int.Parse(match.Groups[1].Value);
                int m = int.Parse(match.Groups[2].Value);
                int sec = int.Parse(match.Groups[3].Value);
                int ms = 0;
                if (match.Groups[4].Success)
                {
                    var msStr = match.Groups[4].Value;
                    if (msStr.Length == 1) ms = int.Parse(msStr) * 100;
                    else if (msStr.Length == 2) ms = int.Parse(msStr) * 10;
                    else if (msStr.Length >= 3) ms = int.Parse(msStr.Substring(0, 3));
                }
                time = new TimeSpan(0, h, m, sec, ms);
                return true;
            }
            return false;
        }

        public string Format(SubtitleFile file, double fps = 23.976)
        {
            var sb = new StringBuilder();
            int idx = 1;
            foreach (var item in file.Items)
            {
                sb.AppendLine(idx.ToString());
                sb.AppendLine($"{FormatTime(item.Start)} --> {FormatTime(item.End)}");
                sb.AppendLine(item.Text);
                sb.AppendLine();
                idx++;
            }
            return sb.ToString();
        }

        private string FormatTime(TimeSpan t)
        {
            return $"{(int)t.TotalHours:D2}:{t.Minutes:D2}:{t.Seconds:D2},{t.Milliseconds:D3}";
        }
    }
}

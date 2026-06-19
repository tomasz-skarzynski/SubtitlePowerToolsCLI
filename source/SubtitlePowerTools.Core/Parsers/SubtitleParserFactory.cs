using System;
using System.IO;
using System.Text.RegularExpressions;
using SubtitlePowerTools.Core.Models;

namespace SubtitlePowerTools.Core.Parsers
{
    public static class SubtitleParserFactory
    {
        public static ISubtitleParser GetParser(SubtitleFormat format)
        {
            return format switch
            {
                SubtitleFormat.Srt => new SrtParser(),
                SubtitleFormat.MicroDvd => new MicroDvdParser(),
                SubtitleFormat.Mpl2 => new Mpl2Parser(),
                SubtitleFormat.TmPlayer => new TmPlayerParser(),
                SubtitleFormat.PlainText => new PlainTextParser(),
                _ => throw new NotSupportedException($"Format '{format}' is not supported.")
            };
        }

        public static SubtitleFormat DetectFormat(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return SubtitleFormat.Unknown;

            var lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            int checkLinesCount = Math.Min(lines.Length, 10);

            bool maybeMicroDvd = false;
            for (int i = 0; i < checkLinesCount; i++)
            {
                if (Regex.IsMatch(lines[i].Trim(), @"^\{\d+\}\{\d+\}"))
                {
                    maybeMicroDvd = true;
                    break;
                }
            }
            if (maybeMicroDvd) return SubtitleFormat.MicroDvd;

            bool maybeMpl2 = false;
            for (int i = 0; i < checkLinesCount; i++)
            {
                if (Regex.IsMatch(lines[i].Trim(), @"^\[\d+\]\[\d+\]"))
                {
                    maybeMpl2 = true;
                    break;
                }
            }
            if (maybeMpl2) return SubtitleFormat.Mpl2;

            bool maybeSrt = false;
            for (int i = 0; i < checkLinesCount; i++)
            {
                if (lines[i].Contains("-->"))
                {
                    maybeSrt = true;
                    break;
                }
            }
            if (maybeSrt) return SubtitleFormat.Srt;

            bool maybeTmPlayer = false;
            for (int i = 0; i < checkLinesCount; i++)
            {
                if (Regex.IsMatch(lines[i].Trim(), @"^\d{1,2}:\d{2}:\d{2}:"))
                {
                    maybeTmPlayer = true;
                    break;
                }
            }
            if (maybeTmPlayer) return SubtitleFormat.TmPlayer;

            return SubtitleFormat.PlainText;
        }

        public static ISubtitleParser GetParserForContent(string content)
        {
            var format = DetectFormat(content);
            if (format == SubtitleFormat.Unknown)
                throw new InvalidDataException("Unable to determine subtitle format from content.");
            return GetParser(format);
        }

        public static SubtitleFormat GetFormatFromExtension(string path)
        {
            var ext = Path.GetExtension(path).ToLowerInvariant();
            return ext switch
            {
                ".srt" => SubtitleFormat.Srt,
                ".sub" => SubtitleFormat.MicroDvd, 
                ".txt" => SubtitleFormat.Mpl2,     
                ".sbt" => SubtitleFormat.TmPlayer,
                ".dat" => SubtitleFormat.Srt,
                _ => SubtitleFormat.Unknown
            };
        }
    }
}

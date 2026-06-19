using System;
using System.Text;
using SubtitlePowerTools.Core.Models;

namespace SubtitlePowerTools.Core.Encodings
{
    public static class SubtitleEncodingHelper
    {
        static SubtitleEncodingHelper()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        public static Encoding GetEncoding(string encodingName)
        {
            return encodingName.ToLowerInvariant() switch
            {
                "utf8" or "utf-8" => new UTF8Encoding(true), 
                "ansi" or "windows-1250" or "1250" => Encoding.GetEncoding(1250), 
                "unicode" or "utf16" or "utf-16" => Encoding.Unicode, 
                "unicodebe" or "utf-16be" => Encoding.BigEndianUnicode, 
#pragma warning disable SYSLIB0001 
                "utf7" or "utf-7" => Encoding.UTF7,
#pragma warning restore SYSLIB0001
                "ascii" => Encoding.ASCII,
                _ => new UTF8Encoding(false) 
            };
        }

        public static string RemovePolishDiacritics(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                switch (c)
                {
                    case 'ą': sb.Append('a'); break;
                    case 'ć': sb.Append('c'); break;
                    case 'ę': sb.Append('e'); break;
                    case 'ł': sb.Append('l'); break;
                    case 'ń': sb.Append('n'); break;
                    case 'ó': sb.Append('o'); break;
                    case 'ś': sb.Append('s'); break;
                    case 'ź': sb.Append('z'); break;
                    case 'ż': sb.Append('z'); break;
                    case 'Ą': sb.Append('A'); break;
                    case 'Ć': sb.Append('C'); break;
                    case 'Ę': sb.Append('E'); break;
                    case 'Ł': sb.Append('L'); break;
                    case 'Ń': sb.Append('N'); break;
                    case 'Ó': sb.Append('O'); break;
                    case 'Ś': sb.Append('S'); break;
                    case 'Ź': sb.Append('Z'); break;
                    case 'Ż': sb.Append('Z'); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }

        public static string ReadFile(string path)
        {
            using var reader = new System.IO.StreamReader(path, Encoding.UTF8, true);
            var content = reader.ReadToEnd();
            var detectedEncoding = reader.CurrentEncoding;

            if (content.Contains("\uFFFD"))
            {
                try
                {
                    var ansiEnc = Encoding.GetEncoding(1250);
                    var ansiContent = System.IO.File.ReadAllText(path, ansiEnc);
                    if (!ansiContent.Contains("\uFFFD"))
                    {
                        return ansiContent;
                    }
                }
                catch
                {
                }
            }

            return content;
        }

        public static void WriteFile(string path, string content, string encodingName)
        {
            var encoding = GetEncoding(encodingName);
            
            if (encodingName.ToLowerInvariant() == "ascii")
            {
                content = RemovePolishDiacritics(content);
            }

            System.IO.File.WriteAllText(path, content, encoding);
        }
    }
}

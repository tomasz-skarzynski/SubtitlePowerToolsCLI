using System.Collections.Generic;
using System.Linq;

namespace SubtitlePowerTools.Core.Models
{
    public class SubtitleFile
    {
        public List<SubtitleItem> Items { get; set; } = new();
        public SubtitleFormat Format { get; set; } = SubtitleFormat.Unknown;

        public void StripSdh()
        {
            var cleanedItems = new List<SubtitleItem>();

            foreach (var item in Items)
            {
                var lines = item.Text.Split(new[] { "\r\n", "\r", "\n" }, System.StringSplitOptions.None);
                var cleanedLines = new List<string>();

                foreach (var line in lines)
                {
                    var cleanedLine = System.Text.RegularExpressions.Regex.Replace(line, @"\[[^\]]*\]", "");
                    cleanedLine = System.Text.RegularExpressions.Regex.Replace(cleanedLine, @"\([^)]*\)", "");
                    cleanedLine = System.Text.RegularExpressions.Regex.Replace(cleanedLine, @"\s+", " ");

                    var noHtml = System.Text.RegularExpressions.Regex.Replace(cleanedLine, @"<[^>]*>", "").Trim();

                    var strippedDash = noHtml;
                    if (strippedDash.StartsWith("-") || strippedDash.StartsWith("–") || strippedDash.StartsWith("—"))
                    {
                        strippedDash = strippedDash.Substring(1).Trim();
                    }

                    if (!string.IsNullOrWhiteSpace(strippedDash))
                    {
                        cleanedLines.Add(cleanedLine.Trim());
                    }
                }

                if (cleanedLines.Count > 0)
                {
                    var newText = string.Join(System.Environment.NewLine, cleanedLines);
                    
                    var checkText = System.Text.RegularExpressions.Regex.Replace(newText, @"<[^>]*>", "").Trim();
                    if (checkText.StartsWith("-") || checkText.StartsWith("–") || checkText.StartsWith("—"))
                    {
                        checkText = checkText.Substring(1).Trim();
                    }

                    if (!string.IsNullOrWhiteSpace(checkText))
                    {
                        if (cleanedLines.Count == 1)
                        {
                            var singleLine = cleanedLines[0];
                            if (singleLine.StartsWith("-") || singleLine.StartsWith("–") || singleLine.StartsWith("—"))
                            {
                                singleLine = singleLine.Substring(1).Trim();
                            }
                            newText = singleLine;
                        }

                        var newItem = item.Clone();
                        newItem.Text = newText;
                        cleanedItems.Add(newItem);
                    }
                }
            }

            Items = cleanedItems;

            for (int i = 0; i < Items.Count; i++)
            {
                Items[i].Index = i + 1;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using SubtitlePowerTools.Core.Models;

namespace SubtitlePowerTools.Core.Matching
{
    public class AlignedPair
    {
        public SubtitleItem EngItem { get; set; } = new();
        public string PlText { get; set; } = string.Empty;
        public List<int> PlSourceIndices { get; set; } = new();
    }

    public class SubtitleMatcher
    {

        private static readonly string[] PolishCreditKeywords = new[]
        {
            "autor", "tłumaczenie", "napisy", "wersja", "synchro", "zgrał", "dopasował", "tekst"
        };

        public static bool IsDialogueLine(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;

            foreach (var kw in PolishCreditKeywords)
            {
                if (text.Contains(kw, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            return true;
        }

        public static void EnsureVirtualTimestampsIfPlainText(List<SubtitleItem> engItems, List<SubtitleItem> plItems)
        {
            if (plItems.Count > 0 && plItems.All(item => item.Start == TimeSpan.Zero && item.End == TimeSpan.Zero))
            {
                for (int j = 0; j < plItems.Count; j++)
                {
                    double fraction = (double)j / plItems.Count;
                    int targetIndex = (int)(fraction * engItems.Count);
                    if (targetIndex >= engItems.Count) targetIndex = engItems.Count - 1;
                    if (targetIndex < 0) targetIndex = 0;

                    if (engItems.Count > 0)
                    {
                        plItems[j].Start = engItems[targetIndex].Start;
                        plItems[j].End = engItems[targetIndex].End;
                    }
                }
            }
        }

        public static double EstimateGlobalOffset(List<SubtitleItem> engItems, List<SubtitleItem> plItems)
        {
            EnsureVirtualTimestampsIfPlainText(engItems, plItems);
            if (engItems.Count == 0 || plItems.Count == 0) return 0.0;

            var engDialogue = engItems.Where(item => item.Text.Length > 2).ToList();
            var plDialogue = plItems.Where(item => IsDialogueLine(item.Text)).ToList();

            if (engDialogue.Count == 0 || plDialogue.Count == 0) return 0.0;

            var offsetVotes = new List<double>();
            int limitEng = System.Math.Min(200, engDialogue.Count);
            int limitPl = System.Math.Min(200, plDialogue.Count);

            for (int i = 0; i < limitEng; i++)
            {
                var engItem = engDialogue[i];
                double engDur = (engItem.End - engItem.Start).TotalSeconds;
                if (engDur < 0.8) continue;

                for (int j = 0; j < limitPl; j++)
                {
                    var plItem = plDialogue[j];
                    double plDur = (plItem.End - plItem.Start).TotalSeconds;
                    if (plDur < 0.8) continue;

                    if (System.Math.Abs(engDur - plDur) < 1.2)
                    {
                        double offset = plItem.Start.TotalSeconds - engItem.Start.TotalSeconds;
                        offsetVotes.Add(offset);
                    }
                }
            }

            if (offsetVotes.Count == 0)
            {
                for (int i = 0; i < limitEng; i++)
                {
                    var engItem = engDialogue[i];
                    double engDur = (engItem.End - engItem.Start).TotalSeconds;
                    for (int j = 0; j < limitPl; j++)
                    {
                        var plItem = plDialogue[j];
                        double plDur = (plItem.End - plItem.Start).TotalSeconds;
                        if (System.Math.Abs(engDur - plDur) < 1.5)
                        {
                            double offset = plItem.Start.TotalSeconds - engItem.Start.TotalSeconds;
                            offsetVotes.Add(offset);
                        }
                    }
                }
            }

            if (offsetVotes.Count == 0) return 0.0;

            double bestOffset = 0.0;
            int maxVotes = -1;

            foreach (var offset in offsetVotes)
            {
                int count = offsetVotes.Count(v => System.Math.Abs(v - offset) < 0.75);
                if (count > maxVotes)
                {
                    maxVotes = count;
                    bestOffset = offset;
                }
            }

            var clusterVotes = offsetVotes.Where(v => System.Math.Abs(v - bestOffset) < 0.75).ToList();
            return clusterVotes.Count > 0 ? clusterVotes.Average() : bestOffset;
        }

        public static List<AlignedPair> AlignSubtitles(List<SubtitleItem> engItems, List<SubtitleItem> plItems, double? manualOffset = null)
        {
            EnsureVirtualTimestampsIfPlainText(engItems, plItems);
            double offset = manualOffset ?? EstimateGlobalOffset(engItems, plItems);

            int m = engItems.Count;
            int n = plItems.Count;

            var dp = new double[m + 1, n + 1];
            var choice = new int[m + 1, n + 1]; 

            dp[0, 0] = 0;
            for (int i = 1; i <= m; i++)
            {
                dp[i, 0] = dp[i - 1, 0] + GetSkipEngCost(engItems[i - 1]);
                choice[i, 0] = 2; 
            }
            for (int j = 1; j <= n; j++)
            {
                dp[0, j] = dp[0, j - 1] + GetSkipPlCost(plItems[j - 1]);
                choice[0, j] = 3; 
            }

            for (int i = 1; i <= m; i++)
            {
                var eng = engItems[i - 1];
                for (int j = 1; j <= n; j++)
                {
                    var pl = plItems[j - 1];

                    double matchCost = GetMatchCost(eng, pl, offset);
                    double scoreMatch = dp[i - 1, j - 1] + matchCost;

                    double scoreSkipEng = dp[i - 1, j] + GetSkipEngCost(eng);

                    double scoreSkipPl = dp[i, j - 1] + GetSkipPlCost(pl);

                    double min = scoreMatch;
                    int ch = 1; 

                    if (scoreSkipEng < min)
                    {
                        min = scoreSkipEng;
                        ch = 2; 
                    }
                    if (scoreSkipPl < min)
                    {
                        min = scoreSkipPl;
                        ch = 3; 
                    }

                    dp[i, j] = min;
                    choice[i, j] = ch;
                }
            }

            var alignedPairs = new List<AlignedPair>();
            int curI = m;
            int curJ = n;

            while (curI > 0 || curJ > 0)
            {
                int ch = choice[curI, curJ];
                if (ch == 1) 
                {
                    alignedPairs.Add(new AlignedPair
                    {
                        EngItem = engItems[curI - 1],
                        PlText = plItems[curJ - 1].Text,
                        PlSourceIndices = new List<int> { plItems[curJ - 1].Index }
                    });
                    curI--;
                    curJ--;
                }
                else if (ch == 2) 
                {
                    alignedPairs.Add(new AlignedPair
                    {
                        EngItem = engItems[curI - 1],
                        PlText = string.Empty,
                        PlSourceIndices = new List<int>()
                    });
                    curI--;
                }
                else 
                {
                    curJ--;
                }
            }

            alignedPairs.Reverse();

            for (int i = 0; i < alignedPairs.Count; i++)
            {
                alignedPairs[i].EngItem.Index = i + 1;
            }

            return alignedPairs;
        }

        private static double GetMatchCost(SubtitleItem eng, SubtitleItem pl, double offset)
        {
            double engStart = eng.Start.TotalSeconds;
            double plStartAdjusted = pl.Start.TotalSeconds - offset;

            double timeDiff = Math.Abs(plStartAdjusted - engStart);
            double engDur = (eng.End - eng.Start).TotalSeconds;
            double plDur = (pl.End - pl.Start).TotalSeconds;
            double durDiff = Math.Abs(plDur - engDur);

            double engLen = eng.Text.Length;
            double plLen = pl.Text.Length;
            double lenDiff = Math.Abs(engLen - plLen) / 50.0; 

            return timeDiff * 3.0 + durDiff * 1.5 + lenDiff;
        }

        private static double GetSkipEngCost(SubtitleItem eng)
        {
            return 5.0; 
        }

        private static double GetSkipPlCost(SubtitleItem pl)
        {
            if (!IsDialogueLine(pl.Text))
            {
                return 0.5; 
            }
            return 4.0; 
        }
    }
}

using Xunit;
using System;
using System.Collections.Generic;
using SubtitlePowerTools.Core.Models;
using SubtitlePowerTools.Core.Matching;

namespace SubtitlePowerTools.Tests
{
    public class SubtitleMatcherTests
    {
        [Fact]
        public void TestIsDialogueLine()
        {
            Assert.False(SubtitleMatcher.IsDialogueLine("Autor: Janek"));
            Assert.False(SubtitleMatcher.IsDialogueLine("wersja zgrana z blu-ray"));
            Assert.True(SubtitleMatcher.IsDialogueLine("Cześć, co robisz?"));
            Assert.True(SubtitleMatcher.IsDialogueLine("Nie wiem."));
        }

        [Fact]
        public void TestOffsetEstimationAndAlignment()
        {
            var engItems = new List<SubtitleItem>
            {
                new() { Index = 1, Start = TimeSpan.FromSeconds(12.0), End = TimeSpan.FromSeconds(14.0), Text = "Hello" },
                new() { Index = 2, Start = TimeSpan.FromSeconds(14.0), End = TimeSpan.FromSeconds(16.0), Text = "Hi" },
                new() { Index = 3, Start = TimeSpan.FromSeconds(20.0), End = TimeSpan.FromSeconds(22.0), Text = "How are you?" },
                new() { Index = 4, Start = TimeSpan.FromSeconds(24.0), End = TimeSpan.FromSeconds(26.0), Text = "I am fine." }
            };

            var plItems = new List<SubtitleItem>
            {
                new() { Index = 1, Start = TimeSpan.FromSeconds(2.0), End = TimeSpan.FromSeconds(4.0), Text = "Autor napisów: Jan Kowalski" }, 
                new() { Index = 2, Start = TimeSpan.FromSeconds(4.0), End = TimeSpan.FromSeconds(6.0), Text = "Cześć" },               
                new() { Index = 3, Start = TimeSpan.FromSeconds(6.0), End = TimeSpan.FromSeconds(8.0), Text = "Hej" },                 
                new() { Index = 4, Start = TimeSpan.FromSeconds(12.0), End = TimeSpan.FromSeconds(14.0), Text = "Jak się masz?" },      
                new() { Index = 5, Start = TimeSpan.FromSeconds(16.0), End = TimeSpan.FromSeconds(18.0), Text = "Mam się dobrze." }     
            };

            double estimatedOffset = SubtitleMatcher.EstimateGlobalOffset(engItems, plItems);
            Assert.Equal(-8.0, estimatedOffset, precision: 1);

            var aligned = SubtitleMatcher.AlignSubtitles(engItems, plItems, estimatedOffset);

            Assert.Equal(4, aligned.Count);
            
            Assert.Equal("Cześć", aligned[0].PlText);
            Assert.Equal("Hej", aligned[1].PlText);
            Assert.Equal("Jak się masz?", aligned[2].PlText);
            Assert.Equal("Mam się dobrze.", aligned[3].PlText);

            Assert.Equal(TimeSpan.FromSeconds(12.0), aligned[0].EngItem.Start);
            Assert.Equal(TimeSpan.FromSeconds(14.0), aligned[1].EngItem.Start);
            Assert.Equal(TimeSpan.FromSeconds(20.0), aligned[2].EngItem.Start);
            Assert.Equal(TimeSpan.FromSeconds(24.0), aligned[3].EngItem.Start);
        }

        [Fact]
        public void TestOffsetEstimationWithMissingRecap()
        {
            var engItems = new List<SubtitleItem>
            {
                new() { Index = 1, Start = TimeSpan.FromSeconds(2.0), End = TimeSpan.FromSeconds(4.0), Text = "Previously on..." },
                new() { Index = 2, Start = TimeSpan.FromSeconds(5.0), End = TimeSpan.FromSeconds(7.0), Text = "Previously on recap 2..." },
                new() { Index = 3, Start = TimeSpan.FromSeconds(10.0), End = TimeSpan.FromSeconds(12.0), Text = "Previously on recap 3..." },
                new() { Index = 4, Start = TimeSpan.FromSeconds(15.0), End = TimeSpan.FromSeconds(17.0), Text = "Previously on recap 4..." },
                new() { Index = 5, Start = TimeSpan.FromSeconds(20.0), End = TimeSpan.FromSeconds(22.0), Text = "Previously on recap 5..." },
                
                new() { Index = 6, Start = TimeSpan.FromSeconds(80.0), End = TimeSpan.FromSeconds(82.0), Text = "You sent labs?" },
                new() { Index = 7, Start = TimeSpan.FromSeconds(82.0), End = TimeSpan.FromSeconds(83.5), Text = "No indication." },
                new() { Index = 8, Start = TimeSpan.FromSeconds(84.0), End = TimeSpan.FromSeconds(86.0), Text = "Dude just dropped." },
                new() { Index = 9, Start = TimeSpan.FromSeconds(87.0), End = TimeSpan.FromSeconds(90.0), Text = "Grab Langdon." }
            };

            var plItems = new List<SubtitleItem>
            {
                new() { Index = 1, Start = TimeSpan.FromSeconds(12.0), End = TimeSpan.FromSeconds(14.0), Text = "Badany?" },
                new() { Index = 2, Start = TimeSpan.FromSeconds(14.0), End = TimeSpan.FromSeconds(15.5), Text = "Nic nie wskazywało." },
                new() { Index = 3, Start = TimeSpan.FromSeconds(16.0), End = TimeSpan.FromSeconds(18.0), Text = "Nagle padł." },
                new() { Index = 4, Start = TimeSpan.FromSeconds(19.0), End = TimeSpan.FromSeconds(22.0), Text = "Wołaj Langdona." }
            };

            double estimatedOffset = SubtitleMatcher.EstimateGlobalOffset(engItems, plItems);
            Assert.Equal(-68.0, estimatedOffset, precision: 1);

            var aligned = SubtitleMatcher.AlignSubtitles(engItems, plItems, estimatedOffset);

            Assert.Equal(9, aligned.Count);
            
            for (int i = 0; i < 5; i++)
            {
                Assert.Empty(aligned[i].PlText);
            }

            Assert.Equal("Badany?", aligned[5].PlText);
            Assert.Equal("Nic nie wskazywało.", aligned[6].PlText);
            Assert.Equal("Nagle padł.", aligned[7].PlText);
            Assert.Equal("Wołaj Langdona.", aligned[8].PlText);
        }

        [Fact]
        public void TestPlainTextScriptAlignment()
        {
            var engItems = new List<SubtitleItem>
            {
                new() { Index = 1, Start = TimeSpan.FromSeconds(10.0), End = TimeSpan.FromSeconds(12.0), Text = "Hello" },
                new() { Index = 2, Start = TimeSpan.FromSeconds(15.0), End = TimeSpan.FromSeconds(17.0), Text = "How are you?" },
                new() { Index = 3, Start = TimeSpan.FromSeconds(20.0), End = TimeSpan.FromSeconds(22.0), Text = "Goodbye" }
            };

            var plItems = new List<SubtitleItem>
            {
                new() { Index = 1, Start = TimeSpan.Zero, End = TimeSpan.Zero, Text = "Cześć" },
                new() { Index = 2, Start = TimeSpan.Zero, End = TimeSpan.Zero, Text = "Jak się masz?" },
                new() { Index = 3, Start = TimeSpan.Zero, End = TimeSpan.Zero, Text = "Do widzenia" }
            };

            var aligned = SubtitleMatcher.AlignSubtitles(engItems, plItems);

            Assert.Equal(3, aligned.Count);
            Assert.Equal("Cześć", aligned[0].PlText);
            Assert.Equal("Jak się masz?", aligned[1].PlText);
            Assert.Equal("Do widzenia", aligned[2].PlText);

            Assert.Equal(TimeSpan.FromSeconds(10.0), aligned[0].EngItem.Start);
            Assert.Equal(TimeSpan.FromSeconds(15.0), aligned[1].EngItem.Start);
            Assert.Equal(TimeSpan.FromSeconds(20.0), aligned[2].EngItem.Start);
        }
    }
}

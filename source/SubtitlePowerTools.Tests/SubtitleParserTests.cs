using Xunit;
using System;
using SubtitlePowerTools.Core.Models;
using SubtitlePowerTools.Core.Parsers;
using SubtitlePowerTools.Core.Encodings;

namespace SubtitlePowerTools.Tests
{
    public class SubtitleParserTests
    {
        [Fact]
        public void TestSrtParser_ParseAndFormat()
        {
            var content = @"1
00:00:12,500 --> 00:00:14,200
Hello World

2
00:00:20,000 --> 00:00:22,850
Line 1
Line 2
";
            var parser = new SrtParser();
            var file = parser.Parse(content);

            Assert.Equal(SubtitleFormat.Srt, file.Format);
            Assert.Equal(2, file.Items.Count);

            Assert.Equal(1, file.Items[0].Index);
            Assert.Equal(TimeSpan.FromSeconds(12.5), file.Items[0].Start);
            Assert.Equal(TimeSpan.FromSeconds(14.2), file.Items[0].End);
            Assert.Equal("Hello World", file.Items[0].Text);

            Assert.Equal(2, file.Items[1].Index);
            Assert.Equal(TimeSpan.FromSeconds(20), file.Items[1].Start);
            Assert.Equal(TimeSpan.FromSeconds(22.85), file.Items[1].End);
            Assert.Equal("Line 1" + Environment.NewLine + "Line 2", file.Items[1].Text);

            var formatted = parser.Format(file).Trim();
            Assert.Contains("00:00:12,500 --> 00:00:14,200", formatted);
            Assert.Contains("00:00:20,000 --> 00:00:22,850", formatted);
        }

        [Fact]
        public void TestMicroDvdParser_ParseAndFormat()
        {
            var content = @"{1}{1}25.000
{250}{300}Hello MicroDVD
{500}{550}Line 1|Line 2";

            var parser = new MicroDvdParser();
            var file = parser.Parse(content);

            Assert.Equal(SubtitleFormat.MicroDvd, file.Format);
            Assert.Equal(2, file.Items.Count);

            Assert.Equal(TimeSpan.FromSeconds(10.0), file.Items[0].Start);
            Assert.Equal(TimeSpan.FromSeconds(12.0), file.Items[0].End);
            Assert.Equal("Hello MicroDVD", file.Items[0].Text);

            var formatted = parser.Format(file, 25.0).Trim();
            Assert.Contains("{250}{300}Hello MicroDVD", formatted);
            Assert.Contains("{500}{550}Line 1|Line 2", formatted);
        }

        [Fact]
        public void TestMpl2Parser_ParseAndFormat()
        {
            var content = @"[125][140]Hello MPL2
[200][225]First line|Second line";

            var parser = new Mpl2Parser();
            var file = parser.Parse(content);

            Assert.Equal(SubtitleFormat.Mpl2, file.Format);
            Assert.Equal(2, file.Items.Count);

            Assert.Equal(TimeSpan.FromSeconds(12.5), file.Items[0].Start);
            Assert.Equal(TimeSpan.FromSeconds(14.0), file.Items[0].End);

            var formatted = parser.Format(file).Trim();
            Assert.Contains("[125][140]Hello MPL2", formatted);
        }

        [Fact]
        public void TestTmPlayerParser_ParseAndFormat()
        {
            var content = @"00:00:12:Hello TMPlayer
00:00:20:Second line|Third line";

            var parser = new TmPlayerParser();
            var file = parser.Parse(content);

            Assert.Equal(SubtitleFormat.TmPlayer, file.Format);
            Assert.Equal(2, file.Items.Count);

            Assert.Equal(TimeSpan.FromSeconds(12.0), file.Items[0].Start);
            Assert.True(file.Items[0].End <= TimeSpan.FromSeconds(20.0));

            var formatted = parser.Format(file).Trim();
            Assert.Contains("00:00:12:Hello TMPlayer", formatted);
        }

        [Fact]
        public void TestDiacriticsRemoval()
        {
            var original = "Zażółć gęślą jaźń AĄĆĘŁŃÓŚŹŻ";
            var expected = "Zazolc gesla jazn AACELNOSZZ";
            var result = SubtitleEncodingHelper.RemovePolishDiacritics(original);
            Assert.Equal(expected, result);
        }

        [Fact]
        public void TestStripSdh()
        {
            var file = new SubtitleFile();
            file.Items.Add(new SubtitleItem { Index = 1, Text = "One, two, three." });
            file.Items.Add(new SubtitleItem { Index = 2, Text = "   - [grunts]" });
            file.Items.Add(new SubtitleItem { Index = 3, Text = " - Okay.\n   [monitors beeping rapidly]" });
            file.Items.Add(new SubtitleItem { Index = 4, Text = "  - He's still seizing. [sighs]" });
            file.Items.Add(new SubtitleItem { Index = 5, Text = "  - Excellent.\n[patient rasping softly]" });
            file.Items.Add(new SubtitleItem { Index = 6, Text = "   - [scoffs]" });

            file.StripSdh();

            Assert.Equal(4, file.Items.Count);
            Assert.Equal(1, file.Items[0].Index);
            Assert.Equal("One, two, three.", file.Items[0].Text);
            
            Assert.Equal(2, file.Items[1].Index);
            Assert.Equal("Okay.", file.Items[1].Text);
            
            Assert.Equal(3, file.Items[2].Index);
            Assert.Equal("He's still seizing.", file.Items[2].Text);
            
            Assert.Equal(4, file.Items[3].Index);
            Assert.Equal("Excellent.", file.Items[3].Text);
        }
    }
}

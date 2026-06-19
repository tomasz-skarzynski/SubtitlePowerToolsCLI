using System;

namespace SubtitlePowerTools.Core.Models
{
    public class SubtitleItem
    {
        public int Index { get; set; }
        public TimeSpan Start { get; set; }
        public TimeSpan End { get; set; }
        public string Text { get; set; } = string.Empty;
        public string? Speaker { get; set; }
        public string? SpeakerMetadata { get; set; }

        public SubtitleItem Clone()
        {
            return new SubtitleItem
            {
                Index = this.Index,
                Start = this.Start,
                End = this.End,
                Text = this.Text,
                Speaker = this.Speaker,
                SpeakerMetadata = this.SpeakerMetadata
            };
        }
    }
}

using SubtitlePowerTools.Core.Models;

namespace SubtitlePowerTools.Core.Parsers
{
    public interface ISubtitleParser
    {
        SubtitleFile Parse(string content, double fps = 23.976);
        string Format(SubtitleFile file, double fps = 23.976);
    }
}

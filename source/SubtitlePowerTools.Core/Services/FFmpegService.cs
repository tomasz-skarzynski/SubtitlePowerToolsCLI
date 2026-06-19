using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using SubtitlePowerTools.Core.Models;

namespace SubtitlePowerTools.Core.Services
{
    public class SubtitleStreamInfo
    {
        public int Index { get; set; }
        public string CodecName { get; set; } = string.Empty;
        public string Language { get; set; } = "und";
        public string Title { get; set; } = string.Empty;
    }

    public class FFmpegService
    {
        public static bool IsFFmpegAvailable()
        {
            try
            {
                var code = RunProcess("ffmpeg", "-version", out _, out _);
                return code == 0;
            }
            catch
            {
                return false;
            }
        }

        public static List<SubtitleStreamInfo> ListSubtitleTracks(string videoPath)
        {
            if (!File.Exists(videoPath))
                throw new FileNotFoundException("Video file not found.", videoPath);

            string args = $"-v error -select_streams s -show_entries stream=index,codec_name:stream_tags=language,title -of json \"{videoPath}\"";
            
            int exitCode = RunProcess("ffprobe", args, out string stdout, out string stderr);
            if (exitCode != 0)
            {
                throw new InvalidOperationException($"ffprobe failed with exit code {exitCode}. Stderr: {stderr}");
            }

            var tracks = new List<SubtitleStreamInfo>();
            try
            {
                using var doc = JsonDocument.Parse(stdout);
                if (doc.RootElement.TryGetProperty("streams", out var streamsElement) && streamsElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var stream in streamsElement.EnumerateArray())
                    {
                        var info = new SubtitleStreamInfo();
                        if (stream.TryGetProperty("index", out var indexProp))
                        {
                            info.Index = indexProp.GetInt32();
                        }
                        if (stream.TryGetProperty("codec_name", out var codecProp))
                        {
                            info.CodecName = codecProp.GetString() ?? string.Empty;
                        }
                        if (stream.TryGetProperty("tags", out var tagsProp))
                        {
                            if (tagsProp.TryGetProperty("language", out var langProp))
                            {
                                info.Language = langProp.GetString() ?? "und";
                            }
                            if (tagsProp.TryGetProperty("title", out var titleProp))
                            {
                                info.Title = titleProp.GetString() ?? string.Empty;
                            }
                        }
                        tracks.Add(info);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to parse ffprobe output JSON. Output was: " + stdout, ex);
            }

            return tracks;
        }

        public static void ExtractSubtitleTrack(string videoPath, int absoluteStreamIndex, string outputPath)
        {
            if (!File.Exists(videoPath))
                throw new FileNotFoundException("Video file not found.", videoPath);

            string args = $"-y -i \"{videoPath}\" -map 0:{absoluteStreamIndex} \"{outputPath}\"";

            int exitCode = RunProcess("ffmpeg", args, out _, out string stderr);
            if (exitCode != 0)
            {
                throw new InvalidOperationException($"ffmpeg extract failed with exit code {exitCode}. Stderr: {stderr}");
            }
        }

        public static void EmbedSubtitleTrack(string videoPath, string subtitlePath, string outputPath, string language = "pol", string title = "Polish")
        {
            if (!File.Exists(videoPath))
                throw new FileNotFoundException("Video file not found.", videoPath);
            if (!File.Exists(subtitlePath))
                throw new FileNotFoundException("Subtitle file not found.", subtitlePath);

            string ext = Path.GetExtension(outputPath).ToLowerInvariant();
            string codec = ext == ".mp4" ? "mov_text" : "srt";

            int currentSubTracksCount = 0;
            try
            {
                currentSubTracksCount = ListSubtitleTracks(videoPath).Count;
            }
            catch
            {
            }

            string args = $"-y -i \"{videoPath}\" -i \"{subtitlePath}\" -map 0 -map 1 -c copy -c:s {codec} -metadata:s:s:{currentSubTracksCount} language={language} -metadata:s:s:{currentSubTracksCount} title=\"{title}\" \"{outputPath}\"";

            int exitCode = RunProcess("ffmpeg", args, out _, out string stderr);
            if (exitCode != 0)
            {
                throw new InvalidOperationException($"ffmpeg embed failed with exit code {exitCode}. Stderr: {stderr}");
            }
        }

        public static void RemoveSubtitleTracks(string videoPath, string outputPath)
        {
            if (!File.Exists(videoPath))
                throw new FileNotFoundException("Video file not found.", videoPath);

            string args = $"-y -i \"{videoPath}\" -c copy -sn \"{outputPath}\"";

            int exitCode = RunProcess("ffmpeg", args, out _, out string stderr);
            if (exitCode != 0)
            {
                throw new InvalidOperationException($"ffmpeg remove subtitles failed with exit code {exitCode}. Stderr: {stderr}");
            }
        }

        public static void RenameSubtitleTrack(string videoPath, string outputPath, int subtitleTrackIndex, string language, string title)
        {
            if (!File.Exists(videoPath))
                throw new FileNotFoundException("Video file not found.", videoPath);

            string args = $"-y -i \"{videoPath}\" -c copy -metadata:s:s:{subtitleTrackIndex} language={language} -metadata:s:s:{subtitleTrackIndex} title=\"{title}\" \"{outputPath}\"";

            int exitCode = RunProcess("ffmpeg", args, out _, out string stderr);
            if (exitCode != 0)
            {
                throw new InvalidOperationException($"ffmpeg rename subtitle failed with exit code {exitCode}. Stderr: {stderr}");
            }
        }

        private static int RunProcess(string filename, string arguments, out string stdout, out string stderr)
        {
            using var process = new Process();
            process.StartInfo.FileName = filename;
            process.StartInfo.Arguments = arguments;
            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;
            process.StartInfo.UseShellExecute = false;
            process.StartInfo.CreateNoWindow = true;

            process.Start();

            var readStdoutTask = Task.Run(() => process.StandardOutput.ReadToEnd());
            var readStderrTask = Task.Run(() => process.StandardError.ReadToEnd());

            Task.WaitAll(readStdoutTask, readStderrTask);

            process.WaitForExit();

            stdout = readStdoutTask.Result;
            stderr = readStderrTask.Result;
            return process.ExitCode;
        }
    }
}

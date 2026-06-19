using System;
using System.CommandLine;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Spectre.Console;
using SubtitlePowerTools.Core.Models;
using SubtitlePowerTools.Core.Parsers;
using SubtitlePowerTools.Core.Encodings;
using SubtitlePowerTools.Core.Services;
using SubtitlePowerTools.Core.Matching;
using SubtitlePowerTools.CLI.UI;

namespace SubtitlePowerTools.CLI
{
    class Program
    {
        static async Task<int> Main(string[] args)
        {
            var rootCommand = new RootCommand("Subtitle Power Tools CLI - A modern utility for video subtitle operations, translation, and timing matching.");

            var stripSdhOpt = new Option<bool>("--strip-sdh", () => false, "Remove Hearing Impaired (SDH) subtitles (e.g. [grunts], (screams)) and re-index the remaining subtitles.");

            var listVideoPathArg = new Argument<string>("video-path", "Path to the video file (mkv, mp4, etc.)");
            var listCommand = new Command("list", "List all subtitle tracks inside a video file")
            {
                listVideoPathArg
            };
            listCommand.SetHandler(context =>
            {
                var videoPath = context.ParseResult.GetValueForArgument(listVideoPathArg);
                HandleList(videoPath);
            });

            var extractVideoPathArg = new Argument<string>("video-path", "Path to the video file");
            var extractOutputPathArg = new Argument<string>("output-path", "Path to save the extracted subtitles (e.g. output.srt)");
            var extractTrackOpt = new Option<int>(new[] { "--track", "-t" }, () => -1, "Index of the subtitle track to extract. Defaults to first track.");
            var extractUseExternalOpt = new Option<bool>(new[] { "--use-external", "-e" }, () => false, "Search and use external subtitle file in the same folder if present.");
            
            var extractCommand = new Command("extract", "Extract subtitle tracks from a video file")
            {
                extractVideoPathArg,
                extractOutputPathArg,
                extractTrackOpt,
                extractUseExternalOpt,
                stripSdhOpt
            };
            extractCommand.SetHandler(context =>
            {
                var videoPath = context.ParseResult.GetValueForArgument(extractVideoPathArg);
                var outputPath = context.ParseResult.GetValueForArgument(extractOutputPathArg);
                var trackIndex = context.ParseResult.GetValueForOption(extractTrackOpt);
                var useExternal = context.ParseResult.GetValueForOption(extractUseExternalOpt);
                var stripSdh = context.ParseResult.GetValueForOption(stripSdhOpt);
                HandleExtract(videoPath, outputPath, trackIndex, useExternal, stripSdh);
            });

            // Embed Command
            var embedVideoPathArg = new Argument<string>("video-path", "Path to the input video file");
            var embedSubPathArg = new Argument<string>("subtitle-path", "Path to the subtitle file to embed");
            var embedOutputPathArg = new Argument<string>("output-path", "Path to save the new video file");
            var embedLangOpt = new Option<string>(new[] { "--lang", "-l" }, () => "pol", "ISO 639-2 language code for the subtitle track");
            var embedTitleOpt = new Option<string>(new[] { "--title", "-t" }, () => "Polish", "Title of the subtitle track");

            var embedCommand = new Command("embed", "Embed subtitles into a video file")
            {
                embedVideoPathArg,
                embedSubPathArg,
                embedOutputPathArg,
                embedLangOpt,
                embedTitleOpt
            };
            embedCommand.SetHandler(context =>
            {
                var videoPath = context.ParseResult.GetValueForArgument(embedVideoPathArg);
                var subtitlePath = context.ParseResult.GetValueForArgument(embedSubPathArg);
                var outputPath = context.ParseResult.GetValueForArgument(embedOutputPathArg);
                var lang = context.ParseResult.GetValueForOption(embedLangOpt);
                var title = context.ParseResult.GetValueForOption(embedTitleOpt);
                HandleEmbed(videoPath, subtitlePath, outputPath, lang ?? "pol", title ?? "Polish");
            });

            // Remove Command
            var removeVideoPathArg = new Argument<string>("video-path", "Path to the input video file");
            var removeOutputPathArg = new Argument<string>("output-path", "Path to save the new video file without subtitles");

            var removeCommand = new Command("remove", "Remove all subtitle tracks from a video file")
            {
                removeVideoPathArg,
                removeOutputPathArg
            };
            removeCommand.SetHandler(context =>
            {
                var videoPath = context.ParseResult.GetValueForArgument(removeVideoPathArg);
                var outputPath = context.ParseResult.GetValueForArgument(removeOutputPathArg);
                HandleRemove(videoPath, outputPath);
            });

            // Rename Command
            var renameVideoPathArg = new Argument<string>("video-path", "Path to the input video file");
            var renameOutputPathArg = new Argument<string>("output-path", "Path to save the renamed video file");
            var renameTitleOpt = new Option<string>(new[] { "--title", "-t" }, "New title for the subtitle track");
            var renameLangOpt = new Option<string>(new[] { "--lang", "-l" }, () => "und", "ISO 639-2 language code for the subtitle track");
            var renameTrackOpt = new Option<int>(new[] { "--track-index", "-s" }, () => 0, "0-based index of the subtitle track to rename");

            var renameCommand = new Command("rename", "Rename / set title or language of a subtitle track in a video file")
            {
                renameVideoPathArg,
                renameOutputPathArg,
                renameTitleOpt,
                renameLangOpt,
                renameTrackOpt
            };
            renameCommand.SetHandler(context =>
            {
                var videoPath = context.ParseResult.GetValueForArgument(renameVideoPathArg);
                var outputPath = context.ParseResult.GetValueForArgument(renameOutputPathArg);
                var title = context.ParseResult.GetValueForOption(renameTitleOpt);
                var lang = context.ParseResult.GetValueForOption(renameLangOpt);
                var trackIndex = context.ParseResult.GetValueForOption(renameTrackOpt);
                HandleRename(videoPath, outputPath, trackIndex, lang ?? "und", title ?? "");
            });

            var convertInputPathArg = new Argument<string>("input-path", "Path to the input subtitle file");
            var convertOutputPathArg = new Argument<string>("output-path", "Path to the output subtitle file");
            var convertFormatOpt = new Option<string>(new[] { "--format", "-f" }, "Output format (srt, microdvd, mpl2, tmplayer). Defaults to output file extension.");
            var convertEncodingOpt = new Option<string>(new[] { "--encoding", "-e" }, () => "utf8", "Output encoding (utf8, ansi, unicode, unicodebe, utf7, ascii)");
            var convertFpsOpt = new Option<double>("--fps", () => 23.976, "FPS to use for MicroDVD frame conversions");

            var convertCommand = new Command("convert", "Convert subtitles between formats and encodings")
            {
                convertInputPathArg,
                convertOutputPathArg,
                convertFormatOpt,
                convertEncodingOpt,
                convertFpsOpt,
                stripSdhOpt
            };
            convertCommand.SetHandler(context =>
            {
                var inputPath = context.ParseResult.GetValueForArgument(convertInputPathArg);
                var outputPath = context.ParseResult.GetValueForArgument(convertOutputPathArg);
                var formatStr = context.ParseResult.GetValueForOption(convertFormatOpt);
                var encodingStr = context.ParseResult.GetValueForOption(convertEncodingOpt);
                var fps = context.ParseResult.GetValueForOption(convertFpsOpt);
                var stripSdh = context.ParseResult.GetValueForOption(stripSdhOpt);
                HandleConvert(inputPath, outputPath, formatStr, encodingStr ?? "utf8", fps, stripSdh);
            });

            var translateInputPathArg = new Argument<string>("input-path", "Path to the input subtitle file");
            var translateOutputPathArg = new Argument<string>("output-path", "Path to save the translated subtitle file");
            var translateLangOpt = new Option<string>(new[] { "--lang", "-l" }, "Target language to translate into") { IsRequired = true };
            var translateApiKeyOpt = new Option<string>(new[] { "--api-key", "-k" }, "Google Gemini API Key") { IsRequired = true };
            var translateModelOpt = new Option<string>(new[] { "--model", "-m" }, () => "gemini-1.5-flash", "Gemini Model to use");
            var translateEncodingOpt = new Option<string>(new[] { "--encoding", "-e" }, () => "utf8", "Output encoding");

            var translateCommand = new Command("translate", "Translate subtitles using Google Gemini (requires --api-key and --lang)")
            {
                translateInputPathArg,
                translateOutputPathArg,
                translateLangOpt,
                translateApiKeyOpt,
                translateModelOpt,
                translateEncodingOpt,
                stripSdhOpt
            };
            translateCommand.SetHandler(async (context) =>
            {
                var inputPath = context.ParseResult.GetValueForArgument(translateInputPathArg);
                var outputPath = context.ParseResult.GetValueForArgument(translateOutputPathArg);
                var lang = context.ParseResult.GetValueForOption(translateLangOpt) ?? "Polish";
                var apiKey = context.ParseResult.GetValueForOption(translateApiKeyOpt);
                var model = context.ParseResult.GetValueForOption(translateModelOpt);
                var encodingStr = context.ParseResult.GetValueForOption(translateEncodingOpt);
                var stripSdh = context.ParseResult.GetValueForOption(stripSdhOpt);
                await HandleTranslate(inputPath, outputPath, lang, apiKey ?? string.Empty, model ?? "gemini-1.5-flash", encodingStr ?? "utf8", stripSdh);
            });

            var matchRefPathArg = new Argument<string>("ref-path", "Path to original/reference subtitles (correct timestamps)");
            var matchTranslatedPathArg = new Argument<string>("translated-path", "Path to translated subtitles (translated text, incorrect timings)");
            var matchOutputPathArg = new Argument<string>("output-path", "Path to save the aligned subtitles");
            var matchApiKeyOpt = new Option<string>(new[] { "--api-key", "-k" }, "Google Gemini API Key (required only if using --gemini)");
            var matchModelOpt = new Option<string>(new[] { "--model", "-m" }, () => "gemini-1.5-flash", "Gemini Model to use");
            var matchGeminiOpt = new Option<bool>(new[] { "--gemini", "-g" }, () => false, "Use Gemini semantic matching instead of algorithmic sequence matching");
            var matchInteractiveOpt = new Option<bool>(new[] { "--interactive", "-i" }, () => false, "Open the interactive alignment terminal UI before saving");
            var matchOffsetOpt = new Option<double?>(new[] { "--offset", "-o" }, "Manual offset (in seconds) to shift translated subtitles by before matching");
            var matchEncodingOpt = new Option<string>(new[] { "--encoding", "-e" }, () => "utf8", "Output encoding");
            var matchFpsOpt = new Option<double>("--fps", () => 23.976, "FPS to use for MicroDVD timing calculations");

            var matchRemoveUnmatchedOpt = new Option<bool>("--remove-unmatched", () => false, "Remove unmatched reference subtitles from the output instead of keeping them in the original language.");

            var matchCommand = new Command("match", "Align translated subtitles to reference timestamps (requires --api-key if using --gemini)")
            {
                matchRefPathArg,
                matchTranslatedPathArg,
                matchOutputPathArg,
                matchApiKeyOpt,
                matchModelOpt,
                matchGeminiOpt,
                matchInteractiveOpt,
                matchOffsetOpt,
                matchEncodingOpt,
                matchFpsOpt,
                stripSdhOpt,
                matchRemoveUnmatchedOpt
            };
            matchCommand.SetHandler(async (context) =>
            {
                var refPath = context.ParseResult.GetValueForArgument(matchRefPathArg);
                var translatedPath = context.ParseResult.GetValueForArgument(matchTranslatedPathArg);
                var outputPath = context.ParseResult.GetValueForArgument(matchOutputPathArg);
                var apiKey = context.ParseResult.GetValueForOption(matchApiKeyOpt);
                var model = context.ParseResult.GetValueForOption(matchModelOpt);
                var useGemini = context.ParseResult.GetValueForOption(matchGeminiOpt);
                var interactive = context.ParseResult.GetValueForOption(matchInteractiveOpt);
                var offset = context.ParseResult.GetValueForOption(matchOffsetOpt);
                var encodingStr = context.ParseResult.GetValueForOption(matchEncodingOpt);
                var fps = context.ParseResult.GetValueForOption(matchFpsOpt);
                var stripSdh = context.ParseResult.GetValueForOption(stripSdhOpt);
                var removeUnmatched = context.ParseResult.GetValueForOption(matchRemoveUnmatchedOpt);
                
                await HandleMatch(refPath, translatedPath, outputPath, apiKey, model ?? "gemini-1.5-flash", useGemini, interactive, offset, encodingStr ?? "utf8", fps, stripSdh, removeUnmatched);
            });

            rootCommand.AddCommand(listCommand);
            rootCommand.AddCommand(extractCommand);
            rootCommand.AddCommand(embedCommand);
            rootCommand.AddCommand(removeCommand);
            rootCommand.AddCommand(renameCommand);
            rootCommand.AddCommand(convertCommand);
            rootCommand.AddCommand(translateCommand);
            rootCommand.AddCommand(matchCommand);

            return await rootCommand.InvokeAsync(args);
        }

        #region Command Handlers

        private static void HandleList(string videoPath)
        {
            try
            {
                if (!FFmpegService.IsFFmpegAvailable())
                {
                    AnsiConsole.MarkupLine("[red]Error: ffprobe/ffmpeg is not available in system PATH.[/]");
                    return;
                }

                AnsiConsole.MarkupLine($"[cyan]Querying subtitle tracks inside: {Path.GetFileName(videoPath)}...[/]");
                var tracks = FFmpegService.ListSubtitleTracks(videoPath);

                if (tracks.Count == 0)
                {
                    AnsiConsole.MarkupLine("[yellow]No subtitle tracks found in the video file.[/]");
                    return;
                }

                var table = new Table().Border(TableBorder.Rounded);
                table.AddColumn("[bold]Stream Index[/]");
                table.AddColumn("[bold]Codec[/]");
                table.AddColumn("[bold]Language[/]");
                table.AddColumn("[bold]Title[/]");

                foreach (var track in tracks)
                {
                    table.AddRow(track.Index.ToString(), track.CodecName, track.Language, track.Title);
                }

                AnsiConsole.Write(table);
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
            }
        }

        private static void HandleExtract(string videoPath, string outputPath, int trackIndex, bool useExternal, bool stripSdh)
        {
            try
            {
                if (useExternal)
                {
                    string dir = Path.GetDirectoryName(videoPath) ?? ".";
                    string nameWithoutExt = Path.GetFileNameWithoutExtension(videoPath);
                    string[] subtitleExtensions = { ".srt", ".txt", ".sub", ".sbt" };
                    string? externalFile = null;

                    foreach (var ext in subtitleExtensions)
                    {
                        string possiblePath = Path.Combine(dir, nameWithoutExt + ext);
                        if (File.Exists(possiblePath))
                        {
                            externalFile = possiblePath;
                            break;
                        }
                    }

                    if (externalFile != null)
                    {
                        AnsiConsole.MarkupLine($"[green]Found external subtitle file: {Path.GetFileName(externalFile)}. Copying and processing...[/]");
                        if (stripSdh)
                        {
                            string extContent = SubtitleEncodingHelper.ReadFile(externalFile);
                            var extParser = SubtitleParserFactory.GetParserForContent(extContent);
                            var extFile = extParser.Parse(extContent);
                            extFile.StripSdh();
                            string formatted = extParser.Format(extFile);
                            SubtitleEncodingHelper.WriteFile(outputPath, formatted, "utf8");
                        }
                        else
                        {
                            File.Copy(externalFile, outputPath, true);
                        }
                        AnsiConsole.MarkupLine($"[bold green]Successfully saved external subtitle file to {outputPath}[/]");
                        return;
                    }
                    else
                    {
                        AnsiConsole.MarkupLine("[yellow]No external subtitle file found in the video folder. Proceeding with video track extraction...[/]");
                    }
                }

                if (!FFmpegService.IsFFmpegAvailable())
                {
                    AnsiConsole.MarkupLine("[red]Error: ffmpeg is not available in system PATH.[/]");
                    return;
                }

                var tracks = FFmpegService.ListSubtitleTracks(videoPath);
                if (tracks.Count == 0)
                {
                    AnsiConsole.MarkupLine("[red]Error: No subtitle tracks found in the video file to extract.[/]");
                    return;
                }

                int absoluteIndex = trackIndex;
                if (trackIndex == -1)
                {
                    absoluteIndex = tracks.First().Index;
                }
                else if (!tracks.Any(t => t.Index == trackIndex))
                {
                    AnsiConsole.MarkupLine($"[yellow]Warning: Specified stream index {trackIndex} is not a valid subtitle stream. Using first found subtitle stream index: {tracks.First().Index}.[/]");
                    absoluteIndex = tracks.First().Index;
                }

                AnsiConsole.MarkupLine($"[cyan]Extracting subtitle stream {absoluteIndex} to {outputPath}...[/]");
                FFmpegService.ExtractSubtitleTrack(videoPath, absoluteIndex, outputPath);

                if (stripSdh)
                {
                    AnsiConsole.MarkupLine("[cyan]Stripping Hearing Impaired (SDH) tags...[/]");
                    string content = SubtitleEncodingHelper.ReadFile(outputPath);
                    var parser = SubtitleParserFactory.GetParserForContent(content);
                    var file = parser.Parse(content);
                    file.StripSdh();
                    string formatted = parser.Format(file);
                    SubtitleEncodingHelper.WriteFile(outputPath, formatted, "utf8");
                }

                AnsiConsole.MarkupLine($"[bold green]Successfully extracted subtitle track to {outputPath}[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
            }
        }

        private static void HandleEmbed(string videoPath, string subtitlePath, string outputPath, string lang, string title)
        {
            try
            {
                if (!FFmpegService.IsFFmpegAvailable())
                {
                    AnsiConsole.MarkupLine("[red]Error: ffmpeg is not available in system PATH.[/]");
                    return;
                }

                AnsiConsole.MarkupLine($"[cyan]Embedding subtitle {Path.GetFileName(subtitlePath)} into {outputPath}...[/]");
                FFmpegService.EmbedSubtitleTrack(videoPath, subtitlePath, outputPath, lang, title);
                AnsiConsole.MarkupLine($"[bold green]Successfully embedded subtitle track and saved video to {outputPath}[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
            }
        }

        private static void HandleRemove(string videoPath, string outputPath)
        {
            try
            {
                if (!FFmpegService.IsFFmpegAvailable())
                {
                    AnsiConsole.MarkupLine("[red]Error: ffmpeg is not available in system PATH.[/]");
                    return;
                }

                AnsiConsole.MarkupLine($"[cyan]Removing all subtitle tracks from {Path.GetFileName(videoPath)}...[/]");
                FFmpegService.RemoveSubtitleTracks(videoPath, outputPath);
                AnsiConsole.MarkupLine($"[bold green]Successfully removed all subtitles and saved video to {outputPath}[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
            }
        }

        private static void HandleRename(string videoPath, string outputPath, int trackIndex, string lang, string title)
        {
            try
            {
                if (!FFmpegService.IsFFmpegAvailable())
                {
                    AnsiConsole.MarkupLine("[red]Error: ffmpeg is not available in system PATH.[/]");
                    return;
                }

                AnsiConsole.MarkupLine($"[cyan]Renaming subtitle track {trackIndex} in {Path.GetFileName(videoPath)} (lang: {lang}, title: '{title}')...[/]");
                FFmpegService.RenameSubtitleTrack(videoPath, outputPath, trackIndex, lang, title);
                AnsiConsole.MarkupLine($"[bold green]Successfully renamed subtitle track and saved video to {outputPath}[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
            }
        }

        private static void HandleConvert(string inputPath, string outputPath, string? formatStr, string encodingStr, double fps, bool stripSdh)
        {
            try
            {
                if (!File.Exists(inputPath))
                {
                    AnsiConsole.MarkupLine($"[red]Error: Input subtitle file not found: {inputPath}[/]");
                    return;
                }

                AnsiConsole.MarkupLine($"[cyan]Reading input file...[/]");
                string content = SubtitleEncodingHelper.ReadFile(inputPath);
                var inputParser = SubtitleParserFactory.GetParserForContent(content);
                var subFile = inputParser.Parse(content, fps);
                AnsiConsole.MarkupLine($"[green]Detected input format: {subFile.Format} ({subFile.Items.Count} items)[/]");

                if (stripSdh)
                {
                    subFile.StripSdh();
                }

                SubtitleFormat targetFormat;
                if (!string.IsNullOrEmpty(formatStr))
                {
                    targetFormat = formatStr.ToLowerInvariant() switch
                    {
                        "srt" => SubtitleFormat.Srt,
                        "microdvd" or "sub" => SubtitleFormat.MicroDvd,
                        "mpl2" => SubtitleFormat.Mpl2,
                        "tmplayer" or "tmp" => SubtitleFormat.TmPlayer,
                        _ => throw new ArgumentException($"Unknown format specified: {formatStr}")
                    };
                }
                else
                {
                    targetFormat = SubtitleParserFactory.GetFormatFromExtension(outputPath);
                    if (targetFormat == SubtitleFormat.Unknown)
                    {
                        targetFormat = SubtitleFormat.Srt; 
                        AnsiConsole.MarkupLine("[yellow]Could not determine target format from file extension. Defaulting to SRT.[/]");
                    }
                }

                var outputParser = SubtitleParserFactory.GetParser(targetFormat);
                string formatted = outputParser.Format(subFile, fps);

                AnsiConsole.MarkupLine($"[cyan]Writing output file using encoding {encodingStr}...[/]");
                SubtitleEncodingHelper.WriteFile(outputPath, formatted, encodingStr);

                AnsiConsole.MarkupLine($"[bold green]Successfully converted subtitle file to {outputPath} in {targetFormat} format.[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
            }
        }

        private static async Task HandleTranslate(string inputPath, string outputPath, string lang, string apiKey, string model, string encodingStr, bool stripSdh)
        {
            try
            {
                if (!File.Exists(inputPath))
                {
                    AnsiConsole.MarkupLine($"[red]Error: Input file not found: {inputPath}[/]");
                    return;
                }

                string content = SubtitleEncodingHelper.ReadFile(inputPath);
                var parser = SubtitleParserFactory.GetParserForContent(content);
                var subFile = parser.Parse(content);

                if (stripSdh)
                {
                    subFile.StripSdh();
                }

                var gemini = new GeminiService();
                string contextProfile = "";

                await AnsiConsole.Status()
                    .Spinner(Spinner.Known.Dots)
                    .StartAsync("Analyzing movie narrative context and character genders using Gemini...", async ctx =>
                    {
                        var sampleSb = new System.Text.StringBuilder();
                        foreach (var item in subFile.Items.Take(150))
                        {
                            sampleSb.AppendLine(item.Text);
                        }
                        contextProfile = await gemini.AnalyzeContextAsync(apiKey, model, sampleSb.ToString());
                    });

                AnsiConsole.MarkupLine("[green]Successfully analyzed video narrative and built character context profile.[/]");

                var translatedItems = new List<SubtitleItem>();

                await AnsiConsole.Progress()
                    .Columns(new ProgressColumn[]
                    {
                        new TaskDescriptionColumn(),
                        new ProgressBarColumn(),
                        new PercentageColumn(),
                        new RemainingTimeColumn()
                    })
                    .StartAsync(async ctx =>
                    {
                        var task = ctx.AddTask($"[cyan]Translating subtitles to {lang}...[/]");
                        var progress = new Progress<double>(val => task.Value = val * 100);

                        translatedItems = await gemini.TranslateSubtitlesAsync(apiKey, model, subFile.Items, contextProfile, lang, progress);
                    });

                var translatedFile = new SubtitleFile
                {
                    Format = subFile.Format,
                    Items = translatedItems
                };

                string formattedContent = parser.Format(translatedFile);
                SubtitleEncodingHelper.WriteFile(outputPath, formattedContent, encodingStr);

                AnsiConsole.MarkupLine($"[bold green]Successfully translated subtitles and saved to {outputPath}[/]");
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
            }
        }

        private static async Task HandleMatch(
            string refPath, 
            string translatedPath, 
            string outputPath, 
            string? apiKey, 
            string model, 
            bool useGemini, 
            bool interactive, 
            double? offset, 
            string encodingStr, 
            double fps,
            bool stripSdh,
            bool removeUnmatched)
        {
            try
            {
                if (!File.Exists(refPath))
                {
                    AnsiConsole.MarkupLine($"[red]Error: Reference subtitle file not found: {refPath}[/]");
                    return;
                }
                if (!File.Exists(translatedPath))
                {
                    AnsiConsole.MarkupLine($"[red]Error: Translated subtitle file not found: {translatedPath}[/]");
                    return;
                }

                AnsiConsole.MarkupLine("[cyan]Parsing reference subtitles...[/]");
                string refContent = SubtitleEncodingHelper.ReadFile(refPath);
                var refParser = SubtitleParserFactory.GetParserForContent(refContent);
                var refFile = refParser.Parse(refContent, fps);

                AnsiConsole.MarkupLine("[cyan]Parsing translated subtitles...[/]");
                string translatedContent = SubtitleEncodingHelper.ReadFile(translatedPath);
                var translatedParser = SubtitleParserFactory.GetParserForContent(translatedContent);
                var translatedFile = translatedParser.Parse(translatedContent, fps);

                if (stripSdh)
                {
                    refFile.StripSdh();
                    translatedFile.StripSdh();
                }

                List<AlignedPair> alignedPairs = new();

                if (useGemini)
                {
                    if (string.IsNullOrEmpty(apiKey))
                    {
                        AnsiConsole.MarkupLine("[red]Error: Gemini API Key (--api-key / -k) is required when using --gemini matching mode.[/]");
                        return;
                    }

                    var gemini = new GeminiService();

                    await AnsiConsole.Progress()
                        .Columns(new ProgressColumn[]
                        {
                            new TaskDescriptionColumn(),
                            new ProgressBarColumn(),
                            new PercentageColumn(),
                            new RemainingTimeColumn()
                        })
                        .StartAsync(async ctx =>
                        {
                            var task = ctx.AddTask("[cyan]Aligning subtitles semantically via Gemini...[/]");
                            var progress = new Progress<double>(val => task.Value = val * 100);

                            var matchedItems = await gemini.MatchSubtitlesWithGeminiAsync(apiKey, model, refFile.Items, translatedFile.Items, progress);
                            alignedPairs = matchedItems.Select(item => new AlignedPair
                            {
                                EngItem = refFile.Items.First(e => e.Index == item.Index),
                                PlText = item.Text
                            }).ToList();
                        });
                }
                else
                {
                    AnsiConsole.MarkupLine("[cyan]Running algorithmic alignment...[/]");
                    double calculatedOffset = offset ?? SubtitleMatcher.EstimateGlobalOffset(refFile.Items, translatedFile.Items);
                    if (offset == null)
                    {
                        AnsiConsole.MarkupLine($"[green]Estimated timing shift: {calculatedOffset:F3} seconds[/]");
                    }
                    else
                    {
                        AnsiConsole.MarkupLine($"[green]Applying manual shift: {calculatedOffset:F3} seconds[/]");
                    }

                    alignedPairs = SubtitleMatcher.AlignSubtitles(refFile.Items, translatedFile.Items, calculatedOffset);
                }

                bool save = true;

                if (interactive)
                {
                    var matcherUi = new InteractiveMatcher(alignedPairs);
                    save = matcherUi.Run();
                }

                if (save)
                {
                    int firstMatchedIndex = alignedPairs.FindIndex(p => !string.IsNullOrEmpty(p.PlText));
                    var finalItems = new List<SubtitleItem>();

                    for (int idx = 0; idx < alignedPairs.Count; idx++)
                    {
                        var pair = alignedPairs[idx];
                        bool isMatched = !string.IsNullOrEmpty(pair.PlText);

                        if (isMatched)
                        {
                            finalItems.Add(new SubtitleItem
                            {
                                Index = finalItems.Count + 1,
                                Start = pair.EngItem.Start,
                                End = pair.EngItem.End,
                                Text = pair.PlText
                            });
                        }
                        else
                        {
                            bool isLeading = firstMatchedIndex >= 0 && idx < firstMatchedIndex;
                            if (isLeading && !removeUnmatched)
                            {
                                finalItems.Add(new SubtitleItem
                                {
                                    Index = finalItems.Count + 1,
                                    Start = pair.EngItem.Start,
                                    End = pair.EngItem.End,
                                    Text = pair.EngItem.Text
                                });
                            }
                        }
                    }

                    for (int i = 0; i < finalItems.Count; i++)
                    {
                        var current = finalItems[i];
                        if (string.IsNullOrWhiteSpace(current.Text)) continue;

                        double idealDurSeconds = System.Math.Max(1.5, System.Math.Min(7.0, current.Text.Length / 16.0));
                        var idealEnd = current.Start + System.TimeSpan.FromSeconds(idealDurSeconds);

                        var currentDur = (current.End - current.Start).TotalSeconds;
                        if (currentDur < idealDurSeconds)
                        {
                            System.TimeSpan maxAllowedEnd;
                            if (i + 1 < finalItems.Count)
                            {
                                maxAllowedEnd = finalItems[i + 1].Start - System.TimeSpan.FromMilliseconds(100);
                            }
                            else
                            {
                                maxAllowedEnd = current.Start + System.TimeSpan.FromSeconds(7.0);
                            }

                            if (maxAllowedEnd > current.End)
                            {
                                var newEnd = idealEnd;
                                if (newEnd > maxAllowedEnd)
                                {
                                    newEnd = maxAllowedEnd;
                                }

                                if (newEnd > current.End)
                                {
                                    current.End = newEnd;
                                }
                            }
                        }
                    }

                    var matchedFile = new SubtitleFile
                    {
                        Format = refFile.Format,
                        Items = finalItems
                    };

                    string formatted = refParser.Format(matchedFile);
                    SubtitleEncodingHelper.WriteFile(outputPath, formatted, encodingStr);
                    AnsiConsole.MarkupLine($"[bold green]Successfully saved aligned subtitles to {outputPath}[/]");
                }
                else
                {
                    AnsiConsole.MarkupLine("[yellow]Matching aborted. Output file was not saved.[/]");
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
            }
        }

        #endregion
    }
}

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using SubtitlePowerTools.Core.Models;

namespace SubtitlePowerTools.Core.Services
{
    public class GeminiService
    {
        private readonly HttpClient _httpClient;

        public GeminiService()
        {
            _httpClient = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        }

        private async Task<string> GenerateContentAsync(string apiKey, string model, string prompt, bool forceJson = false)
        {
            if (string.IsNullOrEmpty(model))
            {
                model = "gemini-1.5-flash";
            }

            string url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                },
                generationConfig = forceJson ? new { responseMimeType = "application/json" } : null
            };

            var jsonContent = JsonSerializer.Serialize(requestBody);
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(jsonContent, Encoding.UTF8, "application/json")
            };

            var response = await _httpClient.SendAsync(request);
            var responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Gemini API returned error code {response.StatusCode}. Response: {responseString}");
            }

            try
            {
                using var doc = JsonDocument.Parse(responseString);
                var candidates = doc.RootElement.GetProperty("candidates");
                var firstCandidate = candidates[0];
                var content = firstCandidate.GetProperty("content");
                var parts = content.GetProperty("parts");
                var firstPart = parts[0];
                return firstPart.GetProperty("text").GetString() ?? string.Empty;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to parse Gemini API response. Response was: " + responseString, ex);
            }
        }

        public async Task<string> AnalyzeContextAsync(string apiKey, string model, string subtitleText)
        {
            string prompt = $@"
Analyze the following movie subtitle text. Identify:
1. The main topic, theme, or genre of the movie/video.
2. A list of main characters, their gender (male/female/unknown), and relationship to each other.
3. Guidelines on tone or style (e.g. formal, slang, archaic).

Return the results ONLY as a valid JSON object matching this structure:
{{
  ""genre"": ""genre description"",
  ""summary"": ""short summary"",
  ""characters"": [
     {{""name"": ""character name"", ""gender"": ""male/female/unknown"", ""details"": ""who they are""}}
  ],
  ""guidelines"": [""instruction 1"", ""instruction 2""]
}}

Subtitles Text:
{subtitleText}
";
            return await GenerateContentAsync(apiKey, model, prompt, forceJson: true);
        }

        public async Task<List<SubtitleItem>> TranslateSubtitlesAsync(
            string apiKey, 
            string model, 
            List<SubtitleItem> items, 
            string contextProfileJson, 
            string targetLanguage = "Polish",
            IProgress<double>? progress = null)
        {
            var translatedItems = new List<SubtitleItem>();
            int batchSize = 40; 
            int total = items.Count;

            for (int i = 0; i < total; i += batchSize)
            {
                var batch = items.GetRange(i, Math.Min(batchSize, total - i));

                var sb = new StringBuilder();
                foreach (var item in batch)
                {
                    var cleanText = item.Text.Replace("\r", "").Replace("\n", " [br] ");
                    sb.AppendLine($"{item.Index} ||| {cleanText}");
                }

                string prompt = $@"
You are a professional translator translating subtitles into natural {targetLanguage}.
Below is the context profile of the video (in JSON format) containing character genders:
{contextProfileJson}

Use this profile to ensure correct grammatical gender inflections and context-appropriate vocabulary in the target language {targetLanguage} (e.g. if the target language is Polish, past tense verbs: ""bylam"" for females, ""bylem"" for males; adjectives: ""zadowolona"" vs ""zadowolony""). If the speaker is unclear, use standard context clues or neutral expressions.

Translate the following subtitles. Replace "" [br] "" with line breaks in the translated text if needed, or keep lines clean. Preserve formatting.
Return the translation ONLY as a valid JSON array of objects with the structure:
[
  {{ ""index"": 1, ""text"": ""translated text in {targetLanguage}"" }},
  {{ ""index"": 2, ""text"": ""translated text in {targetLanguage}"" }}
]

Subtitles to translate:
{sb}
";
                string jsonResult = await GenerateContentAsync(apiKey, model, prompt, forceJson: true);

                try
                {
                    using var doc = JsonDocument.Parse(jsonResult);
                    var dict = new Dictionary<int, string>();
                    foreach (var element in doc.RootElement.EnumerateArray())
                    {
                        if (element.TryGetProperty("index", out var idxProp) && element.TryGetProperty("text", out var textProp))
                        {
                            int idx = idxProp.GetInt32();
                            string text = textProp.GetString() ?? string.Empty;
                            text = text.Replace(" [br] ", Environment.NewLine);
                            dict[idx] = text;
                        }
                    }

                    foreach (var item in batch)
                    {
                        var newItem = item.Clone();
                        if (dict.TryGetValue(item.Index, out var translatedText))
                        {
                            newItem.Text = translatedText;
                        }
                        else
                        {
                            newItem.Text = "[Translation missing]";
                        }
                        translatedItems.Add(newItem);
                    }
                }
                catch (Exception ex)
                {
                    foreach (var item in batch)
                    {
                        var newItem = item.Clone();
                        newItem.Text = $"[Translation Error: {ex.Message}]";
                        translatedItems.Add(newItem);
                    }
                }

                progress?.Report((double)Math.Min(i + batchSize, total) / total);
            }

            return translatedItems;
        }

        public async Task<List<SubtitleItem>> MatchSubtitlesWithGeminiAsync(
            string apiKey, 
            string model, 
            List<SubtitleItem> engItems, 
            List<SubtitleItem> plItems,
            IProgress<double>? progress = null)
        {
            
            var matchedItems = new List<SubtitleItem>();
            int chunkSize = 30; 
            int total = engItems.Count;

            for (int i = 0; i < total; i += chunkSize)
            {
                var engChunk = engItems.GetRange(i, Math.Min(chunkSize, total - i));
                
                int plStart = Math.Max(0, i - 15);
                int plCount = Math.Min(plItems.Count - plStart, chunkSize + 30);
                var plChunk = plItems.GetRange(plStart, plCount);

                var engSb = new StringBuilder();
                foreach (var item in engChunk)
                {
                    engSb.AppendLine($"{item.Index} | {item.Text.Replace("\r", "").Replace("\n", " ")}");
                }

                var plSb = new StringBuilder();
                foreach (var item in plChunk)
                {
                    plSb.AppendLine($"{item.Index} | {item.Text.Replace("\r", "").Replace("\n", " ")}");
                }

                string prompt = $@"
You are matching Polish subtitles (which have incorrect timestamps/alignment) to English subtitles (which have correct timestamps).
Map each English subtitle index to the corresponding Polish text. If a Polish subtitle is split or merged, group them.
If there is no matching Polish subtitle for an English subtitle, leave it empty or write "".

Return the mapping ONLY as a valid JSON array of objects with the structure:
[
  {{ ""engIndex"": 1, ""plText"": ""matched Polish text"" }},
  {{ ""engIndex"": 2, ""plText"": ""matched Polish text"" }}
]

English Subtitles (Correct timestamps, match to these indices):
{engSb}

Polish Subtitles (Source text to extract translations from):
{plSb}
";
                try
                {
                    string jsonResult = await GenerateContentAsync(apiKey, model, prompt, forceJson: true);
                    using var doc = JsonDocument.Parse(jsonResult);
                    var dict = new Dictionary<int, string>();
                    foreach (var element in doc.RootElement.EnumerateArray())
                    {
                        if (element.TryGetProperty("engIndex", out var idxProp) && element.TryGetProperty("plText", out var textProp))
                        {
                            dict[idxProp.GetInt32()] = textProp.GetString() ?? string.Empty;
                        }
                    }

                    foreach (var item in engChunk)
                    {
                        var newItem = item.Clone();
                        if (dict.TryGetValue(item.Index, out var matchedText) && !string.IsNullOrWhiteSpace(matchedText))
                        {
                            newItem.Text = matchedText;
                        }
                        else
                        {
                            newItem.Text = ""; 
                        }
                        matchedItems.Add(newItem);
                    }
                }
                catch
                {
                    foreach (var item in engChunk)
                    {
                        var newItem = item.Clone();
                        newItem.Text = "[Matching Error]";
                        matchedItems.Add(newItem);
                    }
                }

                progress?.Report((double)Math.Min(i + chunkSize, total) / total);
            }

            return matchedItems;
        }
    }
}

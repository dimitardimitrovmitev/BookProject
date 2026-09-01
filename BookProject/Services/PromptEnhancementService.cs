using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace BookProject.Services
{
    // Expands a short user scene description into a rich, lore-aware visual prompt
    // using Google's Gemini API. The image model itself knows nothing about
    // specific books, so this is what makes "the Shattered Plains from the
    // Stormlight Archive" actually render like the real location.
    //
    // Safe by design: if no API key is configured, or the call fails for any
    // reason, it transparently returns the original description so scene
    // generation never breaks because of this feature. Transient overloads
    // (503) and rate limits (429) are retried with backoff before giving up.
    public class PromptEnhancementService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<PromptEnhancementService> _logger;
        private readonly string _apiKey;
        private readonly string _model;

        // How many times to try the request when Gemini returns a transient
        // error (503 high demand / 429 rate limit). Configurable via Gemini:MaxRetries.
        private readonly int _maxAttempts;

        public PromptEnhancementService(HttpClient httpClient, IConfiguration configuration, ILogger<PromptEnhancementService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            _apiKey = configuration["Gemini:ApiKey"] ?? string.Empty;
            _model = string.IsNullOrWhiteSpace(configuration["Gemini:Model"])
                ? "gemini-3.7-flash"
                : configuration["Gemini:Model"]!;
            _maxAttempts = int.TryParse(configuration["Gemini:MaxRetries"], out var r) && r > 0 ? r : 3;
        }

        // True when an API key is present, so callers/UI can tell if the feature
        // is actually usable.
        public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

        // The instruction that turns a book reference into a visual description.
        private const string SystemInstruction =
            "You are a visual prompt engineer for an SDXL text-to-image model. " +
            "Rewrite the user's scene description into ONE richly detailed visual prompt. " +
            "If it references a specific book, series, place, or fictional world, use your " +
            "knowledge of that source to describe how the location actually looks — geography, " +
            "architecture, flora, weather, atmosphere, colors, and notable features. " +
            "Describe ONLY what is visually seen: setting, landscape, structures, lighting, mood, " +
            "color palette, and art style. Do NOT invent named characters or add people unless the " +
            "description mentions them. Output ONLY the prompt as a comma-separated list of vivid " +
            "visual descriptors — no preamble, no explanation, no quotes, no markdown. Keep it under 120 words.";

        // Returns an enhanced visual prompt, or the original text unchanged if the
        // feature is not configured or the call ultimately fails.
        public async Task<string> ExpandScenePromptAsync(string userDescription)
        {
            var input = (userDescription ?? string.Empty).Trim();

            if (!IsConfigured)
            {
                _logger.LogWarning("[Gemini] No API key configured (Gemini:ApiKey). Using the original prompt unchanged.");
                return input;
            }

            if (string.IsNullOrWhiteSpace(input))
                return input;

            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_model}:generateContent?key={_apiKey}";

            var requestBody = new
            {
                system_instruction = new
                {
                    parts = new[] { new { text = SystemInstruction } }
                },
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[] { new { text = $"Scene: {input}" } }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.7,
                    // Extra headroom so thinking models still have room to emit the
                    // final text after their internal reasoning.
                    maxOutputTokens = 1024
                }
            };

            var json = JsonSerializer.Serialize(requestBody);

            _logger.LogInformation("[Gemini] Enhancing prompt via model '{Model}': \"{Input}\"", _model, input);

            for (var attempt = 1; attempt <= _maxAttempts; attempt++)
            {
                try
                {
                    // StringContent is consumed per send, so rebuild it each attempt.
                    using var content = new StringContent(json, Encoding.UTF8, "application/json");
                    using var response = await _httpClient.PostAsync(url, content);
                    var body = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        var enhanced = ExtractText(body);
                        if (string.IsNullOrWhiteSpace(enhanced))
                        {
                            _logger.LogWarning("[Gemini] Response contained no usable text. Falling back to the original prompt.");
                            return input;
                        }

                        _logger.LogInformation("[Gemini] Enhanced prompt: \"{Enhanced}\"", enhanced);
                        return enhanced!;
                    }

                    var status = (int)response.StatusCode;
                    var transient = status == 503 || status == 429;

                    if (transient && attempt < _maxAttempts)
                    {
                        // Back off a little and retry — these spikes are usually brief.
                        var delayMs = 600 * attempt;
                        _logger.LogWarning(
                            "[Gemini] Transient {StatusCode} (attempt {Attempt}/{Max}). Retrying in {Delay}ms…",
                            status, attempt, _maxAttempts, delayMs);
                        await Task.Delay(delayMs);
                        continue;
                    }

                    var snippet = body.Length > 500 ? body.Substring(0, 500) : body;
                    _logger.LogWarning(
                        "[Gemini] Request failed with {StatusCode} after {Attempt} attempt(s). Falling back to the original prompt. Response: {Response}",
                        status, attempt, snippet);
                    return input;
                }
                catch (Exception ex) when (attempt < _maxAttempts)
                {
                    var delayMs = 600 * attempt;
                    _logger.LogWarning(ex, "[Gemini] Call threw (attempt {Attempt}/{Max}). Retrying in {Delay}ms…", attempt, _maxAttempts, delayMs);
                    await Task.Delay(delayMs);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "[Gemini] Call threw on final attempt. Falling back to the original prompt.");
                    return input;
                }
            }

            return input;
        }

        // Pulls candidates[0].content.parts[*].text out of the Gemini response and
        // cleans up stray quotes/whitespace.
        private static string? ExtractText(string responseBody)
        {
            try
            {
                using var doc = JsonDocument.Parse(responseBody);
                if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                    candidates.ValueKind != JsonValueKind.Array ||
                    candidates.GetArrayLength() == 0)
                    return null;

                var first = candidates[0];
                if (!first.TryGetProperty("content", out var contentEl) ||
                    !contentEl.TryGetProperty("parts", out var parts) ||
                    parts.ValueKind != JsonValueKind.Array)
                    return null;

                var sb = new StringBuilder();
                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String)
                        sb.Append(t.GetString());
                }

                var text = sb.ToString().Trim().Trim('"', '\'', '`').Trim();
                return string.IsNullOrWhiteSpace(text) ? null : text;
            }
            catch
            {
                return null;
            }
        }
    }
}

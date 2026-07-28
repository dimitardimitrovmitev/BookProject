using System.Text;
using System.Text.Json;

namespace BookProject.Services
{
    // Result of an image generation: a resolvable relative URL, the seed used
    // (so the look can be reproduced), and the full prompt.
    public class GenerationResult
    {
        public string ImageUrl { get; set; } = null!;   // e.g. "/generated/{guid}.png"
        public long? Seed { get; set; }
        public string Prompt { get; set; } = null!;
    }

    public class ImageGenerationService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiUrl = "http://127.0.0.1:7860/sdapi/v1/txt2img";

        private const string NegativePrompt =
            "not safe for work, naked, nsfw, lowres, bad anatomy, " +
            "worst quality, low quality, deformed, extra limbs, disfigured, text, watermark";

        public ImageGenerationService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // --- Public API ------------------------------------------------------

        // A character portrait: fixed 512x768 front-facing framing for a
        // consistent size/format across every character.
        public async Task<GenerationResult> GeneratePortraitAsync(
            string characterName, string appearanceDescription, string outputFolder)
        {
            var prompt =
                $"front-facing portrait of {characterName}, {appearanceDescription}, " +
                "head and shoulders, centered, looking at viewer, detailed face, " +
                "character concept art, neutral background, soft studio lighting, highly detailed";

            return await GenerateAsync(prompt, width: 832, height: 1216, steps: 20, outputFolder);
        }

        // A scene: wider canvas. Each character's appearance text is appended so
        // their look carries into the scene ("descriptive consistency").
        public async Task<GenerationResult> GenerateSceneAsync(
            string sceneDescription, IEnumerable<string> characterAppearances, string outputFolder)
        {
            var appearances = string.Join(". ",
                characterAppearances.Where(a => !string.IsNullOrWhiteSpace(a)));

            var prompt = string.IsNullOrWhiteSpace(appearances)
                ? sceneDescription
                : $"{sceneDescription}. Character details: {appearances}";

            prompt += ", detailed illustration, cinematic lighting, highly detailed";

            return await GenerateAsync(prompt, width: 1216, height: 832, steps: 20, outputFolder);
        }

        // Backwards-compatible entry point used by existing scene code.
        public async Task<string> GenerateImageAsync(string prompt, string outputFolder)
        {
            var result = await GenerateAsync(prompt, width: 512, height: 512, steps: 20, outputFolder);
            return result.ImageUrl;
        }

        // --- Core ------------------------------------------------------------

        private async Task<GenerationResult> GenerateAsync(
            string prompt, int width, int height, int steps, string outputFolder)
        {
            var payload = new
            {
                prompt,
                negative_prompt = NegativePrompt,
                steps,
                width,
                height,
                seed = -1,
                sampler_name = "Euler",
                cfg_scale = 7
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.PostAsync(_apiUrl, content);
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to connect to Stable Diffusion API. Is the WebUI running with --api?", ex);
            }

            var result = await response.Content.ReadAsStringAsync();

            // A non-success status usually means the WebUI is up but the API
            // isn't enabled (launch it with --api) or the URL is wrong.
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception(
                    $"Stable Diffusion API returned {(int)response.StatusCode} for {_apiUrl}. " +
                    "Is the WebUI running with --api? Check http://127.0.0.1:7860/docs. " +
                    $"Response: {result}");
            }

            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(result);
            }
            catch (Exception)
            {
                throw new Exception($"API response is not valid JSON: {result}");
            }

            if (!doc.RootElement.TryGetProperty("images", out var imagesElement) ||
                imagesElement.GetArrayLength() == 0)
            {
                throw new Exception($"API response did not contain 'images': {result}");
            }

            var imageBase64 = imagesElement[0].GetString();
            if (string.IsNullOrWhiteSpace(imageBase64))
                throw new Exception($"API returned empty image data: {result}");

            var imageBytes = Convert.FromBase64String(imageBase64);
            var fileName = $"{Guid.NewGuid()}.png";

            Directory.CreateDirectory(outputFolder);
            var filePath = Path.Combine(outputFolder, fileName);
            await File.WriteAllBytesAsync(filePath, imageBytes);

            return new GenerationResult
            {
                // Relative URL that resolves via UseStaticFiles (wwwroot/generated).
                ImageUrl = $"/generated/{fileName}",
                Seed = ExtractSeed(doc),
                Prompt = prompt
            };
        }

        // A1111 returns an "info" JSON string that includes the seed actually used.
        private static long? ExtractSeed(JsonDocument doc)
        {
            try
            {
                if (doc.RootElement.TryGetProperty("info", out var infoElement))
                {
                    var infoJson = infoElement.GetString();
                    if (!string.IsNullOrWhiteSpace(infoJson))
                    {
                        using var info = JsonDocument.Parse(infoJson);
                        if (info.RootElement.TryGetProperty("seed", out var seedEl) &&
                            seedEl.TryGetInt64(out var seed))
                        {
                            return seed;
                        }
                    }
                }
            }
            catch
            {
                // Seed is best-effort; ignore parse failures.
            }
            return null;
        }
    }
}

using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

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

    // Portraits are generated through ComfyUI; scenes still use the a1111 WebUI
    // (unchanged) until they are migrated too.
    public class ImageGenerationService
    {
        private readonly HttpClient _httpClient;

        // --- ComfyUI (portraits) ---------------------------------------------

        private readonly string _comfyBaseUrl;   // e.g. "http://127.0.0.1:8188"
        private readonly string _comfyCheckpoint; // e.g. "dreamshaperXL_lightningDPMSDE.safetensors"
        private readonly string _clientId = Guid.NewGuid().ToString("N");

        // Max time to wait for one portrait to finish rendering (first run also
        // has to load the checkpoint into VRAM, which can take a while).
        private static readonly TimeSpan ComfyRenderTimeout = TimeSpan.FromSeconds(300);
        private static readonly TimeSpan ComfyPollInterval = TimeSpan.FromMilliseconds(750);

        // Same negative prompt as the working ComfyUI portrait template.
        private const string ComfyNegativePrompt =
            "not safe for work, naked, nsfw, lowres, bad anatomy, worst quality, low quality, " +
            "deformed, extra limbs, disfigured, text, watermark, bad hands, extra fingers, " +
            "missing fingers, cropped, long neck, blurry";

        // --- a1111 (scenes, unchanged) ---------------------------------------

        private readonly string _a1111Url = "http://127.0.0.1:7860/sdapi/v1/txt2img";

        private const string NegativePrompt =
            "not safe for work, naked, nsfw, lowres, bad anatomy, " +
            "worst quality, low quality, deformed, extra limbs, disfigured, text, watermark";

        public ImageGenerationService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _comfyBaseUrl = (configuration["ComfyUI:BaseUrl"] ?? "http://127.0.0.1:8188").TrimEnd('/');
            _comfyCheckpoint = configuration["ComfyUI:Checkpoint"] ?? "dreamshaperXL_lightningDPMSDE.safetensors";
        }

        // --- Public API: portraits (ComfyUI) ---------------------------------

        // A character portrait: fixed 832x1216 front-facing framing for a
        // consistent size/format across every character. Rendered by ComfyUI
        // using the DreamShaper XL Lightning template.
        public async Task<GenerationResult> GeneratePortraitAsync(
            string characterName, string? bookTitle, string appearanceDescription, string outputFolder)
        {
            var prompt = BuildPortraitPrompt(characterName, bookTitle, appearanceDescription);

            // A random per-request seed we generate ourselves, so we can store it
            // without having to read it back out of the model.
            var seed = Random.Shared.NextInt64(1, 9_007_199_254_740_991L);

            var imageBytes = await RunComfyPortraitAsync(prompt, seed);

            var fileName = $"{Guid.NewGuid()}.png";
            Directory.CreateDirectory(outputFolder);
            await File.WriteAllBytesAsync(Path.Combine(outputFolder, fileName), imageBytes);

            return new GenerationResult
            {
                // Relative URL that resolves via UseStaticFiles (wwwroot/generated).
                ImageUrl = $"/generated/{fileName}",
                Seed = seed,
                Prompt = prompt
            };
        }

        // Final prompt format:
        //   {Character} from {Book}, {appearance}, <fixed framing/quality suffix>
        // The appearance is optional; if empty the character's default description
        // is supplied by the caller.
        private static string BuildPortraitPrompt(string characterName, string? bookTitle, string appearanceDescription)
        {
            var subject = string.IsNullOrWhiteSpace(bookTitle)
                ? characterName.Trim()
                : $"{characterName.Trim()} from {bookTitle.Trim()}";

            var appearance = (appearanceDescription ?? string.Empty).Trim().TrimEnd(',', '.', ' ');
            var appearancePart = string.IsNullOrWhiteSpace(appearance) ? string.Empty : $"{appearance}, ";

            return
                $"{subject}, {appearancePart}front-facing portrait of a character, head and shoulders, " +
                "centered, looking at viewer, detailed face, character concept art, highly detailed, " +
                "masterpiece, best quality, sharp focus";
        }

        // --- Public API: scenes (a1111, unchanged) ---------------------------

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

            return await GenerateA1111Async(prompt, width: 1216, height: 832, steps: 20, outputFolder);
        }

        // Backwards-compatible entry point used by existing scene code.
        public async Task<string> GenerateImageAsync(string prompt, string outputFolder)
        {
            var result = await GenerateA1111Async(prompt, width: 512, height: 512, steps: 20, outputFolder);
            return result.ImageUrl;
        }

        // --- ComfyUI core ----------------------------------------------------

        // Queues the portrait workflow, waits for it to finish, and returns the
        // rendered PNG bytes.
        private async Task<byte[]> RunComfyPortraitAsync(string positivePrompt, long seed)
        {
            var workflow = BuildPortraitWorkflow(positivePrompt, ComfyNegativePrompt, 832, 1216, seed);

            var payload = JsonSerializer.Serialize(new { prompt = workflow, client_id = _clientId });
            var content = new StringContent(payload, Encoding.UTF8, "application/json");

            HttpResponseMessage queueResponse;
            try
            {
                queueResponse = await _httpClient.PostAsync($"{_comfyBaseUrl}/prompt", content);
            }
            catch (Exception ex)
            {
                throw new Exception(
                    $"Failed to connect to ComfyUI at {_comfyBaseUrl}. Is ComfyUI running? " +
                    "Start it with comfyui.bat.", ex);
            }

            var queueBody = await queueResponse.Content.ReadAsStringAsync();
            if (!queueResponse.IsSuccessStatusCode)
            {
                throw new Exception(
                    $"ComfyUI returned {(int)queueResponse.StatusCode} when queuing the prompt. " +
                    $"Response: {queueBody}");
            }

            string promptId;
            using (var queueDoc = JsonDocument.Parse(queueBody))
            {
                var root = queueDoc.RootElement;

                if (root.TryGetProperty("node_errors", out var nodeErrors) &&
                    nodeErrors.ValueKind == JsonValueKind.Object &&
                    nodeErrors.EnumerateObject().Any())
                {
                    throw new Exception($"ComfyUI rejected the workflow: {nodeErrors.GetRawText()}");
                }

                if (!root.TryGetProperty("prompt_id", out var promptIdEl) ||
                    promptIdEl.GetString() is not { Length: > 0 } id)
                {
                    throw new Exception($"ComfyUI did not return a prompt_id: {queueBody}");
                }
                promptId = id;
            }

            // Poll the history endpoint until the job for this prompt_id has outputs.
            var deadline = DateTime.UtcNow + ComfyRenderTimeout;
            while (true)
            {
                if (DateTime.UtcNow > deadline)
                    throw new Exception($"ComfyUI render timed out after {ComfyRenderTimeout.TotalSeconds:0}s (prompt {promptId}).");

                await Task.Delay(ComfyPollInterval);

                var historyBody = await _httpClient.GetStringAsync($"{_comfyBaseUrl}/history/{promptId}");
                using var historyDoc = JsonDocument.Parse(historyBody);

                if (!historyDoc.RootElement.TryGetProperty(promptId, out var entry))
                    continue; // not finished yet

                if (!entry.TryGetProperty("outputs", out var outputs))
                    continue;

                var image = FindFirstImage(outputs);
                if (image == null)
                {
                    // Finished but produced no image — surface any status message.
                    var status = entry.TryGetProperty("status", out var st) ? st.GetRawText() : "(no status)";
                    throw new Exception($"ComfyUI finished but returned no image. Status: {status}");
                }

                return await DownloadComfyImageAsync(image.Value);
            }
        }

        // Scans a ComfyUI "outputs" object for the first saved image reference.
        private static (string filename, string subfolder, string type)? FindFirstImage(JsonElement outputs)
        {
            foreach (var node in outputs.EnumerateObject())
            {
                if (!node.Value.TryGetProperty("images", out var images) ||
                    images.ValueKind != JsonValueKind.Array)
                    continue;

                foreach (var img in images.EnumerateArray())
                {
                    var filename = img.TryGetProperty("filename", out var f) ? f.GetString() : null;
                    if (string.IsNullOrEmpty(filename)) continue;

                    var subfolder = img.TryGetProperty("subfolder", out var s) ? s.GetString() ?? "" : "";
                    var type = img.TryGetProperty("type", out var t) ? t.GetString() ?? "output" : "output";
                    return (filename, subfolder, type);
                }
            }
            return null;
        }

        private async Task<byte[]> DownloadComfyImageAsync((string filename, string subfolder, string type) image)
        {
            var url =
                $"{_comfyBaseUrl}/view" +
                $"?filename={Uri.EscapeDataString(image.filename)}" +
                $"&subfolder={Uri.EscapeDataString(image.subfolder)}" +
                $"&type={Uri.EscapeDataString(image.type)}";

            return await _httpClient.GetByteArrayAsync(url);
        }

        // Builds the API-format portrait workflow (same 7 nodes as
        // custom_workflow/character_portrait_api.json).
        private Dictionary<string, object> BuildPortraitWorkflow(
            string positivePrompt, string negativePrompt, int width, int height, long seed)
        {
            return new Dictionary<string, object>
            {
                ["3"] = new
                {
                    class_type = "KSampler",
                    inputs = new Dictionary<string, object>
                    {
                        ["seed"] = seed,
                        ["steps"] = 6,
                        ["cfg"] = 2.0,
                        ["sampler_name"] = "euler",
                        ["scheduler"] = "karras",
                        ["denoise"] = 1.0,
                        ["model"] = new object[] { "4", 0 },
                        ["positive"] = new object[] { "6", 0 },
                        ["negative"] = new object[] { "7", 0 },
                        ["latent_image"] = new object[] { "5", 0 }
                    }
                },
                ["4"] = new
                {
                    class_type = "CheckpointLoaderSimple",
                    inputs = new Dictionary<string, object> { ["ckpt_name"] = _comfyCheckpoint }
                },
                ["5"] = new
                {
                    class_type = "EmptyLatentImage",
                    inputs = new Dictionary<string, object>
                    {
                        ["width"] = width,
                        ["height"] = height,
                        ["batch_size"] = 1
                    }
                },
                ["6"] = new
                {
                    class_type = "CLIPTextEncode",
                    inputs = new Dictionary<string, object>
                    {
                        ["text"] = positivePrompt,
                        ["clip"] = new object[] { "4", 1 }
                    }
                },
                ["7"] = new
                {
                    class_type = "CLIPTextEncode",
                    inputs = new Dictionary<string, object>
                    {
                        ["text"] = negativePrompt,
                        ["clip"] = new object[] { "4", 1 }
                    }
                },
                ["8"] = new
                {
                    class_type = "VAEDecode",
                    inputs = new Dictionary<string, object>
                    {
                        ["samples"] = new object[] { "3", 0 },
                        ["vae"] = new object[] { "4", 2 }
                    }
                },
                ["9"] = new
                {
                    class_type = "SaveImage",
                    inputs = new Dictionary<string, object>
                    {
                        ["filename_prefix"] = "BookProject_portrait",
                        ["images"] = new object[] { "8", 0 }
                    }
                }
            };
        }

        // --- a1111 core (scenes, unchanged) ----------------------------------

        private async Task<GenerationResult> GenerateA1111Async(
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
                response = await _httpClient.PostAsync(_a1111Url, content);
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to connect to Stable Diffusion API. Is the WebUI running with --api?", ex);
            }

            var result = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception(
                    $"Stable Diffusion API returned {(int)response.StatusCode} for {_a1111Url}. " +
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
